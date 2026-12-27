using System.Linq;
using System.Windows;

namespace InkCanvasNext.Tests;

/// <summary>自绘笔画采样序列：激活事件补齐按下点与中间点，重复坐标只保留一个</summary>
public class TouchSampleOrderTests
{
    private static readonly Point Start = new(100, 100);

    [Fact]
    public void ActivationEvent_KeepsDownAndIntermediateSamples_InOrder( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            var end = TestPoints.BeyondDisplacement(host, Start);
            var span = end.X - Start.X;
            var intermediate1 = new Point(Start.X + span * 0.4, Start.Y);
            var intermediate2 = new Point(Start.X + span * 0.8, Start.Y);
            var finger = host.Device( );

            finger.Down(host.Target, Start);
            finger.Move(host.Target, end, [intermediate1, intermediate2]);
            Assert.True(SessionAssert.Draw(host.Canvas));

            finger.Move(host.Target, end);
            finger.Up(host.Target, end);

            var stroke = Assert.Single(host.Canvas.Strokes);
            var xs = stroke.StylusPoints.Select(point => Math.Round(point.X, 3)).ToArray( );
            Assert.Equal(
                new[] { Start.X, intermediate1.X, intermediate2.X, end.X }.Select(x => Math.Round(x, 3)),
                xs);
        });
    }
}
