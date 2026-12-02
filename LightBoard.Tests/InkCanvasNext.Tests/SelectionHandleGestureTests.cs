using System;
using System.Linq;
using System.Windows;

using static InkCanvasNext.Tests.SelectionTestHelpers;

// 对应：LightBoard/InkCanvasNext/SelectionHandle.cs
namespace InkCanvasNext.Tests;

/// <summary>选区手柄：缩放与旋转手柄的命中、角度与翻转</summary>
public class SelectionHandleGestureTests
{
    /// <summary>缩放手柄拖过锚点（对侧中点）后内容镜像：x 坐标越过锚点到另一侧，y 不变
    /// 手柄与锚点由包围盒推导，GetBounds 含笔画半宽外扩，期望值在手势前按真实包围盒捕获</summary>
    [Fact]
    public void SelectMode_ScaleHandlePastAnchor_MirrorsStroke( )
    {
        StaTest.Run(( ) =>
        {
            using var host = CreateSelectHost(
                new Point(180, 60), new Point(200, 100), new Point(300, 100), new Point(320, 140));

            // R 手柄在右缘中点、锚点在左中；宽 3 的笔画使包围盒左缘在 178.5 而非 180
            var bounds = host.Canvas.Strokes[0].GetBounds( );
            var left = bounds.Left;
            var factor = (100 - left) / (bounds.Right - left);
            var xs = host.Canvas.Strokes[0].StylusPoints.Select(p => p.X).ToArray( );
            var ys = host.Canvas.Strokes[0].StylusPoints.Select(p => p.Y).ToArray( );

            var a = host.Device( );
            a.Down(host.Target, new Point(bounds.Right, 100));
            a.Move(host.Target, new Point(100, 100));
            a.Up(host.Target, new Point(100, 100));

            var points = host.Canvas.Strokes[0].StylusPoints;
            Assert.Equal(xs.Length, points.Count);
            Assert.True(factor < 0);
            for (var i = 0; i < xs.Length; i++)
            {
                Assert.Equal(left + (xs[i] - left) * factor, points[i].X, 9);
                Assert.Equal(ys[i], points[i].Y, 9);
            }
        });
    }

    /// <summary>旋转手柄拖拽：手柄命中、角度换算（弧度差 × RadToDeg）、绕选框中心 +90°，
    /// 旋转手柄沿触点角度等半径跟随、抬手清空</summary>
    [Fact]
    public void SelectMode_RotateHandle_NinetyDegrees_RotatesStrokeAroundCenter( )
    {
        StaTest.Run(( ) =>
        {
            using var host = CreateSelectHost(PinchStrokePoints);

            var box = host.Canvas.SelectionBounds;
            var center = new Point(box.Left + box.Width / 2, box.Top + box.Height / 2);
            var start = SelectionVisual.RotateHandleCenter(box, host.Canvas.ViewportContent, host.Canvas.CurrentScale);
            var radius = Math.Sqrt(
                (start.X - center.X) * (start.X - center.X)
                + (start.Y - center.Y) * (start.Y - center.Y));
            var target = new Point(center.X + radius, center.Y);

            var a = host.Device( );
            a.Down(host.Target, start);
            a.Move(host.Target, target);
            var live = host.Canvas.RotateHandleLive;
            a.Up(host.Target, target);

            // 绕选框中心 (250, 100) 旋转 +90°：相对坐标 (x, y) → (−y, x)
            var points = host.Canvas.Strokes[0].StylusPoints;
            AssertPoint(points[0], 254, 30);
            AssertPoint(points[1], 250, 50);
            AssertPoint(points[2], 250, 150);
            AssertPoint(points[3], 246, 170);

            Assert.NotNull(live);
            Assert.Equal(target.X, live!.Value.X, 9);
            Assert.Equal(target.Y, live.Value.Y, 9);
            Assert.Null(host.Canvas.RotateHandleLive);
        });
    }

    /// <summary>旋转途中按笔画更新包围盒：45° 时框贴合内容，不取起始包围盒旋转后的外接</summary>
    [Fact]
    public void SelectMode_RotateHandle_MidGesture_BoundsMatchStrokes( )
    {
        StaTest.Run(( ) =>
        {
            using var host = CreateSelectHost(PinchStrokePoints);

            var box = host.Canvas.SelectionBounds;
            var center = new Point(box.Left + box.Width / 2, box.Top + box.Height / 2);
            var start = SelectionVisual.RotateHandleCenter(box, host.Canvas.ViewportContent, host.Canvas.CurrentScale);
            var radius = Math.Sqrt(
                (start.X - center.X) * (start.X - center.X)
                + (start.Y - center.Y) * (start.Y - center.Y));

            // 从正上方转到左上 45°，即绕中心逆时针 45°
            const double angle = -Math.PI / 4;
            var target = new Point(
                center.X + radius * Math.Sin(angle),
                center.Y - radius * Math.Cos(angle));

            var a = host.Device( );
            a.Down(host.Target, start);
            a.Move(host.Target, target);

            var stroke = host.Canvas.Strokes[0].GetBounds( );
            var frame = host.Canvas.GetSelectionScreenBounds(host.Canvas);

            Assert.NotNull(frame);
            Assert.Equal(stroke.Width, frame!.Value.Width, 6);
            Assert.Equal(stroke.Height, frame.Value.Height, 6);

            a.Up(host.Target, target);
        });
    }

    /// <summary>手柄命中半径为视口 DIP：缩放 2x 后内容半径减半，距角柄 1.5 倍命中半径的框内点不命中手柄，
    /// 单指拖动表现为整体移动（纯平移）而非缩放</summary>
    [Fact]
    public void SelectMode_HandleHitRadius_IsScreenAbsolute( )
    {
        StaTest.Run(( ) =>
        {
            using var host = CreateSelectHost(new Point(180, 60), new Point(320, 150));
            host.Canvas.CurrentScale = 2;

            // 斜向 1.5 倍命中半径（屏幕 DIP）转内容：内容距离 18，大于正确的 12、小于误用内容半径的 24
            var bounds = host.Canvas.Strokes[0].GetBounds( );
            var offset = InkCanvasNext.HandleHitRadius / host.Canvas.CurrentScale * 1.5 / Math.Sqrt(2);
            var start = new Point(bounds.Left + offset, bounds.Top + offset);

            var finger = host.Device( );
            finger.Down(host.Target, start);
            finger.Move(host.Target, new Point(start.X + 30, start.Y));
            finger.Up(host.Target, new Point(start.X + 30, start.Y));

            // 未命中手柄 → 移动手势：两个触点整体平移 +30
            var points = host.Canvas.Strokes[0].StylusPoints;
            AssertPoint(points[0], 210, 60);
            AssertPoint(points[1], 350, 150);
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
