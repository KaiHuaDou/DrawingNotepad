using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Ink;
using System.Windows.Media;

using static System.Math;
using static InkCanvasNext.Geometry2D;

namespace InkCanvasNext;

// 单指变换：手势矩阵、帧合并与增量施加

public partial class InkCanvasNext
{
    private Point selectionStartPoint;
    private Point selectionAnchor;
    private Point selectionCenter;

    /// <summary>段内上一帧的绝对变换；本帧增量 = inv(selectionAbs) × 本帧绝对变换</summary>
    private Matrix selectionAbs = Matrix.Identity;

    /// <summary>整段手势累计施加的增量之积，作为单个撤销单元提交</summary>
    private Matrix selectionTotal = Matrix.Identity;

    private IReadOnlyList<Stroke>? selectionTarget;

    /// <summary>当前手势段的起始包围盒；每帧用段内绝对矩阵重新计算外接，避免误差逐帧累积</summary>
    private Rect selectionBoundsBase = Rect.Empty;

    /// <summary>沿两轴的手指方向，跨过锚点时由磁滞决定何时翻转</summary>
    private int flipSignX = 1;
    private int flipSignY = 1;

    private bool moveArmed;
    private bool scaleArmed;

    private bool selectionFrameHooked;
    private bool selectionFramePending;

    // 变换

    private void UpdateSelectionTransform(Point p)
    {
        switch (selectionGesture)
        {
            case SelectionGesture.Move:
                var delta = p - selectionStartPoint;
                if (!moveArmed)
                {
                    var limit = SelectionMoveThreshold / Max(CurrentScale, 1e-6);
                    if (delta.LengthSquared < limit * limit)
                    {
                        return;
                    }

                    moveArmed = true;
                }

                ApplyTransformDelta(new Matrix(1, 0, 0, 1, delta.X, delta.Y));
                break;

            case SelectionGesture.Scale:
                ApplyScale(p);
                break;

            case SelectionGesture.Rotate:
                ApplyTransformDelta(RotateMatrix(p));
                break;
        }
    }

    /// <summary>
    /// 起手先吃掉一段位移再开始缩放：触摸按下时必有数 DIP 的抖动，直接按比例施加会在窄选区上放大成跳变
    /// </summary>
    private void ApplyScale(Point p)
    {
        var delta = p - selectionStartPoint;
        var length = delta.Length;
        var limit = SelectionMoveThreshold / Max(CurrentScale, 1e-6);

        if (!scaleArmed)
        {
            if (length < limit)
            {
                return;
            }

            scaleArmed = true;

            // 首帧只施加越阈后的一段，缩放比例从 1 连续开始
            if (length > 0)
            {
                p = selectionStartPoint + delta * ((length - limit) / length);
            }
        }

        ApplyTransformDelta(ScaleMatrix(p));
    }

    /// <summary>
    /// 单轴因子按触点相对锚点的位移比求值，跨过锚点时为负
    /// </summary>
    private Matrix ScaleMatrix(Point p)
    {
        var scaleX = selectionHandle is not (SelectionHitResult.Top or SelectionHitResult.Bottom);
        var scaleY = selectionHandle is not (SelectionHitResult.Left or SelectionHitResult.Right);

        var dx = selectionStartPoint.X - selectionAnchor.X;
        var dy = selectionStartPoint.Y - selectionAnchor.Y;

        var factorX = 1.0;
        if (scaleX && Abs(dx) > 1e-9)
        {
            factorX = AxisFactor(p.X - selectionAnchor.X, dx, ref flipSignX);
        }

        var factorY = 1.0;
        if (scaleY && Abs(dy) > 1e-9)
        {
            factorY = AxisFactor(p.Y - selectionAnchor.Y, dy, ref flipSignY);
        }

        var m = Matrix.Identity;
        m.ScaleAt(factorX, factorY, selectionAnchor.X, selectionAnchor.Y);
        return m;
    }

    /// <summary>
    /// 手指停在锚点两侧的磁滞窗口内时保持当前方向，越过后才允许翻转；
    /// 因子绝对值不小于 <see cref="MinSelectionScale"/>，缩放矩阵恒可逆
    /// </summary>
    private double AxisFactor(double armNow, double armStart, ref int sign)
    {
        var hysteresis = FlipHysteresis / Max(CurrentScale, 1e-6);

        if (Abs(armNow) < hysteresis && Sign(armNow) != sign)
        {
            armNow = sign * hysteresis;
        }
        else if (armNow != 0)
        {
            sign = Sign(armNow);
        }

        // 符号取「当前方向 × 段起始方向」：两者同号时为正，跨过锚点后为负；
        // 只乘 sign 会让左、上手柄（armStart 为负）一拖就镜像
        return sign * Sign(armStart) * Max(Abs(armNow / armStart), MinSelectionScale);
    }

