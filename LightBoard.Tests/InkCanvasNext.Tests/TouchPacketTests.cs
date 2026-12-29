using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Input;

// 对应：LightBoard/InkCanvasNext/Input/TouchSamples.cs
namespace InkCanvasNext.Tests;

/// <summary>触摸事件采样规则：原生触摸只取报文点，外部设备保留当前点，真实短间距样本不被过滤</summary>
public class TouchPacketTests
{
    [Fact]
    public void NativePackets_SkipRoundedCurrentPoint( )
    {
        StaTest.Run(( ) =>
        {
            var device = new MockTouchDevice( );
            var intermediates = Packets(device, new Point(100, 100), new Point(646.223, 1007.870));
            var current = new TouchPoint(device, new Point(646, 1008), new Rect(646, 1008, 1, 1), TouchAction.Move);
            var samples = new List<StylusPoint>( );

            TouchSamples.Append(samples, intermediates, current, nativeTouch: true, upAtPreviousPosition: false);

            Assert.Equal(2, samples.Count);
            Assert.Equal(646.223, samples[1].X, 3);
            Assert.Equal(1007.87, samples[1].Y, 3);
        });
    }

    [Fact]
    public void NativeEmptyPacket_KeepsCurrentUnlessUpAtPreviousPosition( )
    {
        StaTest.Run(( ) =>
        {
            var device = new MockTouchDevice( );
            var current = new TouchPoint(device, new Point(50, 60), new Rect(50, 60, 1, 1), TouchAction.Move);
            var samples = new List<StylusPoint>( );

            TouchSamples.Append(samples, [], current, nativeTouch: true, upAtPreviousPosition: false);
            Assert.Single(samples);

            samples.Clear( );
            TouchSamples.Append(samples, [], current, nativeTouch: true, upAtPreviousPosition: true);
            Assert.Empty(samples);
        });
    }

    [Fact]
    public void CustomDevice_KeepsIntermediateAndCurrentPoints( )
    {
        StaTest.Run(( ) =>
        {
            var device = new MockTouchDevice( );
            var intermediates = Packets(device, new Point(10, 10), new Point(20, 20));
            var current = new TouchPoint(device, new Point(30, 30), new Rect(30, 30, 1, 1), TouchAction.Move);
            var samples = new List<StylusPoint>( );

            TouchSamples.Append(samples, intermediates, current, nativeTouch: false, upAtPreviousPosition: true);

            Assert.Equal(new[] { 10d, 20d, 30d }, samples.Select(point => point.X));
        });
    }

    [Fact]
    public void NativePackets_KeepShortRealSamples( )
    {
        StaTest.Run(( ) =>
        {
            var device = new MockTouchDevice( );
            var intermediates = Packets(
                device,
                new Point(646.223, 1007.870),
                new Point(646.472, 1007.934));
            var current = new TouchPoint(device, new Point(646, 1008), new Rect(646, 1008, 1, 1), TouchAction.Move);
            var samples = new List<StylusPoint>( );

            TouchSamples.Append(samples, intermediates, current, nativeTouch: true, upAtPreviousPosition: false);

            Assert.Equal(2, samples.Count);
        });
    }

    private static TouchPointCollection Packets(MockTouchDevice device, params Point[] positions)
    {
        var points = new TouchPointCollection( );
        foreach (var position in positions)
        {
            points.Add(new TouchPoint(device, position, new Rect(position, new Size(1, 1)), TouchAction.Move));
        }

        return points;
    }
}
