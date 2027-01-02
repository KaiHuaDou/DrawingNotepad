using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Input;

namespace InkCanvasNext;

internal readonly record struct TimedSample(Point Position, float Pressure, double TimeMs);

internal readonly record struct CurvePoint(StylusPoint Point, bool FromInput);

/// <summary>
/// 未封口笔画插值器：按固定时间步长对 Hermite 曲线求值，已输出点固定不变，节点切线跨段接力保持方向连续
/// </summary>
internal sealed class StrokeCurveInterpolator
{
    // 固定时间步长使输出点数对应时间窗口，按点数取尾部的笔锋仍能反映速度
    internal const double StepMs = 4.0;

    private const int MaxStepsPerSegment = 16;
    private const double MaxTangentScale = 2.0;

    private readonly List<TimedSample> pending = [];
    private Vector startTangent;
    private bool hasStartTangent;
    private double lastTimeMs;
    private bool hasLastTime;
    private bool finished;

    internal void AddBatch(IReadOnlyList<StylusPoint> batch, double eventTimeMs, List<CurvePoint> output)
    {
        if (finished || batch.Count == 0)
        {
            return;
        }

        var baseTime = hasLastTime ? lastTimeMs : eventTimeMs - batch.Count * StepMs;
        var span = hasLastTime && eventTimeMs > lastTimeMs
            ? eventTimeMs - lastTimeMs
            : batch.Count * StepMs;
        for (var i = 0; i < batch.Count; i++)
        {
            var timeMs = baseTime + span * (i + 1) / batch.Count;
            var point = batch[i];
            AddSample(new TimedSample(new Point(point.X, point.Y), point.PressureFactor, timeMs), output);
        }

        lastTimeMs = baseTime + span;
        hasLastTime = true;
    }

    /// <summary>
    /// 取出尚未封口的末段预览点，末点为最新真实点，不改动内部缓冲
    /// </summary>
    internal void GetPreview(List<CurvePoint> output)
    {
        output.Clear( );
        if (finished || pending.Count < 2)
        {
            return;
        }

        var start = pending[0];
        var end = pending[1];
        var velocity = hasStartTangent ? startTangent : ChordVelocity(start, end);
        EvaluateSegment(start, end, velocity, ChordVelocity(start, end), output, true);
    }

    /// <summary>
    /// 收笔时把剩余未封口段按真实终点封口，保证终点与最后输入的真实点一致
    /// </summary>
    internal void Finish(List<CurvePoint> output)
    {
        if (finished)
        {
            return;
        }

        finished = true;
        if (pending.Count >= 2)
        {
            var start = pending[0];
            var end = pending[1];
            var velocity = hasStartTangent ? startTangent : ChordVelocity(start, end);
            EvaluateSegment(start, end, velocity, ChordVelocity(start, end), output, true);
        }

        pending.Clear( );
    }

    internal static void EvaluateSegment(
        TimedSample start,
        TimedSample end,
        Vector startVelocity,
        Vector endVelocity,
        List<CurvePoint> output,
        bool includeEndPoint)
    {
        var dtMs = end.TimeMs - start.TimeMs;
        if (dtMs <= 0)
        {
            if (includeEndPoint)
            {
                output.Add(new CurvePoint(new StylusPoint(end.Position.X, end.Position.Y, end.Pressure), FromInput: true));
            }

            return;
        }

        var chord = end.Position - start.Position;
        var steps = Math.Clamp((int)Math.Ceiling(dtMs / StepMs), 1, MaxStepsPerSegment);
        var c0 = LimitTangent(startVelocity * (dtMs / 1000.0), chord);
        var c1 = LimitTangent(endVelocity * (dtMs / 1000.0), chord);
        var count = includeEndPoint ? steps : steps - 1;
        for (var i = 1; i <= count; i++)
        {
            var s = (double)i / steps;
            var s2 = s * s;
            var s3 = s2 * s;
            var h00 = 2 * s3 - 3 * s2 + 1;
            var h10 = s3 - 2 * s2 + s;
            var h01 = -2 * s3 + 3 * s2;
            var h11 = s3 - s2;
            var x = h00 * start.Position.X + h10 * c0.X + h01 * end.Position.X + h11 * c1.X;
            var y = h00 * start.Position.Y + h10 * c0.Y + h01 * end.Position.Y + h11 * c1.Y;
            if (i == steps && includeEndPoint)
            {
                output.Add(new CurvePoint(new StylusPoint(end.Position.X, end.Position.Y, end.Pressure), FromInput: true));
                continue;
            }

            var pressure = start.Pressure + (end.Pressure - start.Pressure) * (float)s;
            output.Add(new CurvePoint(new StylusPoint(x, y, pressure), FromInput: false));
        }
    }

    private static Vector ChordVelocity(TimedSample from, TimedSample to)
    {
        var dtSec = (to.TimeMs - from.TimeMs) / 1000.0;
        return dtSec > 1e-6 ? (to.Position - from.Position) / dtSec : new Vector(0, 0);
    }

    private static Vector LimitTangent(Vector offset, Vector chord)
    {
        var length = offset.Length;
        var limit = MaxTangentScale * chord.Length;
        return length > limit && length > 1e-9 ? offset * (limit / length) : offset;
    }

    private void AddSample(TimedSample sample, List<CurvePoint> output)
    {
        if (pending.Count > 0
            && (sample.Position - pending[^1].Position).LengthSquared <= TouchSamples.SamePointDistance2)
        {
            return;
        }

        pending.Add(sample);
        if (pending.Count == 1)
        {
            output.Add(new CurvePoint(new StylusPoint(sample.Position.X, sample.Position.Y, sample.Pressure), FromInput: true));
            return;
        }

        if (pending.Count == 2 && !hasStartTangent)
        {
            startTangent = ChordVelocity(pending[0], pending[1]);
            hasStartTangent = true;
        }

        while (pending.Count >= 3)
        {
            SealNext(output);
        }
    }

    private void SealNext(List<CurvePoint> output)
    {
        var start = pending[0];
        var middle = pending[1];
        var next = pending[2];
        var startVelocity = hasStartTangent ? startTangent : ChordVelocity(start, middle);
        var endVelocity = next.TimeMs > start.TimeMs
            ? (next.Position - start.Position) / ((next.TimeMs - start.TimeMs) / 1000.0)
            : ChordVelocity(start, middle);

        EvaluateSegment(start, middle, startVelocity, endVelocity, output, true);
        startTangent = endVelocity;
        hasStartTangent = true;
        pending.RemoveAt(0);
    }
}
