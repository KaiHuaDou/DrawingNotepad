// 对应：LightBoard/InkCanvasNext/Strokes.cs。
using System.Windows;
using System.Windows.Ink;
using System.Windows.Media;

namespace InkCanvasNext.Tests;

/// <summary>选区改色与改粗细：只动选中的笔画，一次点选一步撤销，上报不带增删</summary>
public class SelectionStyleTests
{
    private static readonly Color Red = Color.FromRgb(0xFF, 0x43, 0x45);

    [Fact]
    public void SetSelectedColor_ChangesSelectedOnly( )
    {
        StaTest.Run(( ) =>
        {
            using var host = CreateHost(out var other);
            var selected = Assert.Single(host.Canvas.SelectedStrokes);

            host.Canvas.SetSelectedColor(Red);

            Assert.Equal(Red, selected.DrawingAttributes.Color);
            Assert.Equal(Colors.Black, other.DrawingAttributes.Color);
        });
    }

    [Fact]
    public void SetSelectedColor_SameColorTwice_AddsSingleStep( )
    {
        StaTest.Run(( ) =>
        {
            using var host = CreateHost(out _);
            var selected = Assert.Single(host.Canvas.SelectedStrokes);

            host.Canvas.SetSelectedColor(Red);
            host.Canvas.SetSelectedColor(Red);
            host.Canvas.Undo( );

            Assert.Equal(Colors.Black, selected.DrawingAttributes.Color);
        });
    }

    [Fact]
    public void SetSelectedColor_UndoRestoresRedoReapplies( )
    {
        StaTest.Run(( ) =>
        {
            using var host = CreateHost(out _);
            var selected = Assert.Single(host.Canvas.SelectedStrokes);

            host.Canvas.SetSelectedColor(Red);
            host.Canvas.Undo( );
            Assert.Equal(Colors.Black, selected.DrawingAttributes.Color);

            host.Canvas.Redo( );
            Assert.Equal(Red, selected.DrawingAttributes.Color);
        });
    }

    [Fact]
    public void SetSelectedThickness_GrowsWidthAndBounds( )
    {
        StaTest.Run(( ) =>
        {
            using var host = CreateHost(out var other);
            var selected = Assert.Single(host.Canvas.SelectedStrokes);
            var before = selected.GetBounds( );

            host.Canvas.SetSelectedThickness(10);
            var after = selected.GetBounds( );

            Assert.Equal(10, selected.DrawingAttributes.Width);
            Assert.Equal(10, selected.DrawingAttributes.Height);
            Assert.True(after.Width > before.Width);
            Assert.True(after.Height > before.Height);
            Assert.Equal(3, other.DrawingAttributes.Width);
        });
    }

    [Theory]
    [InlineData(0.0)]
    [InlineData(-1.0)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    public void SetSelectedThickness_NonPositiveOrInfinite_Ignored(double thickness)
    {
        StaTest.Run(( ) =>
        {
            using var host = CreateHost(out _);
            var selected = Assert.Single(host.Canvas.SelectedStrokes);

            host.Canvas.SetSelectedThickness(thickness);

            Assert.Equal(3, selected.DrawingAttributes.Width);
            Assert.Equal(3, selected.DrawingAttributes.Height);
        });
    }

    [Fact]
    public void SetSelectedColor_NoSelection_AddsNoHistory( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            var stroke = SelectionTestHelpers.MakeStroke(new Point(100, 100), new Point(200, 200));
            host.Canvas.Strokes.Add(stroke);
            Assert.False(host.Canvas.HasSelection);

            host.Canvas.SetSelectedColor(Red);
            host.Canvas.Undo( );

            Assert.Equal(Colors.Black, stroke.DrawingAttributes.Color);
            Assert.Empty(host.Canvas.Strokes);
        });
    }

    [Fact]
    public void SetSelectedColor_ReadOnly_KeepsStrokes( )
    {
        StaTest.Run(( ) =>
        {
            using var host = CreateHost(out _);
            var selected = Assert.Single(host.Canvas.SelectedStrokes);

            host.Canvas.IsReadOnly = true;
            host.Canvas.SetSelectedColor(Red);

            Assert.Equal(Colors.Black, selected.DrawingAttributes.Color);
        });
    }

    [Fact]
    public void SetSelectedColor_ReportsWithoutAddRemove( )
    {
        StaTest.Run(( ) =>
        {
            using var host = CreateHost(out _);
            InkCanvasStrokesChangedEventArgs? raised = null;
            host.Canvas.StrokesChanged += (_, e) => raised = e;

            host.Canvas.SetSelectedColor(Red);

            var change = Assert.IsType<InkCanvasStrokesChangedEventArgs>(raised);
            Assert.Empty(change.Added);
            Assert.Empty(change.Removed);
            Assert.True(change.TransformOnly);
        });
    }

    private static TouchHost CreateHost(out Stroke other)
    {
        var host = SelectionTestHelpers.CreateSelectHost(SelectionTestHelpers.PinchStrokePoints);
        other = SelectionTestHelpers.MakeStroke(new Point(700, 700), new Point(760, 740));
        host.Canvas.Strokes.Add(other);
        return host;
    }
}
