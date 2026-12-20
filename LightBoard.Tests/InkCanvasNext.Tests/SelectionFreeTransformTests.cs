using System;
using System.Linq;
using System.Windows;

using static InkCanvasNext.Tests.SelectionTestHelpers;

// 对应：LightBoard/InkCanvasNext/SelectionTransform.cs
namespace InkCanvasNext.Tests;

/// <summary>自由变形：翻转磁滞、最小尺寸与框保持轴平行</summary>
public class SelectionFreeTransformTests
{
    /// <summary>手指停在锚点两侧的磁滞窗口内来回，方向不变，内容不镜像</summary>
    [Fact]
    public void SelectMode_ScaleAtAnchor_JitterDoesNotFlip( )
    {
        StaTest.Run(( ) =>
        {
            using var host = CreateSelectHost(new Point(180, 60), new Point(320, 140));

            var bounds = host.Canvas.Strokes[0].GetBounds( );
            var left = bounds.Left;
            var hysteresis = InkCanvasNext.FlipHysteresis / host.Canvas.CurrentScale;

            var a = host.Device( );
            a.Down(host.Target, new Point(bounds.Right, 100));

            for (var i = 0; i < 5; i++)
            {
                a.Move(host.Target, new Point(left + hysteresis * 0.5, 100));
                a.Move(host.Target, new Point(left - hysteresis * 0.5, 100));
            }

            a.Up(host.Target, new Point(left - hysteresis * 0.5, 100));

            // 未越过磁滞窗口：仍按正向压到最小比例，所有点留在锚点右侧
            Assert.All(
                host.Canvas.Strokes[0].StylusPoints,
                point => Assert.True(point.X > left));
        });
    }

    /// <summary>手柄恰好拖到锚点：因子取磁滞窗口，矩阵可逆，提交后能撤销</summary>
    [Fact]
    public void SelectMode_ScaleToAnchor_DoesNotThrowAndKeepsUndo( )
    {
        StaTest.Run(( ) =>
        {
            using var host = CreateSelectHost(new Point(180, 60), new Point(320, 140));

            var bounds = host.Canvas.Strokes[0].GetBounds( );
            var left = bounds.Left;

            var position = host.Canvas.Position;
            var a = host.Device( );
            a.Down(host.Target, new Point(bounds.Right, 100));
            a.Move(host.Target, new Point(left, 100));
            a.Up(host.Target, new Point(left, 100));

            Assert.Equal(position + 1, host.Canvas.Position);
            Assert.All(
                host.Canvas.Strokes[0].StylusPoints,
                point => Assert.True(point.X > left));
        });
    }

    /// <summary>框内点按不足移动门槛时笔画不动，也不产生撤销记录</summary>
    [Fact]
    public void SelectMode_TapInsideBox_DoesNotMove( )
    {
        StaTest.Run(( ) =>
        {
            using var host = CreateSelectHost(new Point(180, 60), new Point(320, 140));

            var bounds = host.Canvas.SelectionBounds;
            var start = new Point(bounds.Left + bounds.Width / 2, bounds.Top + bounds.Height / 2);
            var limit = InkCanvasNext.SelectionMoveThreshold / host.Canvas.CurrentScale / 2;

            var position = host.Canvas.Position;
            var finger = host.Device( );
            finger.Down(host.Target, start);
            finger.Move(host.Target, new Point(start.X + limit, start.Y));
            finger.Up(host.Target, new Point(start.X + limit, start.Y));

            AssertPoints(host.Canvas.Strokes[0].StylusPoints, new Point(180, 60), new Point(320, 140));
            Assert.Equal(position, host.Canvas.Position);
        });
    }

    /// <summary>旋转后选框仍是轴平行矩形：包围盒等于笔画外接，右边中点手柄只改 x，不改 y</summary>
    [Fact]
    public void SelectMode_RotatedSelection_StaysAxisAligned( )
    {
        StaTest.Run(( ) =>
        {
            using var host = CreateSelectHost(new Point(180, 60), new Point(320, 140));

            RotateSelection(host, Math.PI / 4);

            var rotated = host.Canvas.SelectionBounds;
            var strokeBounds = host.Canvas.Strokes[0].GetBounds( );
            Assert.Equal(strokeBounds.Width, rotated.Width, 6);
            Assert.Equal(strokeBounds.Height, rotated.Height, 6);

            var before = host.Canvas.Strokes[0].StylusPoints.Select(p => (p.X, p.Y)).ToArray( );
            var middle = new Point(rotated.Right, rotated.Top + rotated.Height / 2);

            var finger = host.Device( );
            finger.Down(host.Target, middle);
            finger.Move(host.Target, new Point(middle.X + 20, middle.Y));
            finger.Up(host.Target, new Point(middle.X + 20, middle.Y));

            var after = host.Canvas.Strokes[0].StylusPoints;
            Assert.Equal(before.Length, after.Count);

            for (var i = 0; i < before.Length; i++)
            {
                Assert.Equal(before[i].Y, after[i].Y, 9);
                Assert.True(after[i].X > before[i].X);
            }
        });
    }

    /// <summary>按下左手柄后的手指抖动不改变内容，越过起手门槛才按比例放大</summary>
    [Fact]
    public void SelectMode_PressLeftHandle_StartJitterDoesNotJump( )
    {
        StaTest.Run(( ) =>
        {
            using var host = CreateSelectHost(new Point(180, 60), new Point(320, 140));

            var bounds = host.Canvas.Strokes[0].GetBounds( );
            var middle = new Point(bounds.Left, bounds.Top + bounds.Height / 2);
            var limit = InkCanvasNext.SelectionMoveThreshold / host.Canvas.CurrentScale;

            var finger = host.Device( );
            finger.Down(host.Target, middle);

            // 死区内的抖动不施加变换
            finger.Move(host.Target, new Point(middle.X - limit * 0.5, middle.Y));
            AssertPoints(host.Canvas.Strokes[0].StylusPoints, new Point(180, 60), new Point(320, 140));

            // 恰好越过死区时比例仍为 1
            finger.Move(host.Target, new Point(middle.X - limit, middle.Y));
            AssertPoints(host.Canvas.Strokes[0].StylusPoints, new Point(180, 60), new Point(320, 140));

            // 继续向外才放大，整体向左展开
            finger.Move(host.Target, new Point(middle.X - limit * 4, middle.Y));
            finger.Up(host.Target, new Point(middle.X - limit * 4, middle.Y));

            var points = host.Canvas.Strokes[0].StylusPoints;
            Assert.True(points[0].X < 180);
            Assert.True(points[1].X - points[0].X > 140);
        });
    }

    private static void RotateSelection(TouchHost host, double radians)
    {
        var bounds = host.Canvas.SelectionBounds;
        var center = new Point(bounds.Left + bounds.Width / 2, bounds.Top + bounds.Height / 2);
        var start = SelectionHandles.RotateHandleCenter(bounds, host.Canvas.ViewportContent, host.Canvas.CurrentScale);
        var radius = Math.Sqrt(
            (start.X - center.X) * (start.X - center.X)
            + (start.Y - center.Y) * (start.Y - center.Y));

        var angle = -Math.PI / 2 + radians;
        var target = new Point(center.X + radius * Math.Cos(angle), center.Y + radius * Math.Sin(angle));

        var finger = host.Device( );
        finger.Down(host.Target, start);
        finger.Move(host.Target, target);
        finger.Up(host.Target, target);
    }
}
