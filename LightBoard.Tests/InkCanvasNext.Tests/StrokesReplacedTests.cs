using System.Windows;
using System.Windows.Ink;

using static InkCanvasNext.Tests.SelectionTestHelpers;

namespace InkCanvasNext.Tests;

/// <summary>墨迹集合替换事件</summary>
public class StrokesReplacedTests
{
    [Fact]
    public void Strokes_Replace_RaisesWithOldAndNew( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            var previous = host.Canvas.Strokes;
            StrokesReplacedEventArgs? captured = null;
            host.Canvas.StrokesReplaced += (_, e) => captured = e;
            var next = new StrokeCollection { MakeStroke(new Point(100, 100), new Point(200, 100)) };

            host.Canvas.Strokes = next;

            Assert.NotNull(captured);
            Assert.Same(next, captured!.NewStrokes);
            Assert.Same(previous, captured.PreviousStrokes);
        });
    }
}
