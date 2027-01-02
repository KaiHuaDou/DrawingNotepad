using System;
using System.Windows;
using System.Windows.Input;

// 对应：LightBoard/InkCanvasNext/Rendering/StrokeCurveInterpolator.cs
namespace InkCanvasNext.Tests;

/// <summary>
/// 笔画曲线插值：固定时间步长控制点数密度、锚点依次经过、封口后点集不变、收笔终点精确
/// </summary>
public class StrokeCurveInterpolatorTests
{
    [Fact]
    public void AddBatch_SinglePoint_PublishesFirstPointImmediately( )
    {
        var interpolator = new StrokeCurveInterpolator( );
        var output = new List<CurvePoint>( );
        var point = new StylusPoint(12, 34, 0.5f);

        interpolator.AddBatch([point], 100, output);
        var preview = new List<CurvePoint>( );
        interpolator.GetPreview(preview);

        var item = Assert.Single(output);
        Assert.Equal(12, item.Point.X);
        Assert.Equal(34, output[0].Point.Y);
        Assert.Empty(preview);
        Assert.True(item.FromInput);
    }

    [Fact]
    public void AddBatch_TwoPointsWithoutThird_WaitsForSealAndPreviewsLatestPoint( )
    {
        var interpolator = new StrokeCurveInterpolator( );
        var sealedPoints = new List<CurvePoint>( );
        var preview = new List<CurvePoint>( );

        interpolator.AddBatch([new StylusPoint(0, 0, 0.5f)], 0, sealedPoints);
        interpolator.AddBatch([new StylusPoint(40, 10, 0.5f)], 16, sealedPoints);
        interpolator.GetPreview(preview);

        Assert.Single(sealedPoints);
        Assert.NotEmpty(preview);
        Assert.Equal(40, preview[^1].Point.X, 4);
        Assert.Equal(10, preview[^1].Point.Y, 4);
        Assert.True(preview[^1].FromInput);
        Assert.Contains(preview, p => !p.FromInput);
    }

    [Fact]
    public void EvaluateSegment_UnequalDurationsWithSameChord_PointCountFollowsDuration( )
    {
        var start = new TimedSample(new Point(0, 0), 0.5f, 0);
        var slowEnd = new TimedSample(new Point(20, 0), 0.5f, 8);
        var fastSpanEnd = new TimedSample(new Point(20, 0), 0.5f, 40);
        var slow = new List<CurvePoint>( );
        var longSpan = new List<CurvePoint>( );

        StrokeCurveInterpolator.EvaluateSegment(start, slowEnd, new Vector(2500, 0), new Vector(2500, 0), slow, true);
        StrokeCurveInterpolator.EvaluateSegment(start, fastSpanEnd, new Vector(500, 0), new Vector(500, 0), longSpan, true);

        Assert.Equal(2, slow.Count);
        Assert.Equal(10, longSpan.Count);
    }

    [Fact]
    public void AddBatch_AppendingLaterPoints_KeepsSealedPointsUnchanged( )
    {
        var interpolator = new StrokeCurveInterpolator( );
        var output = new List<CurvePoint>( );
        interpolator.AddBatch(
        [
            new StylusPoint(0, 0, 0.5f),
            new StylusPoint(30, 4, 0.5f),
            new StylusPoint(70, 18, 0.5f),
            new StylusPoint(120, 40, 0.5f)
        ], 64, output);

        Assert.True(output.Count > 2);
        var sealedCount = output.Count;
        var snapshot = output.Select(p => (p.Point.X, p.Point.Y, p.Point.PressureFactor)).ToArray( );

        interpolator.AddBatch(
        [
            new StylusPoint(180, 10, 0.5f),
            new StylusPoint(230, -20, 0.5f)
        ], 96, output);
        var preview = new List<CurvePoint>( );
        interpolator.GetPreview(preview);
        interpolator.Finish(output);

        for (var i = 0; i < sealedCount; i++)
        {
            Assert.Equal(snapshot[i].X, output[i].Point.X, 6);
            Assert.Equal(snapshot[i].Y, output[i].Point.Y, 6);
            Assert.Equal(snapshot[i].PressureFactor, output[i].Point.PressureFactor, 5);
        }
    }

