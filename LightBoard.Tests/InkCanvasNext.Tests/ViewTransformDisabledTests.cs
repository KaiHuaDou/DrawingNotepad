using System.Linq;
using System.Windows;
using System.Windows.Ink;
using System.Windows.Input;
using System.Windows.Media;

using LightBoard.Tests.Toolbar;

namespace InkCanvasNext.Tests;

/// <summary>关闭视口变换后多指逐指独立执行当前工具</summary>
public class ViewTransformDisabledTests
{
    private static readonly Point P1 = new(100, 100);

    [Theory]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    public void ViewTransformDisabled_MultipleFingers_DrawIndependentStrokes(int fingers)
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost(options: new( ) { ViewTransformEnabled = false });
            var points = TestPoints.CloseCluster(host, P1, fingers);
            var ends = points.Select(point => TestPoints.BeyondDisplacement(host, point)).ToArray( );
            var view = host.Canvas.CurrentView;
            var devices = Enumerable.Range(0, fingers).Select(_ => host.Device( )).ToArray( );
            for (var i = 0; i < fingers; i++)
            {
                devices[i].Down(host.Target, points[i]);
            }

            var snapshot = host.Canvas.CaptureDebugSnapshot( );
            Assert.Equal(fingers, snapshot.Sessions.Length);
            Assert.All(snapshot.Sessions, session =>
            {
                Assert.Equal(BehaviorKind.Primary, session.Position.Kind);
                Assert.Equal(SessionPhase.Pending, session.Position.Phase);
            });
            Assert.Equal(view, host.Canvas.CurrentView);

            for (var i = 0; i < fingers; i++)
            {
                devices[i].Move(host.Target, ends[i]);
            }

            snapshot = host.Canvas.CaptureDebugSnapshot( );
            Assert.Equal(fingers, snapshot.Sessions.Length);
            Assert.All(snapshot.Sessions, session =>
            {
                Assert.Equal(BehaviorKind.Primary, session.Position.Kind);
                Assert.Equal(SessionPhase.Active, session.Position.Phase);
            });
            Assert.Equal(view, host.Canvas.CurrentView);

            for (var i = 0; i < fingers; i++)
            {
                devices[i].Up(host.Target, ends[i]);
            }

