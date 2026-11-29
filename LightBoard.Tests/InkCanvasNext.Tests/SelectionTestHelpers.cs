using System.Linq;
using System.Windows;
using System.Windows.Ink;
using System.Windows.Input;
using System.Windows.Media;

namespace InkCanvasNext.Tests;

/// <summary>
/// 选区手势测试共用的坐标、宿主与断言
/// </summary>
internal static class SelectionTestHelpers
{
    public static readonly Point P1 = new(100, 100);

    /// <summary>双指几何断言用笔画：中间两个触点恰好落在两指基线上</summary>
    public static readonly Point[] PinchStrokePoints = [new(180, 96), new(200, 100), new(300, 100), new(320, 104)];

    /// <summary>第一指的结束点，与 P1 成 45 度，Shift 约束不影响结果</summary>
    public static readonly Point End1 = new(500, 500);

    /// <summary>附加指位置</summary>
    public static readonly Point Stray2 = new(260, 560);

    /// <summary>在 Select 模式下建好宿主，并用单指套索选中一条经过指定触点的笔画</summary>
    public static TouchHost CreateSelectHost(params Point[] strokePoints)
    {
        var host = new TouchHost( );
        host.Canvas.DrawingAttributes = host.Canvas.DrawingAttributes with { Mode = InkCanvasNextMode.Select };
        host.Canvas.Strokes.Add(MakeStroke(strokePoints));

        var lasso = host.Device( );
        lasso.Down(host.Target, new Point(150, 50));
        lasso.Move(host.Target, new Point(360, 50));
        lasso.Move(host.Target, new Point(360, 160));
        lasso.Move(host.Target, new Point(150, 160));
        lasso.Move(host.Target, new Point(150, 50));
        lasso.Up(host.Target, new Point(150, 50));

        Assert.Single(host.Canvas.SelectedStrokes);
        return host;
    }

    public static void AssertPoints(StylusPointCollection points, params Point[] expected)
    {
        Assert.Equal(expected.Length, points.Count);
        for (var i = 0; i < expected.Length; i++)
        {
            AssertPoint(points[i], expected[i].X, expected[i].Y);
        }
    }

    public static void AssertPoint(StylusPoint point, double x, double y)
    {
        Assert.Equal(x, point.X, 6);
        Assert.Equal(y, point.Y, 6);
    }

    public static Stroke MakeStroke(params Point[] points)
    {
        return new Stroke(
            [.. points.Select(p => new StylusPoint(p.X, p.Y, 0.5f))],
            new DrawingAttributes { Color = Colors.Black, Width = 3, Height = 3 });
    }
}
