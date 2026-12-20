using System;

namespace InkCanvasNext.Tests;

/// <summary>One Euro 指距滤波的数值行为</summary>
public class OneEuroFilterTests
{
    [Fact]
    public void Step_ConstantInput_KeepsInitialValue( )
    {
        var filter = OneEuroFilter.Start(120);

        for (var i = 1; i <= 20; i++)
        {
            filter = filter.Step(120, i * 8);
        }

        Assert.Equal(120, filter.Value, 12);
    }

    [Fact]
    public void Step_AbruptJump_FirstSampleStronglyAttenuated( )
    {
        var filter = OneEuroFilter.Start(100).Step(200, 8);

        Assert.True(filter.Value > 100);
        Assert.True(filter.Value < 150, $"首帧输出 {filter.Value} 过大");
        Assert.True(filter.Speed > 0);
    }

    [Fact]
    public void Step_AlternatingJitter_StaysNearMean( )
    {
        var filter = OneEuroFilter.Start(100);

        for (var i = 0; i < 40; i++)
        {
            filter = filter.Step(i % 2 == 0 ? 105 : 95, i * 8);
        }

        Assert.InRange(filter.Value, 99.0, 101.0);
    }

    [Fact]
    public void Step_InvalidOrRepeatedTimestamp_KeepsFinite( )
    {
        var filter = OneEuroFilter.Start(100);
        filter = filter.Step(double.NaN, 8);
        Assert.Equal(100, filter.Value, 12);

        filter = filter.Step(120, 8);
        filter = filter.Step(80, 8);
        Assert.True(double.IsFinite(filter.Value));
        Assert.True(double.IsFinite(filter.Speed));
    }
}