    /// <summary>
    /// 绕选区中心旋转，绝对角落在吸附容差内时取最近的吸附角
    /// </summary>
    private Matrix RotateMatrix(Point p)
    {
        var delta = (AngleFrom(selectionCenter, p) - AngleFrom(selectionCenter, selectionStartPoint)) * RadToDeg;
        var snapped = Round(delta / RotateSnapStep) * RotateSnapStep;
        if (Abs(delta - snapped) < RotateSnapTolerance)
        {
            delta = snapped;
        }

        var m = Matrix.Identity;
        m.RotateAt(delta, selectionCenter.X, selectionCenter.Y);

        // 手柄绕选区中心等半径跟随鼠标角度
        var vx = p.X - selectionCenter.X;
        var vy = p.Y - selectionCenter.Y;
        var length = Sqrt(vx * vx + vy * vy);
        if (length > 1e-9)
        {
            var radius = Distance(selectionCenter, selectionStartPoint);
            RotateHandleLive = new Point(
                selectionCenter.X + vx / length * radius,
                selectionCenter.Y + vy / length * radius);
        }

        return m;
    }

    /// <summary>
    /// 视图被外部写入后按当前触点重建手势原点，清空段内基线矩阵
    /// </summary>
    private void RebaseSelectionGesture( )
    {
        switch (selectionGesture)
        {
            case SelectionGesture.Move:
            case SelectionGesture.Scale:
            case SelectionGesture.Rotate:
                selectionStartPoint = GetDriverCanvasPoint( );
                selectionAbs = Matrix.Identity;
                selectionBoundsBase = selection.Bounds;
                break;

            case SelectionGesture.Pinch:
                RefreshPinchBaseline( );
                selectionAbs = Matrix.Identity;
                selectionBoundsBase = selection.Bounds;
                break;
        }
    }

    // 帧节拍：位移按渲染帧合并

    /// <summary>
    /// 首个事件立即生效，同一帧内随后的位移合并到下一帧；立即生效保证抬手前最后一次位移不丢
    /// </summary>
    private void RequestSelectionFrame( )
    {
        if (!selectionFrameHooked)
        {
            ApplySelectionFrame( );
            HookSelectionFrame( );
            return;
        }

        selectionFramePending = true;
    }

    private void HookSelectionFrame( )
    {
        if (selectionFrameHooked)
        {
            return;
        }

        selectionFrameHooked = true;
        CompositionTarget.Rendering += SelectionFrame;
    }

    private void SelectionFrame(object? o, EventArgs e)
    {
        var apply = selectionFramePending;
        UnhookSelectionFrame( );

        if (apply)
        {
            ApplySelectionFrame( );
        }
    }

    /// <summary>手势状态即将变化（落指、抬指、结束）前把合并中的位移补上</summary>
    private void FlushSelectionFrame( )
    {
        if (!selectionFrameHooked)
        {
            return;
        }

        UnhookSelectionFrame( );
        ApplySelectionFrame( );
    }

    private void UnhookSelectionFrame( )
    {
        if (!selectionFrameHooked)
        {
            return;
        }

        selectionFrameHooked = false;
        selectionFramePending = false;
        CompositionTarget.Rendering -= SelectionFrame;
    }

    private void ApplySelectionFrame( )
    {
        switch (selectionGesture)
        {
            case SelectionGesture.Move:
            case SelectionGesture.Scale:
            case SelectionGesture.Rotate:
                UpdateSelectionTransform(GetDriverCanvasPoint( ));
                break;

            case SelectionGesture.Pinch:
                UpdatePinch( );
                break;
        }
    }

    /// <summary>
    /// 以绝对矩阵为基准施加相对上一帧的增量变换
    /// 增量必须左乘旧基线：作用于笔画的是“先撤销上一帧、再施加本帧”，
    /// 右乘得到的是旧基线对本帧绝对矩阵的共轭，只有两帧矩阵可交换（同族平移、同心缩放、同心旋转）时才等价
    /// </summary>
    private void ApplyTransformDelta(Matrix newAbs)
    {
        // 奇异矩阵不可逆（如双指完全重合导致缩放为 0）：跳过本帧，否则 Invert 抛异常；
        // selectionAbs 只会被赋 Identity 或已通过本守卫的矩阵，总是可逆
        if (selectionTarget is not { Count: > 0 } || !newAbs.HasInverse)
        {
            return;
        }

        var inverse = selectionAbs;
        inverse.Invert( );
        var delta = inverse * newAbs;
        selectionAbs = newAbs;

        if (IsNearIdentity(delta))
        {
            return;
        }

        foreach (var stroke in selectionTarget)
        {
            stroke.Transform(delta, false);
        }

        selectionTotal *= delta;

        // 无旋转分量时（平移与分轴缩放）用段起始包围盒乘段内绝对矩阵求外接，避免每帧遍历笔画；
        // 有旋转分量时该外接会随角度变大，改为按笔画求值
        if (Abs(newAbs.M12) < 1e-9)
        {
            selection.TransformBounds(selectionBoundsBase, newAbs);
        }
        else
        {
            selection.RecomputeBounds( );
        }

        selection.Invalidate(halo: false);
        RaiseViewOrSelectionChanged( );
    }
}