    [Fact]
    public void AddBatch_PolylineAnchors_PassesThroughEachAnchorInOrder( )
    {
        var interpolator = new StrokeCurveInterpolator( );
        var anchors = new[]
        {
            new StylusPoint(0, 0, 0.5f),
            new StylusPoint(25, 5, 0.5f),
            new StylusPoint(60, 40, 0.5f),
            new StylusPoint(45, 90, 0.5f),
            new StylusPoint(90, 130, 0.5f)
        };
        var output = new List<CurvePoint>( );
        for (var i = 0; i < anchors.Length; i++)
        {
            interpolator.AddBatch([anchors[i]], i * 12, output);
        }

        interpolator.Finish(output);

        var searchFrom = 0;
        foreach (var anchor in anchors)
        {
            var found = -1;
            for (var i = searchFrom; i < output.Count; i++)
            {
                if (Math.Abs(output[i].Point.X - anchor.X) < 1e-4
                    && Math.Abs(output[i].Point.Y - anchor.Y) < 1e-4)
                {
                    found = i;
                    break;
                }
            }

            Assert.True(found >= searchFrom, $"未按顺序找到锚点 ({anchor.X}, {anchor.Y})");
            searchFrom = found + 1;
        }
    }

    [Fact]
    public void Finish_UnevenCurve_EndsExactlyAtLastRawPoint( )
    {
        var interpolator = new StrokeCurveInterpolator( );
        var output = new List<CurvePoint>( );
        interpolator.AddBatch(
        [
            new StylusPoint(0, 0, 0.5f),
            new StylusPoint(50, 30, 0.5f),
            new StylusPoint(80, -10, 0.5f),
            new StylusPoint(75, -35, 0.5f)
        ], 60, output);
        var finishOutput = new List<CurvePoint>( );
        interpolator.Finish(finishOutput);
        output.AddRange(finishOutput);

        Assert.Equal(75, output[^1].Point.X, 5);
        Assert.Equal(-35, output[^1].Point.Y, 5);
    }

    [Fact]
    public void AddBatch_SameEventTimestamp_KeepsForwardProgress( )
    {
        var interpolator = new StrokeCurveInterpolator( );
        var output = new List<CurvePoint>( );
        for (var i = 0; i < 12; i++)
        {
            interpolator.AddBatch([new StylusPoint(i * 15, Math.Sin(i) * 10, 0.5f)], 0, output);
        }

        var finishOutput = new List<CurvePoint>( );
        interpolator.Finish(finishOutput);
        output.AddRange(finishOutput);

        for (var i = 1; i < output.Count; i++)
        {
            Assert.True(output[i].Point.X >= output[i - 1].Point.X - 1e-6);
        }

        Assert.Equal(11 * 15, output[^1].Point.X, 4);
    }

    [Fact]
    public void Finish_AfterFinish_IgnoresFurtherInput( )
    {
        var interpolator = new StrokeCurveInterpolator( );
        var output = new List<CurvePoint>( );
        interpolator.AddBatch([new StylusPoint(0, 0, 0.5f), new StylusPoint(20, 0, 0.5f)], 16, output);
        interpolator.Finish(output);
        var countAfterFinish = output.Count;

        interpolator.AddBatch([new StylusPoint(80, 80, 0.5f)], 64, output);
        interpolator.Finish(output);

        Assert.Equal(countAfterFinish, output.Count);
    }

    [Fact]
    public void AddBatch_CurvedInput_MarksOnlySamplesAsInput( )
    {
        var interpolator = new StrokeCurveInterpolator( );
        var anchors = new[]
        {
            new StylusPoint(0, 0, 0.5f),
            new StylusPoint(60, 20, 0.5f),
            new StylusPoint(120, 0, 0.5f)
        };
        var output = new List<CurvePoint>( );
        for (var i = 0; i < anchors.Length; i++)
        {
            interpolator.AddBatch([anchors[i]], i * 32, output);
        }

        interpolator.Finish(output);

        var input = output.Where(p => p.FromInput).ToList( );
        Assert.Equal(anchors.Length, input.Count);
        for (var i = 0; i < anchors.Length; i++)
        {
            Assert.Equal(anchors[i].X, input[i].Point.X, 5);
            Assert.Equal(anchors[i].Y, input[i].Point.Y, 5);
        }

        Assert.Contains(output, p => !p.FromInput);
        Assert.True(output[0].FromInput);
        Assert.True(output[^1].FromInput);
    }
}