            Assert.Equal(fingers, host.Canvas.Strokes.Count);
            Assert.Equal(view, host.Canvas.CurrentView);
            Assert.True(SessionAssert.Idle(host.Canvas));
        });
    }

    [Theory]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    public void ViewTransformDisabled_CloseFingersOnEraseArea_ActivateOneEraser(int fingers)
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost(options: new( ) { ViewTransformEnabled = false });
            host.Mode = InkCanvasNextMode.EraseArea;
            var points = Enumerable.Range(0, fingers)
                .Select(index => new Point(P1.X + index * 10, P1.Y))
                .ToArray( );
            var view = host.Canvas.CurrentView;
            var devices = Enumerable.Range(0, fingers).Select(_ => host.Device( )).ToArray( );
            for (var i = 0; i < fingers; i++)
            {
                devices[i].Down(host.Target, points[i]);
            }

            var session = Assert.Single(host.Canvas.CaptureDebugSnapshot( ).Sessions);
            Assert.Equal(BehaviorKind.Erase, session.Position.Kind);
            Assert.Equal(fingers, session.Fingers);
            Assert.True(session.Eraser is { Active: true });
            Assert.Equal(view, host.Canvas.CurrentView);

            for (var i = 0; i < fingers; i++)
            {
                devices[i].Up(host.Target, points[i]);
            }

            Assert.True(SessionAssert.Idle(host.Canvas));
        });
    }

    [Theory]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    public void ViewTransformDisabled_FarFingersOnEraseArea_ActivateIndependentErasers(int fingers)
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost(options: new( ) { ViewTransformEnabled = false });
            host.Mode = InkCanvasNextMode.EraseArea;
            var step = host.Canvas.EraserDiameter / 2 + host.Canvas.options.EraserJoinDistance + 40;
            var points = Enumerable.Range(0, fingers)
                .Select(index => new Point(P1.X + index * step, P1.Y))
                .ToArray( );
            var view = host.Canvas.CurrentView;
            var devices = Enumerable.Range(0, fingers).Select(_ => host.Device( )).ToArray( );
            for (var i = 0; i < fingers; i++)
            {
                devices[i].Down(host.Target, points[i]);
            }

            var snapshot = host.Canvas.CaptureDebugSnapshot( );
            Assert.Equal(fingers, snapshot.Sessions.Length);
            Assert.All(snapshot.Sessions, session =>
            {
                Assert.Equal(BehaviorKind.Erase, session.Position.Kind);
                Assert.Equal(1, session.Fingers);
                Assert.True(session.Eraser is { Active: true });
            });
            Assert.Equal(view, host.Canvas.CurrentView);

            for (var i = 0; i < fingers; i++)
            {
                devices[i].Up(host.Target, points[i]);
            }

            Assert.True(SessionAssert.Idle(host.Canvas));
        });
    }

    [Theory]
    [InlineData(2)]
    [InlineData(3)]
    public void ViewTransformDisabled_MultipleFingers_StampTogether(int fingers)
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost(options: new( ) { ViewTransformEnabled = false });
            host.Canvas.Strokes.Add(TestStrokes.MakeStroke( ));
            TestSelection.ForceSelection(host.Canvas, host.Canvas.Strokes);
            host.Canvas.DrawingAttributes = host.Canvas.DrawingAttributes with { Stamp = StampAction.Clone };

            var points = Enumerable.Range(0, fingers)
                .Select(index => new Point(P1.X + index * 160, P1.Y))
                .ToArray( );
            var ends = points.Select(point => new Point(point.X + 20, point.Y + 10)).ToArray( );
            var devices = Enumerable.Range(0, fingers).Select(_ => host.Device( )).ToArray( );
            for (var i = 0; i < fingers; i++)
            {
                devices[i].Down(host.Target, points[i]);
            }

            var snapshot = host.Canvas.CaptureDebugSnapshot( );
            Assert.Equal(fingers, snapshot.Sessions.Length);
            Assert.All(snapshot.Sessions, session =>
            {
                Assert.Equal(BehaviorKind.Primary, session.Position.Kind);
                Assert.True(session.Primary is { StampArmed: true });
            });
            Assert.Single(host.Canvas.Strokes);

            for (var i = 0; i < fingers; i++)
            {
                devices[i].Up(host.Target, ends[i]);
            }

            Assert.Equal(1 + fingers, host.Canvas.Strokes.Count);
            Assert.True(SessionAssert.Idle(host.Canvas));
        });
    }

    [Fact]
    public void ViewTransformDisabled_FiveCloseFingers_EntersPalmErase( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost(options: new( ) { ViewTransformEnabled = false });
            var cluster = TestPoints.CloseCluster(host, P1, 5);
            foreach (var point in cluster)
            {
                host.Device( ).Down(host.Target, point);
            }

            Assert.True(SessionAssert.PalmErase(host.Canvas));
            Assert.False(SessionAssert.ViewTransform(host.Canvas));
        });
    }

    [Fact]
    public void ViewTransformDisabled_PalmFingersFour_ThreeDrawAndFourErase( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost(options: new( )
            {
                ViewTransformEnabled = false,
                PalmEraseFingers = 4
            });
            var cluster = TestPoints.CloseCluster(host, P1, 4);
            for (var i = 0; i < 3; i++)
            {
                host.Device( ).Down(host.Target, cluster[i]);
            }

            Assert.Equal(3, host.Canvas.CaptureDebugSnapshot( ).Sessions.Length);
            Assert.False(SessionAssert.PalmErase(host.Canvas));

            host.Device( ).Down(host.Target, cluster[3]);

            Assert.True(SessionAssert.PalmErase(host.Canvas));
            Assert.False(SessionAssert.ViewTransform(host.Canvas));
        });
    }

    [Fact]
    public void ViewTransformDisabled_SelectTwoCloseFingers_KeepsViewAndSelection( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost(options: new( ) { ViewTransformEnabled = false });
            host.Mode = InkCanvasNextMode.Select;
            var points = TestPoints.CloseCluster(host, P1, 2);
            var view = host.Canvas.CurrentView;
            var a = host.Device( );
            var b = host.Device( );
            a.Down(host.Target, points[0]);
            b.Down(host.Target, points[1]);
            Assert.False(SessionAssert.ViewTransform(host.Canvas));
            Assert.True(SessionAssert.Selection(host.Canvas));

            var endA = new Point(points[0].X + 30, points[0].Y + 30);
            var endB = new Point(points[1].X + 30, points[1].Y + 30);
            a.Move(host.Target, endA);
            b.Move(host.Target, endB);
            Assert.Equal(view, host.Canvas.CurrentView);

            a.Up(host.Target, endA);
            b.Up(host.Target, endB);
            Assert.True(SessionAssert.Idle(host.Canvas));
        });
    }
}
