using System.Windows;

namespace InkCanvasNext.Tests;

public class RawMousePathTests
{
    [Fact]
    public void Distribute_MonotonicReports_KeepsEveryPointAndEndsAtCursor( )
    {
        var deltas = new[]
        {
            new RawMouseDelta(10, 0, 1),
            new RawMouseDelta(10, 0, 2),
            new RawMouseDelta(10, 0, 3),
            new RawMouseDelta(10, 0, 4)
        };

        var points = RawMousePath.Distribute(deltas, new Point(0, 0), new Point(40, 0));

        Assert.Equal(4, points.Count);
        Assert.Equal(10, points[0].X, 6);
        Assert.Equal(20, points[1].X, 6);
        Assert.Equal(30, points[2].X, 6);
        Assert.Equal(40, points[3].X, 6);
    }

    [Fact]
    public void Distribute_ReversingReports_PreservesDirectionAndAnchorsEnd( )
    {
        var deltas = new[]
        {
            new RawMouseDelta(10, 0, 1),
            new RawMouseDelta(10, 0, 2),
            new RawMouseDelta(-5, 0, 3),
            new RawMouseDelta(-5, 0, 4)
        };

        var points = RawMousePath.Distribute(deltas, new Point(0, 0), new Point(10, 0));

        Assert.Equal(4, points.Count);
        Assert.True(points[1].X > points[2].X);
        Assert.Equal(10, points[^1].X, 6);
        Assert.Equal(0, points[^1].Y, 6);
    }

    [Fact]
    public void Distribute_EmptyOrStationary_ReturnsEmpty( )
    {
        Assert.Empty(RawMousePath.Distribute([], new Point(5, 5), new Point(20, 20)));
        Assert.Empty(RawMousePath.Distribute([new RawMouseDelta(0, 0, 1)], new Point(5, 5), new Point(5, 5)));
    }
}
