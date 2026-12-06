using System;

// 对应：LightBoard/InkCanvasNext/Gestures.cs
namespace InkCanvasNext.Tests;

/// <summary>双指缩放平滑映射的对外行为</summary>
public class ZoomSmoothTests
{
    [Fact]
    public void Smooth_AtUnitRatio_ReturnsUnit( )
    {
        foreach (var lag in new[] { 0.01, 0.05, 0.2, 0.5 })
        {
            Assert.Equal(1, InkCanvasNext.Smooth(1, lag), 12);
        }
    }

    [Fact]
    public void Smooth_ZeroLag_ReturnsRatio( )
    {
        foreach (var ratio in new[] { 0.2, 0.8, 1.0, 1.2, 5.0 })
        {
            Assert.Equal(ratio, InkCanvasNext.Smooth(ratio, 0));
        }
    }

    [Fact]
    public void Smooth_IncreasingRatio_IncreasesOutput( )
    {
        const double Lag = 0.05;
        var previous = 0.0;

        for (var ratio = 0.2; ratio <= 5.0; ratio += 0.01)
        {
            var value = InkCanvasNext.Smooth(ratio, Lag);
            Assert.True(value > previous, $"ratio {ratio} 的输出未递增");
            previous = value;
        }
    }

    [Fact]
    public void Smooth_AnyRatio_StaysWithinMultiplicativeLag( )
    {
        const double Lag = 0.2;
        var lower = Math.Exp(-Lag);
        var upper = Math.Exp(Lag);

        foreach (var ratio in new[] { 0.05, 0.2, 0.5, 0.8, 1.0, 1.25, 2.0, 5.0, 20.0 })
        {
            var value = InkCanvasNext.Smooth(ratio, Lag);
            Assert.InRange(value, ratio * lower - 1e-12, ratio * upper + 1e-12);
        }
    }

    [Fact]
    public void Smooth_InverseRatios_KeepProductAtOne( )
    {
        const double Lag = 0.1;

        foreach (var ratio in new[] { 0.25, 0.5, 0.8, 1.25, 2.0, 4.0 })
        {
            var product = InkCanvasNext.Smooth(ratio, Lag) * InkCanvasNext.Smooth(1 / ratio, Lag);
            Assert.Equal(1, product, 10);
        }
    }

    [Fact]
    public void Smooth_SampledSlope_NeverExceedsExponentialLag( )
    {
        const double Lag = 0.2;
        const double Step = 0.001;
        var limit = Math.Exp(Lag);

        for (var ratio = 0.2; ratio <= 5.0 - Step; ratio += Step)
        {
            var slope = (InkCanvasNext.Smooth(ratio + Step, Lag) - InkCanvasNext.Smooth(ratio, Lag)) / Step;
            Assert.True(slope <= limit + 1e-3, $"ratio {ratio} 的斜率 {slope} 超过 {limit}");
        }
    }
}
