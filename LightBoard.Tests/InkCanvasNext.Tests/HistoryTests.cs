using System.Windows.Input;

namespace InkCanvasNext.Tests;

/// <summary>撤销历史容量与快照恢复</summary>
public class HistoryTests
{
    [Fact]
    public void HistoryCapacityZero_DisablesUndo( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost(options: new( ) { MaxHistoryCount = 0 });
            host.Canvas.Strokes.Add(MakeStroke(100, 100, 200, 100));

            Assert.False(host.Canvas.CanUndo);
            Assert.False(host.Canvas.CanRedo);

            host.Canvas.Undo( );
            Assert.Single(host.Canvas.Strokes);

            host.Canvas.Strokes.Add(MakeStroke(100, 200, 200, 200));
            Assert.False(host.Canvas.CanUndo);
            Assert.Equal(2, host.Canvas.Strokes.Count);
        });
    }

    [Fact]
    public void HistoryCapacityNegative_TreatedAsZero( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost(options: new( ) { MaxHistoryCount = -3 });
            host.Canvas.Strokes.Add(MakeStroke(100, 100, 200, 100));

            Assert.False(host.Canvas.CanUndo);
            host.Canvas.Undo( );
            Assert.Single(host.Canvas.Strokes);
        });
    }

    [Fact]
    public void HistoryCapacityExceeded_DropsOldestUndoStep( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost(options: new( ) { MaxHistoryCount = 2 });
            var first = MakeStroke(100, 100, 200, 100);

            host.Canvas.Strokes.Add(first);
            host.Canvas.Strokes.Add(MakeStroke(100, 200, 200, 200));
            host.Canvas.Strokes.Add(MakeStroke(100, 300, 200, 300));

            host.Canvas.Undo( );
            host.Canvas.Undo( );
            Assert.False(host.Canvas.CanUndo);
            Assert.True(host.Canvas.CanRedo);

            // 容量外的第一条已截断，再撤销不会移除最早一笔
            host.Canvas.Undo( );
            var item = Assert.Single(host.Canvas.Strokes);
            Assert.Same(first, item);
        });
    }

    [Fact]
    public void SwapHistory_SavedDepth_RestoresUndoRedo( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            host.Canvas.Strokes.Add(MakeStroke(100, 100, 200, 100));
            host.Canvas.Strokes.Add(MakeStroke(100, 200, 200, 200));
            host.Canvas.Undo( );
            Assert.Single(host.Canvas.Strokes);

            host.Canvas.SwapHistory(out var saved, null);
            Assert.False(host.Canvas.CanUndo);
            Assert.False(host.Canvas.CanRedo);

            host.Canvas.SwapHistory(out _, saved);
            Assert.True(host.Canvas.CanUndo);
            Assert.True(host.Canvas.CanRedo);

            host.Canvas.Redo( );
            Assert.Equal(2, host.Canvas.Strokes.Count);

            host.Canvas.Undo( );
            Assert.Single(host.Canvas.Strokes);
        });
    }

    [Fact]
    public void SwapHistory_NullSnapshot_ClearsHistory( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            host.Canvas.Strokes.Add(MakeStroke(100, 100, 200, 100));
            Assert.True(host.Canvas.CanUndo);

            host.Canvas.SwapHistory(out var old, null);

            Assert.NotNull(old);
            Assert.False(host.Canvas.CanUndo);
            Assert.False(host.Canvas.CanRedo);
        });
    }

    private static System.Windows.Ink.Stroke MakeStroke(double x1, double y1, double x2, double y2)
    {
        return new System.Windows.Ink.Stroke(
            [new StylusPoint(x1, y1, 0.5f), new StylusPoint(x2, y2, 0.5f)],
            new System.Windows.Ink.DrawingAttributes
            {
                Color = System.Windows.Media.Colors.Black,
                Width = 3,
                Height = 3
            });
    }
}
