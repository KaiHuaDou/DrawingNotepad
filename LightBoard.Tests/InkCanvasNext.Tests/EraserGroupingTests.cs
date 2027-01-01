using System.Linq;
using System.Windows;
using System.Windows.Ink;
using System.Windows.Input;
using System.Windows.Media;

namespace InkCanvasNext.Tests;

/// <summary>面积擦橡皮圆分组：圆距离加入、重叠并入、移动连续性与已有橡皮下的新掌擦组</summary>
public class EraserGroupingTests
{
    private static readonly Point P1 = new(200, 300);
    private static readonly Size Palm = new(320, 240);

    [Fact]
    public void EraserCircle_BoundaryJoinsOrStartsNew( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost(options: new( ) { ViewTransformEnabled = false });
            host.Mode = InkCanvasNextMode.EraseArea;
            var radius = host.Canvas.EraserDiameter / 2;
            var threshold = host.Canvas.options.EraserJoinDistance;
            var first = host.Device( );
            var near = host.Device( );
            first.Down(host.Target, P1);
            near.Down(host.Target, new Point(P1.X + radius + threshold - 0.5, P1.Y));

            var joined = Assert.Single(host.Canvas.CaptureDebugSnapshot( ).Sessions);
            Assert.Equal(2, joined.Fingers);
            Assert.True(joined.Eraser is { Active: true });
            first.Up(host.Target, P1);
            near.Up(host.Target, new Point(P1.X + radius + threshold - 0.5, P1.Y));
        });

        StaTest.Run(( ) =>
        {
            using var host = new TouchHost(options: new( ) { ViewTransformEnabled = false });
            host.Mode = InkCanvasNextMode.EraseArea;
            var radius = host.Canvas.EraserDiameter / 2;
            var threshold = host.Canvas.options.EraserJoinDistance;
            var first = host.Device( );
            var far = host.Device( );
            first.Down(host.Target, P1);
            var point = new Point(P1.X + radius + threshold + 0.5, P1.Y);
            far.Down(host.Target, point);

            var sessions = host.Canvas.CaptureDebugSnapshot( ).Sessions;
            Assert.Equal(2, sessions.Length);
            Assert.All(sessions, session => Assert.Equal(1, session.Fingers));
            first.Up(host.Target, P1);
            far.Up(host.Target, point);
        });
    }

    [Fact]
    public void EraserCircle_MultiFinger_UsesCircleInsteadOfNearestContact( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost(options: new( ) { ViewTransformEnabled = false });
            host.Mode = InkCanvasNextMode.EraseArea;
            var first = host.Device( );
            var second = host.Device( );
            var third = host.Device( );
            first.Down(host.Target, P1);

            var secondPoint = new Point(P1.X + 100, P1.Y);
            second.Down(host.Target, secondPoint);
            var thirdPoint = new Point(P1.X + 50, P1.Y + 170);
            third.Down(host.Target, thirdPoint);

            var session = Assert.Single(host.Canvas.CaptureDebugSnapshot( ).Sessions);
            Assert.Equal(3, session.Fingers);
            first.Up(host.Target, P1);
            second.Up(host.Target, secondPoint);
            third.Up(host.Target, thirdPoint);
        });
    }

    [Fact]
    public void EraserCircle_LargeDiameterCandidate_JoinsInsteadOfOverlapping( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost(options: new( )
            {
                ViewTransformEnabled = false,
                Eraser = new( ) { Diameter = 400 }
            });
            host.Mode = InkCanvasNextMode.EraseArea;
            var first = host.Device( );
            var second = host.Device( );
            first.Down(host.Target, P1);
            var secondPoint = new Point(P1.X + 350, P1.Y);
            second.Down(host.Target, secondPoint);

            var session = Assert.Single(host.Canvas.CaptureDebugSnapshot( ).Sessions);
            Assert.Equal(2, session.Fingers);
            Assert.True(session.Eraser is { Active: true });
            first.Up(host.Target, P1);
            second.Up(host.Target, secondPoint);
        });

        StaTest.Run(( ) =>
        {
            using var host = new TouchHost(options: new( )
            {
                ViewTransformEnabled = false,
                Eraser = new( ) { Diameter = 400 }
            });
            host.Mode = InkCanvasNextMode.EraseArea;
            var first = host.Device( );
            var second = host.Device( );
            first.Down(host.Target, P1);
            var secondPoint = new Point(P1.X + 401, P1.Y);
            second.Down(host.Target, secondPoint);

            var sessions = host.Canvas.CaptureDebugSnapshot( ).Sessions;
            Assert.Equal(2, sessions.Length);
            var left = sessions[0].Eraser!.Value;
            var right = sessions[1].Eraser!.Value;
            Assert.True((left.Center - right.Center).Length >= left.Diameter / 2 + right.Diameter / 2);
            first.Up(host.Target, P1);
            second.Up(host.Target, secondPoint);
        });
    }

    [Fact]
    public void Eraser_MoveTogetherOrApart_DoesNotMergeOrSplit( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost(options: new( ) { ViewTransformEnabled = false });
            host.Mode = InkCanvasNextMode.EraseArea;
            var step = host.Canvas.EraserDiameter / 2 + host.Canvas.options.EraserJoinDistance + 40;
            var first = host.Device( );
            var second = host.Device( );
            var farPoint = new Point(P1.X + step, P1.Y);
            var together = new Point(P1.X + step, P1.Y);
            first.Down(host.Target, P1);
            second.Down(host.Target, farPoint);

            first.Move(host.Target, together);
            var overlapping = host.Canvas.CaptureDebugSnapshot( ).Sessions;
            Assert.Equal(2, overlapping.Length);
            Assert.All(overlapping, session => Assert.Equal(1, session.Fingers));

            first.Move(host.Target, new Point(P1.X - step, P1.Y));
            var separated = host.Canvas.CaptureDebugSnapshot( ).Sessions;
            Assert.Equal(2, separated.Length);
            Assert.All(separated, session => Assert.Equal(1, session.Fingers));

            first.Up(host.Target, new Point(P1.X - step, P1.Y));
            var remaining = Assert.Single(host.Canvas.CaptureDebugSnapshot( ).Sessions);
            Assert.Equal(1, remaining.Fingers);
            second.Up(host.Target, farPoint);
        });

        StaTest.Run(( ) =>
        {
            using var host = new TouchHost(options: new( ) { ViewTransformEnabled = false });
            host.Mode = InkCanvasNextMode.EraseArea;
            var first = host.Device( );
            var second = host.Device( );
            var close = new Point(P1.X + 10, P1.Y);
            var apart = new Point(P1.X + 600, P1.Y);
            first.Down(host.Target, P1);
            second.Down(host.Target, close);
            Assert.Equal(2, Assert.Single(host.Canvas.CaptureDebugSnapshot( ).Sessions).Fingers);

            second.Move(host.Target, apart);
            var moved = Assert.Single(host.Canvas.CaptureDebugSnapshot( ).Sessions);
            Assert.Equal(2, moved.Fingers);
            Assert.True(moved.Eraser is { Active: true });

            second.Up(host.Target, apart);
            var remaining = Assert.Single(host.Canvas.CaptureDebugSnapshot( ).Sessions);
            Assert.Equal(1, remaining.Fingers);
            first.Up(host.Target, P1);
        });
    }

    [Theory]
    [InlineData(false, 4)]
    [InlineData(false, 5)]
    [InlineData(true, 4)]
    [InlineData(true, 5)]
    public void ExistingPalmEraser_FarSimultaneousFingers_ActivateNewEraser(bool viewTransform, int fingers)
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost(options: new( )
            {
                ViewTransformEnabled = viewTransform,
                PalmEraseFingers = fingers
            });
            var palm = host.Device( );
            palm.Down(host.Target, P1, Palm);
            var far = TestPoints.FarFrom(host, P1);
            var devices = Enumerable.Range(0, fingers).Select(_ => host.Device( )).ToArray( );
            for (var i = 0; i < fingers; i++)
            {
                devices[i].Down(host.Target, new Point(far.X + i * 10, far.Y));
            }

            var sessions = host.Canvas.CaptureDebugSnapshot( ).Sessions;
            Assert.Equal(2, sessions.Length);
            var old = Assert.Single(sessions, session => session.Palms == 1);
            Assert.True(old.Position.IsPalmErase);
            Assert.True(old.Eraser is { Active: true });
            var created = Assert.Single(sessions, session => session.Palms == 0);
            Assert.True(created.Position.IsPalmErase);
            Assert.Equal(fingers, created.Fingers);
            Assert.True(created.Eraser is { Active: true });
            var left = old.Eraser!.Value;
            var right = created.Eraser!.Value;
            Assert.True((left.Center - right.Center).Length >= left.Diameter / 2 + right.Diameter / 2);
        });
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ExistingAreaEraser_FarSimultaneousFingers_ActivateNewEraser(bool viewTransform)
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost(options: new( ) { ViewTransformEnabled = viewTransform });
            host.Mode = InkCanvasNextMode.EraseArea;
            var existing = host.Device( );
            existing.Down(host.Target, P1);
            existing.Move(host.Target, TestPoints.BeyondDisplacement(host, P1));
            var far = TestPoints.FarFrom(host, P1);
            for (var i = 0; i < 5; i++)
            {
                host.Device( ).Down(host.Target, new Point(far.X + i * 10, far.Y));
            }

            var sessions = host.Canvas.CaptureDebugSnapshot( ).Sessions;
            Assert.Equal(2, sessions.Length);
            Assert.Contains(sessions, session => session.Fingers == 1 && session.Position.IsToolErase);
            var created = Assert.Single(sessions, session => session.Palms == 0 && session.Fingers == 5);
            Assert.True(created.Position.IsPalmErase);
            Assert.True(created.Eraser is { Active: true });
        });
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ExistingLineEraser_FarSimultaneousFingers_ActivateNewEraser(bool viewTransform)
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost(options: new( ) { ViewTransformEnabled = viewTransform });
            host.Mode = InkCanvasNextMode.EraseStroke;
            var existing = host.Device( );
            existing.Down(host.Target, P1);
            Assert.Single(host.Canvas.CaptureDebugSnapshot( ).LineEraserCursors);
            var far = TestPoints.FarFrom(host, P1);
            var step = host.Canvas.options.EraserJoinDistance + 10;
            for (var i = 0; i < 5; i++)
            {
                host.Device( ).Down(host.Target, new Point(far.X + i * step, far.Y));
            }

            var sessions = host.Canvas.CaptureDebugSnapshot( ).Sessions;
            Assert.Equal(2, sessions.Length);
            Assert.Contains(sessions, session => session.Fingers == 1 && session.Position.IsToolErase);
            var created = Assert.Single(sessions, session => session.Fingers == 5);
            Assert.True(created.Position.IsPalmErase);
            Assert.True(created.Eraser is { Active: true });
        });
    }

    [Fact]
    public void Eraser_MergedSession_KeepsEraseHistory( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost(options: new( )
            {
                ViewTransformEnabled = false,
                Eraser = new( ) { Diameter = 400 }
            });
            host.Mode = InkCanvasNextMode.EraseArea;
            var firstStroke = AddShortStroke(host, P1);
            var secondPoint = new Point(P1.X + 350, P1.Y);
            var secondStroke = AddShortStroke(host, secondPoint);
            var first = host.Device( );
            var second = host.Device( );
            first.Down(host.Target, P1);
            second.Down(host.Target, secondPoint);

            Assert.Empty(host.Canvas.Strokes);
            first.Up(host.Target, P1);
            second.Up(host.Target, secondPoint);
            host.Canvas.Undo( );
            Assert.Equal(2, host.Canvas.Strokes.Count);
            Assert.Contains(firstStroke, host.Canvas.Strokes);
            Assert.Contains(secondStroke, host.Canvas.Strokes);
        });
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ExistingAreaEraser_NearSimultaneousFingers_CreateNewOverlappingEraser(bool viewTransform)
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost(options: new( ) { ViewTransformEnabled = viewTransform });
            host.Mode = InkCanvasNextMode.EraseArea;
            var existing = host.Device( );
            existing.Down(host.Target, P1);
            var moved = TestPoints.BeyondDisplacement(host, P1);
            existing.Move(host.Target, moved);
            var start = new Point(moved.X + 20, moved.Y);
            for (var i = 0; i < 3; i++)
            {
                host.Device( ).Down(host.Target, new Point(start.X + i * 5, start.Y));
            }

            var sessions = host.Canvas.CaptureDebugSnapshot( ).Sessions;
            Assert.Equal(2, sessions.Length);
            var old = Assert.Single(sessions, session => session.Fingers == 1);
            var created = Assert.Single(sessions, session => session.Fingers == 3);
            Assert.True(old.Position.IsToolErase);
            Assert.True(created.Position.IsToolErase);
            Assert.True(old.Eraser is { Active: true });
            Assert.True(created.Eraser is { Active: true });
            var left = old.Eraser!.Value;
            var right = created.Eraser!.Value;
            Assert.True((left.Center - right.Center).Length < left.Diameter / 2 + right.Diameter / 2);
        });
    }

    [Fact]
    public void ExistingPalmEraser_NearSingleFinger_JoinsExisting( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            host.Device( ).Down(host.Target, P1, Palm);
            host.Device( ).Down(host.Target, new Point(P1.X + 50, P1.Y));

            var session = Assert.Single(host.Canvas.CaptureDebugSnapshot( ).Sessions);
            Assert.True(session.Position.IsPalmErase);
            Assert.Equal(1, session.Palms);
            Assert.Equal(1, session.Fingers);
            Assert.True(session.Eraser is { Active: true });
        });
    }

    [Fact]
    public void ExistingPalmEraser_NearSimultaneousInkFingers_CreateNewPalmEraser( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            host.Device( ).Down(host.Target, P1, Palm);
            var start = new Point(P1.X + 40, P1.Y);
            for (var i = 0; i < 5; i++)
            {
                host.Device( ).Down(host.Target, new Point(start.X + i * 5, start.Y));
            }

            var sessions = host.Canvas.CaptureDebugSnapshot( ).Sessions;
            Assert.Equal(2, sessions.Length);
            var old = Assert.Single(sessions, session => session.Palms == 1);
            var created = Assert.Single(sessions, session => session.Palms == 0);
            Assert.True(old.Position.IsPalmErase);
            Assert.True(created.Position.IsPalmErase);
            Assert.Equal(5, created.Fingers);
            var left = old.Eraser!.Value;
            var right = created.Eraser!.Value;
            Assert.True((left.Center - right.Center).Length < left.Diameter / 2 + right.Diameter / 2);
        });
    }

    [Fact]
    public void ExistingPalmEraser_NearSimultaneousFingers_CreateNewToolEraser( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            host.Mode = InkCanvasNextMode.EraseArea;
            host.Device( ).Down(host.Target, P1, Palm);
            var start = new Point(P1.X + 40, P1.Y);
            for (var i = 0; i < 2; i++)
            {
                host.Device( ).Down(host.Target, new Point(start.X + i * 5, start.Y));
            }

            var sessions = host.Canvas.CaptureDebugSnapshot( ).Sessions;
            Assert.Equal(2, sessions.Length);
            var old = Assert.Single(sessions, session => session.Palms == 1);
            var created = Assert.Single(sessions, session => session.Fingers == 2);
            Assert.True(old.Position.IsPalmErase);
            Assert.True(created.Position.IsToolErase);
            Assert.True(created.Eraser is { Active: true });
        });
    }

    /// <summary>五指张开近乎同时落下：整批并入一个视口平移会话，不留点状笔画</summary>
    [Fact]
    public void SimultaneousBatch_SpreadFingers_FormSingleViewSession( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            var step = TestPoints.Spacing(host) + 1;
            var devices = new MockTouchDevice[5];
            for (var i = 0; i < 5; i++)
            {
                devices[i] = host.Device( );
                devices[i].Down(host.Target, new Point(P1.X + i * step, P1.Y));
            }

            var sessions = host.Canvas.CaptureDebugSnapshot( ).Sessions;
            var view = Assert.Single(sessions);
            Assert.Equal(BehaviorKind.ViewTransform, view.Position.Kind);
            Assert.Equal(5, view.Fingers);
            Assert.Empty(host.Canvas.Strokes);

            for (var i = 0; i < 5; i++)
            {
                devices[i].Up(host.Target, new Point(P1.X + i * step, P1.Y));
            }

            Assert.True(SessionAssert.Idle(host.Canvas));
        });
    }

    /// <summary>两簇手指（3 + 2）近乎同时落下：按橡皮圆分成两个掌擦会话</summary>
    [Fact]
    public void SimultaneousBatch_TwoFingerClusters_FormTwoPalmErasers( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            var merge = host.Canvas.options.EraserJoinDistance;
            var far = TestPoints.FarFrom(host, P1);
            var devices = new MockTouchDevice[5];
            for (var i = 0; i < 3; i++)
            {
                devices[i] = host.Device( );
                devices[i].Down(host.Target, new Point(P1.X + i * merge * 0.5, P1.Y));
            }

            for (var i = 0; i < 2; i++)
            {
                devices[3 + i] = host.Device( );
                devices[3 + i].Down(host.Target, new Point(far.X + i * merge * 0.5, far.Y));
            }

            var sessions = host.Canvas.CaptureDebugSnapshot( ).Sessions;
            Assert.Equal(2, sessions.Length);
            Assert.All(sessions, session => Assert.True(session.Position.IsPalmErase));
            Assert.Contains(sessions, session => session.Fingers == 3);
            Assert.Contains(sessions, session => session.Fingers == 2);

            for (var i = 0; i < 3; i++)
            {
                devices[i].Up(host.Target, new Point(P1.X + i * merge * 0.5, P1.Y));
            }

            for (var i = 0; i < 2; i++)
            {
                devices[3 + i].Up(host.Target, new Point(far.X + i * merge * 0.5, far.Y));
            }
        });
    }

    /// <summary>并拢四指与落单手指同时落下：成组转掌擦，落单手指保持无会话</summary>
    [Fact]
    public void SimultaneousBatch_ClusterWithStrayFinger_StrayKeepsOwnTask( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            var merge = host.Canvas.options.EraserJoinDistance;
            var far = TestPoints.FarFrom(host, P1);
            var devices = new MockTouchDevice[5];
            for (var i = 0; i < 4; i++)
            {
                devices[i] = host.Device( );
                devices[i].Down(host.Target, new Point(P1.X + i * merge * 0.5, P1.Y));
            }

            devices[4] = host.Device( );
            devices[4].Down(host.Target, far);

            var snapshot = host.Canvas.CaptureDebugSnapshot( );
            var palm = Assert.Single(snapshot.Sessions, session => session.Position.IsPalmErase);
            Assert.Equal(4, palm.Fingers);
            var stray = Assert.Single(snapshot.Touches, touch => touch.Position == far);
            Assert.Equal(-1, stray.Owner);

            for (var i = 0; i < 4; i++)
            {
                devices[i].Up(host.Target, new Point(P1.X + i * merge * 0.5, P1.Y));
            }

            devices[4].Up(host.Target, far);
        });
    }

    private static Stroke AddShortStroke(TouchHost host, Point point)
    {
        var stroke = new Stroke(
            [new StylusPoint(point.X - 3, point.Y), new StylusPoint(point.X + 3, point.Y)],
            new DrawingAttributes { Color = Colors.Black, Width = 3, Height = 3 });
        host.Canvas.Strokes.Add(stroke);
        return stroke;
    }
}
