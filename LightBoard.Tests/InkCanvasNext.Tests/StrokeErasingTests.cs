using System.Windows;
using System.Windows.Ink;

using static InkCanvasNext.Tests.SelectionTestHelpers;

namespace InkCanvasNext.Tests;

/// <summary>统一删除入口：取消后笔画与选区保留</summary>
public class StrokeErasingTests
{
    [Fact]
    public void DeleteSelected_Cancel_KeepsStrokeAndSelection( )
    {
        StaTest.Run(( ) =>
        {
            using var host = CreateSelectHost(new Point(200, 100), new Point(300, 100));
            host.Canvas.StrokeErasing += (_, e) => e.Cancel = true;

            host.Canvas.DeleteSelected( );

            Assert.Single(host.Canvas.Strokes);
            Assert.True(host.Canvas.HasSelection);
        });
    }

    [Fact]
    public void DeleteSelected_Allowed_RemovesStroke( )
    {
        StaTest.Run(( ) =>
        {
            using var host = CreateSelectHost(new Point(200, 100), new Point(300, 100));

            host.Canvas.DeleteSelected( );

            Assert.Empty(host.Canvas.Strokes);
            Assert.False(host.Canvas.HasSelection);
        });
    }

    [Fact]
    public void DeleteSelected_PartialCancel_KeepsCanceledStrokeSelected( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            var kept = MakeStroke(new Point(100, 100), new Point(200, 100));
            var removed = MakeStroke(new Point(300, 100), new Point(400, 100));
            host.Canvas.Strokes.Add(kept);
            host.Canvas.Strokes.Add(removed);
            host.Canvas.Select(new StrokeCollection { kept, removed });
            host.Canvas.StrokeErasing += (_, e) => e.Cancel = ReferenceEquals(e.Stroke, kept);

            host.Canvas.DeleteSelected( );

            Assert.Same(kept, Assert.Single(host.Canvas.Strokes));
            Assert.Same(kept, Assert.Single(host.Canvas.SelectedStrokes));
        });
    }

    [Fact]
    public void ReplaceErasedStroke_Cancel_KeepsOriginal( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            var stroke = MakeStroke(new Point(100, 100), new Point(200, 100));
            host.Canvas.Strokes.Add(stroke);
            host.Canvas.StrokeErasing += (_, e) => e.Cancel = true;

            host.Canvas.ReplaceErasedStroke(stroke, []);

            Assert.Contains(stroke, host.Canvas.Strokes);
        });
    }

    [Fact]
    public void ReplaceErasedStroke_Allowed_ReplacesWithFragments( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            var stroke = MakeStroke(new Point(100, 100), new Point(200, 100));
            var fragment = MakeStroke(new Point(100, 100), new Point(140, 100));
            host.Canvas.Strokes.Add(stroke);

            host.Canvas.ReplaceErasedStroke(stroke, new StrokeCollection { fragment });

            Assert.Same(fragment, Assert.Single(host.Canvas.Strokes));
        });
    }
}
