using System;
using System.Linq;
using System.Windows;

using static InkCanvasNext.Tests.SelectionTestHelpers;

// 对应：LightBoard/InkCanvasNext/Commands/Commands.Selection.cs
namespace InkCanvasNext.Tests;

/// <summary>选区命令：旋转、翻转、微调与复制</summary>
public class SelectionCommandTests
{
    /// <summary>顺时针旋转 90° 绕选区中心：水平笔画变成竖直线段</summary>
    [Fact]
    public void RotateClockwise_RotatesAroundSelectionCenter( )
    {
        StaTest.Run(( ) =>
        {
            using var host = CreateSelectHost(new Point(200, 100), new Point(300, 100));

            InkCanvasNextCommands.RotateClockwise.Execute(null, host.Canvas);

            var points = host.Canvas.Strokes[0].StylusPoints;
            AssertPoint(points[0], 250, 50);
            AssertPoint(points[1], 250, 150);

            // 选框仍是轴平行：旋转 90° 后宽高互换，高为笔画长度加笔宽外扩
            var bounds = host.Canvas.SelectionBounds;
            Assert.Equal(103, bounds.Height, 6);
            Assert.Equal(3, bounds.Width, 6);
        });
    }

    /// <summary>水平翻转沿选区中心的竖直轴：两点互换 x</summary>
    [Fact]
    public void FlipHorizontal_MirrorsAcrossVerticalAxis( )
    {
        StaTest.Run(( ) =>
        {
            using var host = CreateSelectHost(new Point(180, 60), new Point(320, 140));

            InkCanvasNextCommands.FlipHorizontal.Execute(null, host.Canvas);

            var points = host.Canvas.Strokes[0].StylusPoints;
            AssertPoint(points[0], 320, 60);
            AssertPoint(points[1], 180, 140);
        });
    }

    /// <summary>垂直翻转沿选区中心的水平轴：两点互换 y</summary>
    [Fact]
    public void FlipVertical_MirrorsAcrossHorizontalAxis( )
    {
        StaTest.Run(( ) =>
        {
            using var host = CreateSelectHost(new Point(180, 60), new Point(320, 140));

            InkCanvasNextCommands.FlipVertical.Execute(null, host.Canvas);

            var points = host.Canvas.Strokes[0].StylusPoints;
            AssertPoint(points[0], 180, 140);
            AssertPoint(points[1], 320, 60);
        });
    }

    /// <summary>方向键按视口步长微调，缩放下换算成内容位移</summary>
    [Fact]
    public void NudgeRight_MovesSelectionByScreenStep( )
    {
        StaTest.Run(( ) =>
        {
            using var host = CreateSelectHost(new Point(180, 60), new Point(320, 140));
            host.Canvas.CurrentScale = 2;

            InkCanvasNextCommands.NudgeRight.Execute(null, host.Canvas);

            const double step = InkCanvasNext.SelectionArrowStep / 2;
            var points = host.Canvas.Strokes[0].StylusPoints;
            AssertPoint(points[0], 180 + step, 60);
            AssertPoint(points[1], 320 + step, 140);
        });
    }

    /// <summary>复制副本偏移后成为新选区，原选区内容不被移动</summary>
    [Fact]
    public void Duplicate_AddsOffsetCloneAndSelectsIt( )
    {
        StaTest.Run(( ) =>
        {
            using var host = CreateSelectHost(new Point(180, 60), new Point(320, 140));

            var original = host.Canvas.SelectedStrokes[0];
            InkCanvasNextCommands.Duplicate.Execute(null, host.Canvas);

            Assert.Equal(2, host.Canvas.Strokes.Count);

            var selected = Assert.Single(host.Canvas.SelectedStrokes);
            Assert.NotSame(original, selected);

            var offset = InkCanvasNext.SelectionDuplicateOffset / host.Canvas.CurrentScale;
            AssertPoint(selected.StylusPoints[0], 180 + offset, 60 + offset);

            // 原笔画留在原位
            AssertPoint(original.StylusPoints[0], 180, 60);
        });
    }

    /// <summary>命令在没有选区时不可用</summary>
    [Fact]
    public void RotateClockwise_WithoutSelection_NotExecutable( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            host.Canvas.DrawingAttributes = host.Canvas.DrawingAttributes with { Mode = InkCanvasNextMode.Select };

            Assert.False(InkCanvasNextCommands.RotateClockwise.CanExecute(null, host.Canvas));
            Assert.False(InkCanvasNextCommands.FlipHorizontal.CanExecute(null, host.Canvas));
            Assert.False(InkCanvasNextCommands.NudgeLeft.CanExecute(null, host.Canvas));
            Assert.False(InkCanvasNextCommands.Duplicate.CanExecute(null, host.Canvas));
        });
    }

    /// <summary>命令产生的变换是单独一步撤销，撤销后回到原坐标</summary>
    [Fact]
    public void RotateClockwise_Undo_RestoresStroke( )
    {
        StaTest.Run(( ) =>
        {
            using var host = CreateSelectHost(new Point(180, 60), new Point(320, 140));

            InkCanvasNextCommands.RotateClockwise.Execute(null, host.Canvas);
            host.Canvas.Undo( );

            AssertPoints(host.Canvas.Strokes[0].StylusPoints, new Point(180, 60), new Point(320, 140));
        });
    }
}
