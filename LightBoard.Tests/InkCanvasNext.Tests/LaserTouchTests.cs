using System.Windows;
using System.Windows.Ink;
using System.Windows.Input;

namespace InkCanvasNext.Tests;

/// <summary>激光笔的输入接入、手势取消与生命周期清空</summary>
public class LaserTouchTests
{
    [Fact]
    public void Draw_AddsNoStrokes( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            host.Mode = InkCanvasNextMode.Laser;
            var start = new Point(200, 200);
            var end = TestPoints.BeyondDisplacement(host, start);
            var device = host.Device( );

            device.Down(host.Target, start);
            device.Move(host.Target, end);
            device.Up(host.Target, end);

            Assert.Empty(host.Canvas.Strokes);
            Assert.True(host.Canvas.Laser.VisualCount > 0);
            Assert.True(SessionAssert.Idle(host.Canvas));
        });
    }

    [Fact]
    public void Mouse_Laser_DrawsWithoutStrokes( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            host.Mode = InkCanvasNextMode.Laser;
            var start = new Point(100, 100);
            var end = TestPoints.BeyondDisplacement(host, start);
            var pointer = host.Canvas.MousePointer;

            pointer.Down(start);
            pointer.Move(end);
            pointer.Up(end);

            Assert.Empty(host.Canvas.Strokes);
            Assert.True(host.Canvas.Laser.VisualCount > 0);
            Assert.True(SessionAssert.Idle(host.Canvas));
        });
    }

    [Fact]
    public void Tap_LeavesOneVisual( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            host.Mode = InkCanvasNextMode.Laser;
            var point = new Point(200, 200);
            var device = host.Device( );

            device.Down(host.Target, point);
            device.Up(host.Target, point);

            Assert.Equal(1, host.Canvas.Laser.VisualCount);
            Assert.Empty(host.Canvas.Strokes);
        });
    }

    [Fact]
    public void Expire_ClearsTrail( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            host.Mode = InkCanvasNextMode.Laser;
            var start = new Point(200, 200);
            var end = TestPoints.BeyondDisplacement(host, start);
            var device = host.Device( );

            device.Down(host.Target, start);
            device.Move(host.Target, end);
            device.Up(host.Target, end);

            host.Canvas.Laser.Expire(host.Canvas.Laser.Now + host.Canvas.Laser.Lifetime + 1);

            Assert.Equal(0, host.Canvas.Laser.VisualCount);
            Assert.False(host.Canvas.Laser.IsFrameHooked);
        });
    }

    [Fact]
    public void SecondCloseFinger_DiscardsTrailAndZooms( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            host.Mode = InkCanvasNextMode.Laser;
            var start = new Point(200, 200);
            var first = host.Device( );
            var second = host.Device( );

            first.Down(host.Target, start);
            second.Down(host.Target, TestPoints.CloseTo(host, start));

            Assert.True(SessionAssert.ViewTransform(host.Canvas));
            Assert.Equal(0, host.Canvas.Laser.VisualCount);
            Assert.Empty(host.Canvas.Strokes);
        });
    }

    [Fact]
    public void SecondFarFinger_DiscardsTrailAndEntersEvalPan( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            host.Mode = InkCanvasNextMode.Laser;
            var start = new Point(200, 200);
            var first = host.Device( );
            var second = host.Device( );

            first.Down(host.Target, start);
            second.Down(host.Target, TestPoints.FarFrom(host, start));

            Assert.True(SessionAssert.ViewTransform(host.Canvas));
            Assert.Equal(0, host.Canvas.Laser.VisualCount);
            Assert.Empty(host.Canvas.Strokes);
        });
    }

    [Fact]
    public void DrawnTrail_SecondFinger_KeepsTrail( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            host.Mode = InkCanvasNextMode.Laser;
            var start = new Point(200, 200);
            var end = TestPoints.BeyondDisplacement(host, start);
            var first = host.Device( );
            var second = host.Device( );

            first.Down(host.Target, start);
            first.Move(host.Target, end);
            second.Down(host.Target, TestPoints.CloseTo(host, end));

            // 激光按主操作多指输出处理：第二指加入后各自一条轨迹，已有轨迹继续
            Assert.True(SessionAssert.MultiDraw(host.Canvas));
            Assert.True(host.Canvas.Laser.VisualCount > 0);
            Assert.Empty(host.Canvas.Strokes);
        });
    }

    [Fact]
    public void FourCloseFingers_DoNotEnterPalmErase( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            host.Mode = InkCanvasNextMode.Laser;
            var points = TestPoints.CloseCluster(host, new Point(200, 200), 4);
            var devices = new[] { host.Device( ), host.Device( ), host.Device( ), host.Device( ) };

            for (var i = 0; i < devices.Length; i++)
            {
                devices[i].Down(host.Target, points[i]);
            }

            Assert.False(SessionAssert.PalmErase(host.Canvas));
            Assert.Equal(0, host.Canvas.Laser.VisualCount);
            Assert.Empty(host.Canvas.Strokes);
        });
    }

    [Fact]
    public void PalmContact_Erases( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            var touchPoint = new Point(150, 100);
            host.Canvas.Strokes.Add(MakeStroke(host.Canvas.TranslatePoint(touchPoint, host.Target)));
            host.Mode = InkCanvasNextMode.Laser;
            var device = host.Device( );

            device.Down(host.Target, touchPoint, new Size(400, 300));

            // 激光与荧光笔同规则开放掌擦
            Assert.True(SessionAssert.PalmErase(host.Canvas));
            Assert.True(host.Canvas.EraserActive);
            Assert.Empty(host.Canvas.Strokes);
        });
    }

    [Fact]
    public void SwitchToInk_KeepsTrailUntilExpired( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            host.Mode = InkCanvasNextMode.Laser;
            var start = new Point(200, 200);
            var device = host.Device( );

            device.Down(host.Target, start);
            device.Up(host.Target, start);
            host.Mode = InkCanvasNextMode.Ink;

            // 退出激光笔不抹掉已有轨迹，仍在途的轨迹按寿命自然消失
            Assert.True(host.Canvas.Laser.VisualCount > 0);
            Assert.True(host.Canvas.Laser.IsFrameHooked);

            host.Canvas.Laser.Expire(host.Canvas.Laser.Now + host.Canvas.Laser.Lifetime + 1);

            Assert.Equal(0, host.Canvas.Laser.VisualCount);
        });
    }

    [Fact]
    public void ReplaceStrokes_ClearsTrail( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            host.Mode = InkCanvasNextMode.Laser;
            var start = new Point(200, 200);
            var device = host.Device( );

            device.Down(host.Target, start);
            device.Up(host.Target, start);
            host.Canvas.Strokes = [];

            Assert.Equal(0, host.Canvas.Laser.VisualCount);
        });
    }

    [Fact]
    public void ReadOnly_ClearsTrail( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            host.Mode = InkCanvasNextMode.Laser;
            var start = new Point(200, 200);
            var device = host.Device( );

            device.Down(host.Target, start);
            device.Up(host.Target, start);
            host.Canvas.IsReadOnly = true;

            Assert.Equal(0, host.Canvas.Laser.VisualCount);
        });
    }

    [Fact]
    public void ContentShift_ShiftsTrail( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            host.Mode = InkCanvasNextMode.Laser;
            var start = new Point(200, 200);
            var device = host.Device( );

            device.Down(host.Target, start);
            device.Up(host.Target, start);

            var ink = new Stroke(
                [new StylusPoint(-100, 100), new StylusPoint(-50, 100)],
                new DrawingAttributes( ));
            host.Canvas.Strokes.Add(ink);
            host.Canvas.EnsureStrokesFit( );

            Assert.True(host.ContentShift.X > 0);
            Assert.Equal(host.ContentShift, host.Canvas.Laser.ContentOffset);
        });
    }

    [Fact]
    public void Draw_IntermediateBatch_AppendsEveryLaserPoint( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            host.Mode = InkCanvasNextMode.Laser;
            var start = new Point(100, 100);
            var end = TestPoints.BeyondDisplacement(host, start);
            var span = (end.X - start.X) / 18;
            var intermediates = Enumerable.Range(1, 18)
                .Select(i => new Point(start.X + span * i, start.Y))
                .ToArray( );
            var device = host.Device( );

            device.Down(host.Target, start);
            device.Move(host.Target, end, intermediates);
            device.Up(host.Target, end);

            Assert.True(host.Canvas.Laser.VisualCount > 1);
        });
    }

    private static Stroke MakeStroke(Point center)
    {
        return new Stroke(
            [new StylusPoint(center.X - 50, center.Y), new StylusPoint(center.X + 50, center.Y)],
            new DrawingAttributes( ));
    }
}
