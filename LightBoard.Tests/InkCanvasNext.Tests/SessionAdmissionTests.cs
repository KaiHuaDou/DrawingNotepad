using System.Linq;
using System.Windows;

namespace InkCanvasNext.Tests;

/// <summary>落指准入：接受表、新建边与显式丢弃</summary>
public class SessionAdmissionTests
{
    private static readonly Point P1 = new(220, 320);

    [Fact]
    public void LineErase_TwoFingers_CreatesTwoLineSessions( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            host.Mode = InkCanvasNextMode.EraseStroke;
            var first = host.Device( );
            var second = host.Device( );
            first.Down(host.Target, P1);
            second.Down(host.Target, TestPoints.CloseTo(host, P1));

            var sessions = host.Canvas.CaptureDebugSnapshot( ).Sessions;
            Assert.Equal(2, sessions.Length);
            Assert.All(sessions, session =>
            {
                Assert.Equal(SessionState.LineErasePending, session.Position.State);
                Assert.Equal(1, session.Fingers);
            });
            first.Up(host.Target, P1);
            second.Up(host.Target, TestPoints.CloseTo(host, P1));
        });
    }

    [Fact]
    public void AreaErase_FingerWhileSessionExists_CreatesActiveSession( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost(options: new( ) { SimultaneousTouchWindow = 0 });
            host.Mode = InkCanvasNextMode.EraseArea;
            var first = host.Device( );
            var second = host.Device( );
            first.Down(host.Target, P1);
            second.Down(host.Target, TestPoints.FarFrom(host, P1));

            var sessions = host.Canvas.CaptureDebugSnapshot( ).Sessions;
            Assert.Equal(2, sessions.Length);
            Assert.Single(sessions, session => session.Position.State == SessionState.AreaErasePending);
            Assert.Single(sessions, session => session.Position.State == SessionState.AreaEraseActive);
            first.Up(host.Target, P1);
            second.Up(host.Target, TestPoints.FarFrom(host, TestPoints.FarFrom(host, P1)));
        });
    }

    [Fact]
    public void ShapeActive_NextFinger_CreatesAnotherShapeSession( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost(options: new( ) { SimultaneousTouchWindow = 0 });
            var older = host.Device( );
            older.Down(host.Target, P1);

            host.Shape = ShapeKind.Line;
            var start = new Point(P1.X + 300, P1.Y);
            var shape = host.Device( );
            shape.Down(host.Target, start);
            var moved = TestPoints.BeyondDisplacement(host, start);
            shape.Move(host.Target, moved);

            var snapshot = host.Canvas.CaptureDebugSnapshot( );
            Assert.Equal(2, snapshot.Sessions.Length);
            Assert.Contains(snapshot.Sessions, session => session.Position.State == SessionState.PrimaryActive);

            var extra = host.Device( );
            var extraPoint = new Point(start.X + 600, start.Y);
            extra.Down(host.Target, extraPoint);

            var after = host.Canvas.CaptureDebugSnapshot( );
            Assert.Equal(3, after.Sessions.Length);
            Assert.Contains(after.Touches, touch => touch.Owner == 2);
            extra.Up(host.Target, extraPoint);
            shape.Up(host.Target, moved);
            older.Up(host.Target, P1);
        });
    }

    [Fact]
    public void LandingGroup_IgnoreMaxFingersOne_TwoFarFingers_CreateTwoSessions( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost(options: new( ) { SimultaneousTouchGroupIgnorePositionMaxFingers = 1 });
            var first = host.Device( );
            var second = host.Device( );
            var far = TestPoints.FarFrom(host, P1);
            first.Down(host.Target, P1);
            second.Down(host.Target, far);

            var sessions = host.Canvas.CaptureDebugSnapshot( ).Sessions;
            Assert.Equal(2, sessions.Length);
            Assert.All(sessions, session =>
            {
                Assert.Equal(SessionState.PrimaryPending, session.Position.State);
                Assert.Equal(1, session.Fingers);
            });
            first.Up(host.Target, P1);
            second.Up(host.Target, far);
        });
    }

    [Fact]
    public void LandingGroup_IgnoreMaxFingersOne_TwoCloseFingers_ShareSession( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost(options: new( ) { SimultaneousTouchGroupIgnorePositionMaxFingers = 1 });
            var first = host.Device( );
            var second = host.Device( );
            var close = TestPoints.CloseTo(host, P1);
            first.Down(host.Target, P1);
            second.Down(host.Target, close);

            var session = Assert.Single(host.Canvas.CaptureDebugSnapshot( ).Sessions);
            Assert.Equal(SessionState.View, session.Position.State);
            Assert.Equal(2, session.Fingers);
            first.Up(host.Target, P1);
            second.Up(host.Target, close);
        });
    }

    [Fact]
    public void LandingGroup_IgnoreMaxFingersThree_TwoFarFingers_ShareSession( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            var first = host.Device( );
            var second = host.Device( );
            var far = TestPoints.FarFrom(host, P1);
            first.Down(host.Target, P1);
            second.Down(host.Target, far);

            var session = Assert.Single(host.Canvas.CaptureDebugSnapshot( ).Sessions);
            Assert.Equal(SessionState.View, session.Position.State);
            Assert.Equal(2, session.Fingers);
            first.Up(host.Target, P1);
            second.Up(host.Target, far);
        });
    }
}
