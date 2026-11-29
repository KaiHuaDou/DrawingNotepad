using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Ink;
using System.Windows.Input;
using System.Windows.Media;

using static InkCanvasNext.Tests.SelectionTestHelpers;

// 对应：LightBoard/InkCanvasNext/SelectionHandle.cs
namespace InkCanvasNext.Tests;

/// <summary>选区手柄：缩放与旋转手柄的命中、角度与钳制</summary>
public class SelectionHandleGestureTests
{
    /// <summary>缩放手柄拖过锚点（对侧中点）不翻转选区：单轴因子钳在 MinSelectionScale，
    /// 笔画停在被压缩的一侧而非镜像到锚点另一侧（x 不越过锚点、y 不变）
    /// 手柄与锚点由包围盒推导，GetBounds 含笔画半宽外扩，期望值在手势前按真实包围盒捕获</summary>
    [Fact]
    public void SelectMode_ScaleHandlePastAnchor_ClampsToMinScale( )
    {
        StaTest.Run(( ) =>
        {
            using var host = CreateSelectHost(
                new Point(180, 60), new Point(200, 100), new Point(300, 100), new Point(320, 140));

            // R 手柄在右缘中点、锚点在左中；宽 3 的笔画使包围盒左缘在 178.5 而非 180
            var bounds = host.Canvas.Strokes[0].GetBounds( );
            var left = bounds.Left;
            var xs = host.Canvas.Strokes[0].StylusPoints.Select(p => p.X).ToArray( );
            var ys = host.Canvas.Strokes[0].StylusPoints.Select(p => p.Y).ToArray( );
            const double minScale = InkCanvasNext.MinSelectionScale;

            var a = host.Device( );
            a.Down(host.Target, new Point(bounds.Right, 100));
            // 拖到锚点左侧：原始因子 -78.5/141.5 ≈ -0.55，钳制后为 MinSelectionScale
            a.Move(host.Target, new Point(100, 100));
            a.Up(host.Target, new Point(100, 100));

            var points = host.Canvas.Strokes[0].StylusPoints;
            Assert.Equal(xs.Length, points.Count);
            for (var i = 0; i < xs.Length; i++)
            {
                Assert.Equal(left + (xs[i] - left) * minScale, points[i].X, 9);
                Assert.Equal(ys[i], points[i].Y, 9);
            }
        });
    }

    /// <summary>旋转手柄拖拽：手柄命中（选区正上方 40）、角度换算（弧度差 × RadToDeg）、
    /// 绕选区中心整体旋转 +90°（手从正上方移到右方同半径处），旋转手柄沿鼠标角度等半径跟随、抬手清空</summary>
    [Fact]
    public void SelectMode_RotateHandle_NinetyDegrees_RotatesStrokeAroundCenter( )
    {
        StaTest.Run(( ) =>
        {
            using var host = CreateSelectHost(PinchStrokePoints);

            var a = host.Device( );
            // 旋转手柄悬于选区正上方（zoom = 1 时间距 40，bounds.Top = 94.5 含笔画半宽外扩）
            a.Down(host.Target, new Point(250, 54.5));
            // 移到选区右中（与起始点同在半径 45.5 的圆上）：+90°
            a.Move(host.Target, new Point(295.5, 100));
            var live = host.Canvas.RotateHandleLive;
            a.Up(host.Target, new Point(295.5, 100));

            // 绕选区中心 (250, 100) 旋转 +90°：相对坐标 (x, y) → (−y, x)
            var points = host.Canvas.Strokes[0].StylusPoints;
            AssertPoint(points[0], 254, 30);
            AssertPoint(points[1], 250, 50);
            AssertPoint(points[2], 250, 150);
            AssertPoint(points[3], 246, 170);

            Assert.NotNull(live);
            Assert.Equal(295.5, live!.Value.X, 9);
            Assert.Equal(100, live.Value.Y, 9);
            Assert.Null(host.Canvas.RotateHandleLive);
        });
    }

    /// <summary>旋转途中按笔画更新包围盒：45° 时框贴合内容，不取起始包围盒旋转后的 AABB</summary>
    [Fact]
    public void SelectMode_RotateHandle_MidGesture_BoundsMatchStrokes( )
    {
        StaTest.Run(( ) =>
        {
            using var host = CreateSelectHost(PinchStrokePoints);

            const double radius = 45.5;
            const double angle = Math.PI / 4;
            var target = new Point(250 + radius * Math.Sin(angle), 100 - radius * Math.Cos(angle));

            var a = host.Device( );
            a.Down(host.Target, new Point(250, 54.5));
            a.Move(host.Target, target);

            var stroke = host.Canvas.Strokes[0].GetBounds( );
            var frame = host.Canvas.GetSelectionScreenBounds(host.Canvas);

            Assert.NotNull(frame);
            Assert.Equal(stroke.Width, frame!.Value.Width, 6);
            Assert.Equal(stroke.Height, frame.Value.Height, 6);

            a.Up(host.Target, target);
        });
    }
    /// <summary>手柄命中半径为视口 DIP：缩放 2x 后内容半径减半，距角柄 HandleHitRadius/2 之外、
    /// 选区之内的按下点不会命中手柄，单指拖动表现为整体移动（纯平移）而非缩放</summary>
    [Fact]
    public void SelectMode_HandleHitRadius_IsScreenAbsolute( )
    {
        StaTest.Run(( ) =>
        {
            using var host = CreateSelectHost(PinchStrokePoints);
            host.Canvas.CurrentScale = 2;

            var bounds = host.Canvas.Strokes[0].GetBounds( );
            const double contentRadius = InkCanvasNext.HandleHitRadius / 2;
            var start = new Point(bounds.Left + contentRadius + 4, bounds.Top);

            var finger = host.Device( );
            finger.Down(host.Target, start);
            finger.Move(host.Target, new Point(start.X + 30, start.Y));
            finger.Up(host.Target, new Point(start.X + 30, start.Y));

            // 未命中手柄 → 移动手势：四个触点整体平移 +30
            var points = host.Canvas.Strokes[0].StylusPoints;
            AssertPoint(points[0], PinchStrokePoints[0].X + 30, PinchStrokePoints[0].Y);
            AssertPoint(points[1], PinchStrokePoints[1].X + 30, PinchStrokePoints[1].Y);
            AssertPoint(points[2], PinchStrokePoints[2].X + 30, PinchStrokePoints[2].Y);
            AssertPoint(points[3], PinchStrokePoints[3].X + 30, PinchStrokePoints[3].Y);
        });
    }

    /// <summary>小选区的内部被手柄命中区盖满时，框内按下仍触发拖动而不是手柄缩放</summary>
    [Fact]
    public void SelectMode_PressInsideSmallSelection_MovesInsteadOfHandle( )
    {
        StaTest.Run(( ) =>
        {
            using var host = CreateSelectHost(new Point(200, 100), new Point(220, 103));

            var bounds = host.Canvas.Strokes[0].GetBounds( );
            var start = new Point(bounds.Left + 5, bounds.Top + bounds.Height / 2);

            var finger = host.Device( );
            finger.Down(host.Target, start);
            finger.Move(host.Target, new Point(start.X + 30, start.Y));
            finger.Up(host.Target, new Point(start.X + 30, start.Y));

            var points = host.Canvas.Strokes[0].StylusPoints;
            AssertPoint(points[0], 230, 100);
            AssertPoint(points[1], 250, 103);
        });
      }
}

