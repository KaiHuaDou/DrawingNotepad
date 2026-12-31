using System;

namespace InkCanvasNext;

/// <summary>
/// One Euro 一阶低通滤波状态：输入变化越快截止频率越高
/// </summary>
internal readonly record struct OneEuroFilter
{
    /// <summary>
    /// 低速截止频率，Hz
    /// </summary>
    internal const double MinCutoff = 2.0;

    /// <summary>
    /// 速度对截止频率的增益，单位 1/DIP
    /// </summary>
    internal const double Beta = 0.01;

    /// <summary>
    /// 速度估计的低通截止频率，Hz
    /// </summary>
    internal const double DerivativeCutoff = 2.0;

    /// <summary>
    /// 截止频率上限，Hz
    /// </summary>
    internal const double MaxCutoff = 25.0;

    private const double MinDeltaSeconds = 0.001;
    private const double MaxDeltaSeconds = 0.1;
    private const double FallbackDeltaSeconds = 1.0 / 120.0;
    private const long NoTimestamp = long.MinValue;

    internal double Value { get; init; }

    internal double Speed { get; init; }

    internal double LastInput { get; init; }

    internal long LastTime { get; init; }

    /// <summary>
    /// 以指定输入作为初值，速度从 0 开始
    /// </summary>
    internal static OneEuroFilter Start(double value)
    {
        return new( ) { Value = value, LastInput = value, LastTime = NoTimestamp };
    }

    /// <summary>
    /// 推进一个采样，返回新的滤波状态
    /// </summary>
    internal OneEuroFilter Step(double input, long timestamp)
    {
        if (!double.IsFinite(input))
        {
            return this;
        }

        var dt = ResolveDeltaSeconds(timestamp);
        var slope = (input - LastInput) / dt;
        var derivativeAlpha = Alpha(DerivativeCutoff, dt);
        var speed = derivativeAlpha * slope + (1 - derivativeAlpha) * Speed;
        var cutoff = Math.Min(MaxCutoff, MinCutoff + Beta * Math.Abs(speed));
        var alpha = Alpha(cutoff, dt);
        var value = alpha * input + (1 - alpha) * Value;

        return new( )
        {
            Value = value,
            Speed = speed,
            LastInput = input,
            LastTime = timestamp
        };
    }

    private double ResolveDeltaSeconds(long timestamp)
    {
        if (LastTime == NoTimestamp)
        {
            return FallbackDeltaSeconds;
        }

        var milliseconds = unchecked((uint) (timestamp - LastTime));
        if (milliseconds == 0)
        {
            return FallbackDeltaSeconds;
        }

        var seconds = milliseconds / 1000.0;
        return Math.Clamp(seconds, MinDeltaSeconds, MaxDeltaSeconds);
    }

    private static double Alpha(double cutoff, double dt)
    {
        var tau = 1.0 / (2.0 * Math.PI * cutoff);
        return 1.0 / (1.0 + tau / dt);
    }
}
