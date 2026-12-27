using System.Linq;
using System.Windows;
using System.Windows.Ink;
using System.Windows.Input;
using System.Windows.Media;

namespace InkCanvasNext.Tests;

/// <summary>
/// 多指橡皮：分组、锁存、拆分、几何与按会话撤销
/// </summary>
public class MultiEraserTests
{
    private static readonly Point P1 = new(260, 300);
    private static readonly int[] expected = [2, 3];
    private static readonly int[] expectedArray = [2, 3];

    [Fact]
    public void EraseArea_TwoCloseFingers_PansWithoutEraser( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            host.Mode = InkCanvasNextMode.EraseArea;
            var first = host.Device( );
            var second = host.Device( );
            var close = TestPoints.CloseTo(host, P1);

            first.Down(host.Target, P1);
            second.Down(host.Target, close);

            Assert.True(SessionAssert.ViewTransform(host.Canvas));
            Assert.Empty(EraseSessions(host.Canvas));
            Assert.False(host.Canvas.EraserActive);

            var before = host.Canvas.OffsetX;
            first.Move(host.Target, new Point(P1.X + 50, P1.Y));
            second.Move(host.Target, new Point(close.X + 50, close.Y));

            Assert.NotEqual(before, host.Canvas.OffsetX);
        });
    }

    [Fact]
    public void EraseArea_TwoFarFingers_ActivatesTwoErasers_AndErasesBoth( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            host.Mode = InkCanvasNextMode.EraseArea;
            var far = TestPoints.FarFrom(host, P1);
            var leftStroke = AddShortStroke(host, P1);
            var rightStroke = AddShortStroke(host, far);
            var first = host.Device( );
            var second = host.Device( );

            first.Down(host.Target, P1);
            second.Down(host.Target, far);

            var sessions = EraseSessions(host.Canvas);
            Assert.Equal(2, sessions.Length);
            Assert.All(sessions, session => Assert.True(session.Eraser is { Active: true }));
            Assert.True(host.Canvas.EraserCommitted);
            Assert.DoesNotContain(leftStroke, host.Canvas.Strokes);
            Assert.DoesNotContain(rightStroke, host.Canvas.Strokes);
        });
    }

    [Fact]
    public void EraseArea_SingleActive_NearJoins_AndFarCreatesSecond( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            host.Mode = InkCanvasNextMode.EraseArea;
            var merge = host.Canvas.options.PalmMergeDistance;
            var first = host.Device( );
            first.Down(host.Target, P1);
            var moved = TestPoints.BeyondDisplacement(host, P1);
            first.Move(host.Target, moved);

            var active = Assert.Single(EraseSessions(host.Canvas));
            Assert.Equal(SessionPhase.Active, active.Position.Phase);
            Assert.True(active.Eraser is { Active: true });

            var near = new Point(moved.X + merge * 0.5, moved.Y);
            var second = host.Device( );
            second.Down(host.Target, near);

            var joined = Assert.Single(EraseSessions(host.Canvas));
            Assert.Equal(2, joined.Fingers);
            Assert.True(joined.Eraser is { Active: true });

            var far = TestPoints.FarFrom(host, moved);
            var third = host.Device( );
            third.Down(host.Target, far);

            var split = EraseSessions(host.Canvas);
            Assert.Equal(2, split.Length);
            Assert.Contains(split, session => session.Fingers == 2);
            Assert.Contains(split, session => session.Fingers == 1);
            Assert.All(split, session => Assert.True(session.Eraser is { Active: true }));
        });
    }

    [Fact]
    public void EraseArea_AfterMultiEraser_LiftingToOneKeepsEraser_AndGroupsNewContacts( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            host.Mode = InkCanvasNextMode.EraseArea;
            var merge = host.Canvas.options.PalmMergeDistance;
            var far = TestPoints.FarFrom(host, P1);
            var first = host.Device( );
            var second = host.Device( );
            first.Down(host.Target, P1);
            second.Down(host.Target, far);
            Assert.Equal(2, EraseSessions(host.Canvas).Length);

            first.Up(host.Target, P1);

            var remaining = Assert.Single(EraseSessions(host.Canvas));
            Assert.Equal(SessionPhase.Active, remaining.Position.Phase);
            Assert.True(remaining.Eraser is { Active: true });

            var near = new Point(far.X + merge * 0.5, far.Y);
            var third = host.Device( );
            third.Down(host.Target, near);

            var joined = Assert.Single(EraseSessions(host.Canvas));
            Assert.Equal(2, joined.Fingers);

            var fourth = host.Device( );
            fourth.Down(host.Target, TestPoints.FarFrom(host, far));

            var split = EraseSessions(host.Canvas);
            Assert.Equal(2, split.Length);
            Assert.All(split, session => Assert.True(session.Eraser is { Active: true }));
        });
    }

    [Fact]
    public void EraseArea_FiveFingersInTwoClusters_SplitsIntoTwoActiveErasers( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            host.Mode = InkCanvasNextMode.EraseArea;
            var merge = host.Canvas.options.PalmMergeDistance;
            var spacing = TestPoints.Spacing(host);
            var gap = Math.Min(spacing * 0.75, merge * 2);
            Assert.True(gap > merge);

            var a0 = P1;
            var a1 = new Point(P1.X + merge * 0.5, P1.Y);
            var b0 = new Point(P1.X + gap, P1.Y);
            var b1 = new Point(b0.X, b0.Y + merge * 0.5);
            var b2 = new Point(b0.X + merge * 0.5, b0.Y);
            var strokeA = AddShortStroke(host, a1);
            var strokeB = AddShortStroke(host, b1);

            foreach (var point in new[] { a0, a1, b0, b1, b2 })
            {
                host.Device( ).Down(host.Target, point);
            }

            var sessions = EraseSessions(host.Canvas);
            Assert.Equal(2, sessions.Length);
            Assert.True(host.Canvas.EraserCommitted);
            Assert.All(sessions, session => Assert.True(session.Eraser is { Active: true }));
            Assert.Equal(expected, sessions.Select(session => session.Fingers).Order( ).ToArray( ));
            Assert.DoesNotContain(strokeA, host.Canvas.Strokes);
            Assert.DoesNotContain(strokeB, host.Canvas.Strokes);
        });
    }

    [Fact]
    public void EraseArea_SingleFinger_MultiTouchJoinsEnvelopeDiameter( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            host.Mode = InkCanvasNextMode.EraseArea;
            var merge = host.Canvas.options.PalmMergeDistance;
            var separation = merge * 0.75;
            var first = host.Device( );
            first.Down(host.Target, P1);
            var moved = TestPoints.BeyondDisplacement(host, P1);
            first.Move(host.Target, moved);

            var second = host.Device( );
            second.Down(host.Target, new Point(moved.X + separation, moved.Y));

            var session = Assert.Single(EraseSessions(host.Canvas));
            Assert.Equal(2, session.Fingers);
            var expected = Math.Clamp(
                Math.Max(host.Canvas.EraserDiameter, separation + host.Canvas.options.Eraser.PalmExtra),
                EraserParameters.DiameterMin,
                EraserParameters.DiameterMax);
            Assert.True(session.Eraser is { Active: true });
            Assert.Equal(expected, session.Eraser!.Value.Diameter, 3);
        });
    }

    [Fact]
    public void EraseArea_TwoErasers_HaveIndependentUndoBatches( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            host.Mode = InkCanvasNextMode.EraseArea;
            var far = TestPoints.FarFrom(host, P1);
            var leftStroke = AddShortStroke(host, P1);
            var rightStroke = AddShortStroke(host, far);
            var erases = 0;
            host.Canvas.OperationCompleted += (_, e) =>
            {
                if (e.Operation == InkCanvasOperation.Erase)
                {
                    erases++;
                }
            };
            var first = host.Device( );
            var second = host.Device( );
            first.Down(host.Target, P1);
            second.Down(host.Target, far);
            Assert.Empty(host.Canvas.Strokes);

            first.Up(host.Target, P1);
            second.Up(host.Target, far);

            Assert.Equal(2, erases);
            Assert.True(SessionAssert.Idle(host.Canvas));

            host.Canvas.Undo( );
            Assert.Contains(rightStroke, host.Canvas.Strokes);
            Assert.DoesNotContain(leftStroke, host.Canvas.Strokes);

            host.Canvas.Undo( );
            Assert.Contains(leftStroke, host.Canvas.Strokes);
        });
    }

    [Fact]
    public void EraseArea_PalmStartsEraser_FarFingerCreatesSecondEraser( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            host.Mode = InkCanvasNextMode.EraseArea;
            var palm = host.Device( );
            palm.Down(host.Target, P1, new Size(320, 240));

            var single = Assert.Single(EraseSessions(host.Canvas));
            Assert.True(single.Position.IsPalmErase);
            Assert.True(single.Eraser is { Active: true });
            Assert.True(host.Canvas.EraserCommitted);

            var finger = host.Device( );
            finger.Down(host.Target, TestPoints.FarFrom(host, P1));

            var sessions = EraseSessions(host.Canvas);
            Assert.Equal(2, sessions.Length);
            Assert.All(sessions, session => Assert.True(session.Eraser is { Active: true }));
        });
    }

    [Fact]
    public void EraseArea_FiveConnectedFingers_OneEraser_AndLiftToOneKeepsEraser( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            host.Mode = InkCanvasNextMode.EraseArea;
            var merge = host.Canvas.options.PalmMergeDistance;
            var points = Enumerable.Range(0, 5)
                .Select(index => new Point(P1.X + index * merge * 0.4, P1.Y))
                .ToArray( );
            var devices = points.Select(_ => host.Device( )).ToArray( );

            for (var i = 0; i < points.Length; i++)
            {
                devices[i].Down(host.Target, points[i]);
            }

            var group = Assert.Single(EraseSessions(host.Canvas));
            Assert.Equal(5, group.Fingers);
            Assert.True(group.Eraser is { Active: true });

            for (var i = 1; i < devices.Length; i++)
            {
                devices[i].Up(host.Target, points[i]);
            }

            var single = Assert.Single(EraseSessions(host.Canvas));
            Assert.Equal(SessionPhase.Active, single.Position.Phase);
            Assert.Equal(1, single.Fingers);
            Assert.True(single.Eraser is { Active: true });
            Assert.Equal(host.Canvas.EraserDiameter, single.Eraser!.Value.Diameter, 3);
        });
    }

    [Fact]
    public void EraseArea_NewFinger_JoinsNearestGroup( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            host.Mode = InkCanvasNextMode.EraseArea;
            var merge = host.Canvas.options.PalmMergeDistance;
            var far = TestPoints.FarFrom(host, P1);
            var first = host.Device( );
            var second = host.Device( );
            first.Down(host.Target, P1);
            second.Down(host.Target, far);
            Assert.Equal(2, EraseSessions(host.Canvas).Length);

            var third = host.Device( );
            var nearSecond = new Point(far.X + merge * 0.5, far.Y);
            third.Down(host.Target, nearSecond);

            var sessions = EraseSessions(host.Canvas);
            Assert.Equal(2, sessions.Length);
            Assert.Contains(sessions, session => session.Fingers == 2);
            var touches = host.Canvas.CaptureDebugSnapshot( ).Touches;
            var secondOwner = touches.Single(touch => touch.Id == second.Id).Owner;
            var thirdOwner = touches.Single(touch => touch.Id == third.Id).Owner;
            Assert.Equal(secondOwner, thirdOwner);
            Assert.NotEqual(touches.Single(touch => touch.Id == first.Id).Owner, thirdOwner);
        });
    }

    [Fact]
    public void EraseArea_MergeDistanceBoundary_AtThresholdJoinsSameGroup( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            host.Mode = InkCanvasNextMode.EraseArea;
            var merge = host.Canvas.options.PalmMergeDistance;
            var first = host.Device( );
            first.Down(host.Target, P1);
            var moved = TestPoints.BeyondDisplacement(host, P1);
            first.Move(host.Target, moved);

            var second = host.Device( );
            second.Down(host.Target, new Point(moved.X + merge, moved.Y));

            var group = Assert.Single(EraseSessions(host.Canvas));
            Assert.Equal(2, group.Fingers);
            Assert.True(group.Eraser is { Active: true });
        });
    }

    [Fact]
    public void EraseArea_AllContactsLift_CommitResets_AndClosePairPansAgain( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            host.Mode = InkCanvasNextMode.EraseArea;
            var first = host.Device( );
            var second = host.Device( );
            first.Down(host.Target, P1);
            second.Down(host.Target, TestPoints.FarFrom(host, P1));
            Assert.True(host.Canvas.EraserCommitted);

            first.Up(host.Target, P1);
            second.Up(host.Target, TestPoints.FarFrom(host, P1));

            Assert.True(SessionAssert.Idle(host.Canvas));
            Assert.False(host.Canvas.EraserCommitted);

            var a = host.Device( );
            var b = host.Device( );
            a.Down(host.Target, P1);
            b.Down(host.Target, TestPoints.CloseTo(host, P1));
            Assert.True(SessionAssert.ViewTransform(host.Canvas));
            Assert.Empty(EraseSessions(host.Canvas));
        });
    }

    [Theory]
    [InlineData("Select")]
    [InlineData("Ink")]
    [InlineData("Shape")]
    [InlineData("Stamp")]
    [InlineData("Highlighter")]
    [InlineData("Laser")]
    public void Mode_FiveFingerEraser_ActivatesAndSplitsGroups(string mode)
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            PrepareMode(host, mode);
            var merge = host.Canvas.options.PalmMergeDistance;
            var spacing = TestPoints.Spacing(host);
            var gap = Math.Min(spacing * 0.75, merge * 2);
            Assert.True(gap > merge);

            var a0 = P1;
            var a1 = new Point(P1.X + merge * 0.5, P1.Y);
            var b0 = new Point(P1.X + gap, P1.Y);
            var b1 = new Point(b0.X, b0.Y + merge * 0.5);
            var b2 = new Point(b0.X + merge * 0.5, b0.Y);
            foreach (var point in new[] { a0, a1, b0, b1, b2 })
            {
                host.Device( ).Down(host.Target, point);
            }

            var sessions = EraseSessions(host.Canvas);
            Assert.Equal(2, sessions.Length);
            Assert.True(host.Canvas.EraserCommitted);
            Assert.All(sessions, session => Assert.True(session.Eraser is { Active: true }));
            Assert.Equal(expectedArray, sessions.Select(session => session.Fingers).Order( ).ToArray( ));

            var extra = host.Device( );
            extra.Down(host.Target, new Point(b2.X + spacing * 2.5, b2.Y));
            var all = host.Canvas.CaptureDebugSnapshot( ).Sessions;
            var eraseSessions = all.Where(session => session.Position.Kind == BehaviorKind.Erase).ToArray( );
            Assert.Equal(2, eraseSessions.Length);
            Assert.All(eraseSessions, session => Assert.True(session.Eraser is { Active: true }));
            var extraSession = Assert.Single(all, session => session.Position.Kind != BehaviorKind.Erase);
            Assert.Equal(
                mode == "Select" ? BehaviorKind.SelectionTransform : BehaviorKind.Primary,
                extraSession.Position.Kind);
            if (extraSession.Position.Kind == BehaviorKind.Primary)
            {
                Assert.Equal(SessionPhase.Pending, extraSession.Position.Phase);
            }
        });
    }

    [Theory]
    [InlineData("Select")]
    [InlineData("Ink")]
    [InlineData("Shape")]
    [InlineData("Stamp")]
    [InlineData("Highlighter")]
    [InlineData("Laser")]
    public void Mode_TwoCloseFingers_PreservesPanZoom(string mode)
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            PrepareMode(host, mode);
            var first = host.Device( );
            var second = host.Device( );
            var close = TestPoints.CloseTo(host, P1);

            first.Down(host.Target, P1);
            second.Down(host.Target, close);

            Assert.True(SessionAssert.ViewTransform(host.Canvas));
            Assert.Empty(EraseSessions(host.Canvas));
            Assert.False(host.Canvas.EraserCommitted);

            var before = host.Canvas.OffsetX;
            first.Move(host.Target, new Point(P1.X + 50, P1.Y));
            second.Move(host.Target, new Point(close.X + 50, close.Y));
            Assert.NotEqual(before, host.Canvas.OffsetX);
        });
    }

    [Theory]
    [InlineData("Select")]
    [InlineData("Ink")]
    [InlineData("Shape")]
    [InlineData("Stamp")]
    [InlineData("Highlighter")]
    [InlineData("Laser")]
    public void Mode_PalmContact_ActivatesEraser_AndFarFingerFollowsTool(string mode)
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            PrepareMode(host, mode);
            var palm = host.Device( );
            palm.Down(host.Target, P1, new Size(320, 240));

            var single = Assert.Single(EraseSessions(host.Canvas));
            Assert.True(single.Position.IsPalmErase);
            Assert.True(single.Eraser is { Active: true });
            Assert.True(host.Canvas.EraserCommitted);

            var finger = host.Device( );
            finger.Down(host.Target, TestPoints.FarFrom(host, P1));

            var all = host.Canvas.CaptureDebugSnapshot( ).Sessions;
            var erase = Assert.Single(all, session => session.Position.Kind == BehaviorKind.Erase);
            Assert.True(erase.Position.IsPalmErase);
            Assert.True(erase.Eraser is { Active: true });
            var extra = Assert.Single(all, session => session.Position.Kind != BehaviorKind.Erase);
            Assert.Equal(
                mode == "Select" ? BehaviorKind.SelectionTransform : BehaviorKind.Primary,
                extra.Position.Kind);
            if (extra.Position.Kind == BehaviorKind.Primary)
            {
                Assert.Equal(SessionPhase.Pending, extra.Position.Phase);
            }
        });
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void PalmEraser_Active_FarFingerInk_WritesStroke(bool highlighter)
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            var attributes = host.Canvas.DrawingAttributes.DrawingAttributes;
            attributes.IsHighlighter = highlighter;
            host.Canvas.DrawingAttributes = host.Canvas.DrawingAttributes with { DrawingAttributes = attributes };
            host.Device( ).Down(host.Target, P1, new Size(320, 240));

            var far = new Point(P1.X + host.Canvas.options.PalmMergeDistance * 2, P1.Y);
            var finger = host.Device( );
            finger.Down(host.Target, far);
            var end = TestPoints.BeyondDisplacement(host, far);
            finger.Move(host.Target, end);
            finger.Up(host.Target, end);

            var stroke = Assert.Single(host.Canvas.Strokes);
            Assert.Equal(highlighter, stroke.DrawingAttributes.IsHighlighter);
            Assert.Single(EraseSessions(host.Canvas));
        });
    }

    [Fact]
    public void PalmEraser_Active_FarFingerShape_CommitsShape( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            host.Shape = ShapeKind.Line;
            host.Device( ).Down(host.Target, P1, new Size(320, 240));

            var far = new Point(P1.X + host.Canvas.options.PalmMergeDistance * 2, P1.Y);
            var end = TestPoints.BeyondDisplacement(host, far);
            var finger = host.Device( );
            finger.Down(host.Target, far);
            finger.Move(host.Target, end);
            finger.Up(host.Target, end);

            var stroke = Assert.Single(host.Canvas.Strokes);
            Assert.Equal(2, stroke.StylusPoints.Count);
            Assert.Single(EraseSessions(host.Canvas));
        });
    }

    [Fact]
    public void PalmEraser_Active_FarFingerLaser_StartsTrail( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            host.Mode = InkCanvasNextMode.Laser;
            host.Device( ).Down(host.Target, P1, new Size(320, 240));

            var far = new Point(P1.X + host.Canvas.options.PalmMergeDistance * 2, P1.Y);
            var end = TestPoints.BeyondDisplacement(host, far);
            var finger = host.Device( );
            finger.Down(host.Target, far);
            finger.Move(host.Target, end);
            finger.Up(host.Target, end);

            Assert.Empty(host.Canvas.Strokes);
            Assert.True(host.Canvas.Laser.VisualCount > 0);
            Assert.Single(EraseSessions(host.Canvas));
        });
    }

    [Fact]
    public void PalmEraser_NearFingerAndNearPalm_JoinSameSession( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            var merge = host.Canvas.options.PalmMergeDistance;
            host.Device( ).Down(host.Target, P1, new Size(320, 240));

            var secondPalm = host.Device( );
            secondPalm.Down(host.Target, new Point(P1.X + merge * 0.5, P1.Y), new Size(320, 240));

            var finger = host.Device( );
            finger.Down(host.Target, new Point(P1.X + merge * 0.25, P1.Y + merge * 0.25));

            var session = Assert.Single(EraseSessions(host.Canvas));
            Assert.True(session.Position.IsPalmErase);
            Assert.Equal(2, session.Palms);
            Assert.Equal(1, session.Fingers);
            Assert.True(session.Eraser is { Active: true });
            Assert.All(
                host.Canvas.CaptureDebugSnapshot( ).Touches,
                touch => Assert.Equal(0, touch.Owner));
        });
    }

    [Fact]
    public void MultiFingerEraser_NearFingerAndNearPalm_JoinSameSession( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost(options: new( ) { PalmEraseFingers = 4 });
            var merge = host.Canvas.options.PalmMergeDistance;
            var start = new Point(260, 300);

            for (var i = 0; i < 4; i++)
            {
                host.Device( ).Down(host.Target, new Point(start.X + i * 30, start.Y));
            }

            var finger = host.Device( );
            finger.Down(host.Target, new Point(start.X + 15, start.Y + 15));

            var palm = host.Device( );
            palm.Down(host.Target, new Point(start.X - 15, start.Y + 15), new Size(320, 240));

            var session = Assert.Single(EraseSessions(host.Canvas));
            Assert.True(session.Position.IsPalmErase);
            Assert.Equal(5, session.Fingers);
            Assert.Equal(1, session.Palms);
            Assert.True(session.Eraser is { Active: true });
            Assert.All(
                host.Canvas.CaptureDebugSnapshot( ).Touches,
                touch => Assert.Equal(0, touch.Owner));
            Assert.True(merge > 30);
        });
    }

    [Fact]
    public void PendingEraseSession_NearPalm_JoinsSameSession( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            host.Mode = InkCanvasNextMode.EraseStroke;
            var merge = host.Canvas.options.PalmMergeDistance;
            var first = host.Device( );
            first.Down(host.Target, P1);
            var second = host.Device( );
            second.Down(host.Target, TestPoints.FarFrom(host, P1));
            Assert.Equal(2, EraseSessions(host.Canvas).Length);

            var palm = host.Device( );
            palm.Down(host.Target, new Point(P1.X + merge * 0.5, P1.Y), new Size(320, 240));

            var snapshot = host.Canvas.CaptureDebugSnapshot( );
            Assert.Equal(2, snapshot.Sessions.Length);
            var joined = Assert.Single(snapshot.Sessions, session => session.Position.IsPalmErase);
            Assert.Equal(SessionPhase.Active, joined.Position.Phase);
            Assert.Equal(1, joined.Fingers);
            Assert.Equal(1, joined.Palms);
            var owner = Assert.Single(snapshot.Touches, touch => touch.Id == first.Id).Owner;
            Assert.Equal(owner, Assert.Single(snapshot.Touches, touch => touch.Id == palm.Id).Owner);
            Assert.NotEqual(owner, Assert.Single(snapshot.Touches, touch => touch.Id == second.Id).Owner);
        });
    }

    [Fact]
    public void PendingEraseSession_NearFinger_JoinsSameSessionThenViewTransform( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            host.Mode = InkCanvasNextMode.EraseStroke;
            var first = host.Device( );
            first.Down(host.Target, P1);
            var second = host.Device( );
            second.Down(host.Target, TestPoints.FarFrom(host, P1));
            Assert.Equal(2, EraseSessions(host.Canvas).Length);

            var third = host.Device( );
            third.Down(host.Target, new Point(P1.X + host.Canvas.options.PalmMergeDistance * 0.5, P1.Y));

            var snapshot = host.Canvas.CaptureDebugSnapshot( );
            var session = Assert.Single(snapshot.Sessions);
            Assert.True(SessionAssert.ViewTransform(host.Canvas));
            Assert.Equal(2, session.Fingers);
            var owner = session.Index;
            Assert.Equal(owner, Assert.Single(snapshot.Touches, touch => touch.Id == first.Id).Owner);
            Assert.Equal(owner, Assert.Single(snapshot.Touches, touch => touch.Id == third.Id).Owner);
            Assert.Equal(-1, Assert.Single(snapshot.Touches, touch => touch.Id == second.Id).Owner);
        });
    }

    [Fact]
    public void PalmThenNearNewContact_JoinsPalmEraserGroup( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            var merge = host.Canvas.options.PalmMergeDistance;
            host.Device( ).Down(host.Target, P1, new Size(320, 220));

            var finger = host.Device( );
            finger.Down(host.Target, new Point(P1.X + merge * 0.5, P1.Y));

            var session = Assert.Single(EraseSessions(host.Canvas));
            Assert.True(session.Position.IsPalmErase);
            Assert.Equal(1, session.Palms);
            Assert.Equal(1, session.Fingers);
            Assert.True(session.Eraser is { Active: true });
            var touches = host.Canvas.CaptureDebugSnapshot( ).Touches;
            Assert.All(touches, touch => Assert.Equal(0, touch.Owner));
        });
    }

    [Fact]
    public void EraseArea_PalmNearActiveMultiFingerEraser_JoinsAndUsesContactSizes( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            host.Mode = InkCanvasNextMode.EraseArea;
            var gap = host.Canvas.options.PalmMergeDistance * 0.5;
            var fingerSize = new Size(40, 40);
            var palmSize = new Size(160, 110);
            var first = host.Device( );
            first.Down(host.Target, P1, fingerSize);
            var moved = TestPoints.BeyondDisplacement(host, P1);
            first.Move(host.Target, moved);
            var secondPoint = new Point(moved.X + gap, moved.Y);
            host.Device( ).Down(host.Target, secondPoint, fingerSize);

            var palmPoint = new Point(moved.X, moved.Y + gap);
            host.Device( ).Down(host.Target, palmPoint, palmSize);

            var session = Assert.Single(EraseSessions(host.Canvas));
            Assert.Equal(2, session.Fingers);
            Assert.Equal(1, session.Palms);
            Assert.Equal(SessionPhase.Active, session.Position.Phase);
            Assert.True(session.Eraser is { Active: true });

            var center = new Point(
                (moved.X + secondPoint.X + palmPoint.X) / 3,
                (moved.Y + secondPoint.Y + palmPoint.Y) / 3);
            var radius = new[]
                {
                    (Position: moved, Size: fingerSize),
                    (Position: secondPoint, Size: fingerSize),
                    (Position: palmPoint, Size: palmSize)
                }
                .Max(contact => (contact.Position - center).Length + contact.Size.Width / 2);
            var expected = Math.Clamp(
                radius * 2 + host.Canvas.options.Eraser.PalmExtra,
                host.Canvas.options.Eraser.PalmMinDiameter,
                EraserParameters.DiameterMax);
            Assert.Equal(expected, session.Eraser!.Value.Diameter, 3);
        });
    }

    [Fact]
    public void EraseArea_PalmFarFromActiveEraser_StartsPalmSession( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            host.Mode = InkCanvasNextMode.EraseArea;
            var gap = host.Canvas.options.PalmMergeDistance * 0.5;
            var fingerSize = new Size(40, 40);
            var first = host.Device( );
            first.Down(host.Target, P1, fingerSize);
            var moved = TestPoints.BeyondDisplacement(host, P1);
            first.Move(host.Target, moved);
            host.Device( ).Down(host.Target, new Point(moved.X + gap, moved.Y), fingerSize);

            var far = new Point(moved.X, moved.Y + host.Canvas.options.PalmMergeDistance * 2);
            host.Device( ).Down(host.Target, far, new Size(160, 110));

            var sessions = EraseSessions(host.Canvas);
            Assert.Equal(2, sessions.Length);
            Assert.Contains(sessions, session => session.Fingers == 2);
            Assert.Contains(sessions, session => session.Palms == 1 && session.Fingers == 0);
        });
    }

    [Fact]
    public void EraseArea_MultiFingerEnvelope_IncludesContactSizes( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            host.Mode = InkCanvasNextMode.EraseArea;
            var gap = host.Canvas.options.PalmMergeDistance * 0.5;
            var contactSize = new Size(40, 180);
            var first = host.Device( );
            first.Down(host.Target, P1, contactSize);
            var moved = TestPoints.BeyondDisplacement(host, P1);
            first.Move(host.Target, moved);
            var secondPoint = new Point(moved.X + gap, moved.Y);
            host.Device( ).Down(host.Target, secondPoint, contactSize);

            var session = Assert.Single(EraseSessions(host.Canvas));
            Assert.Equal(2, session.Fingers);

            var center = new Point((moved.X + secondPoint.X) / 2, moved.Y);
            var radius = new[]
                {
                    (Position: moved, Size: contactSize),
                    (Position: secondPoint, Size: contactSize)
                }
                .Max(contact => (contact.Position - center).Length + contact.Size.Width / 2);
            var expected = Math.Clamp(
                Math.Max(
                    host.Canvas.EraserDiameter,
                    radius * 2 + host.Canvas.options.Eraser.PalmExtra),
                EraserParameters.DiameterMin,
                EraserParameters.DiameterMax);
            Assert.Equal(expected, session.Eraser!.Value.Diameter, 3);
        });
    }

    [Fact]
    public void EraseArea_SixFingers_EnvelopeCountsAllContacts( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            host.Mode = InkCanvasNextMode.EraseArea;
            var step = host.Canvas.options.PalmMergeDistance * 0.5;
            var first = host.Device( );
            first.Down(host.Target, P1);
            var moved = TestPoints.BeyondDisplacement(host, P1);
            first.Move(host.Target, moved);
            for (var i = 1; i < 6; i++)
            {
                host.Device( ).Down(host.Target, new Point(moved.X + i * step, moved.Y));
            }

            var session = Assert.Single(EraseSessions(host.Canvas));
            Assert.Equal(6, session.Fingers);
            var expected = Math.Clamp(
                Math.Max(host.Canvas.EraserDiameter, 5 * step + host.Canvas.options.Eraser.PalmExtra),
                EraserParameters.DiameterMin,
                EraserParameters.DiameterMax);
            Assert.Equal(expected, session.Eraser!.Value.Diameter, 3);
        });
    }

    private static void PrepareMode(TouchHost host, string mode)
    {
        switch (mode)
        {
            case "Select":
                host.Mode = InkCanvasNextMode.Select;
                break;
            case "Shape":
                host.Shape = ShapeKind.Line;
                break;
            case "Stamp":
                host.Canvas.DrawingAttributes = host.Canvas.DrawingAttributes with { Stamp = StampAction.Clone };
                break;
            case "Highlighter":
                var attributes = host.Canvas.DrawingAttributes.DrawingAttributes;
                attributes.IsHighlighter = true;
                host.Canvas.DrawingAttributes = host.Canvas.DrawingAttributes with { DrawingAttributes = attributes };
                break;
            case "Laser":
                host.Mode = InkCanvasNextMode.Laser;
                break;
        }
    }

    private static DebugSessionSnapshot[] EraseSessions(InkCanvasNext canvas)
    {
        return
        [
            .. canvas.CaptureDebugSnapshot( ).Sessions
                .Where(session => session.Position.Kind == BehaviorKind.Erase)
        ];
    }

    private static Stroke AddShortStroke(TouchHost host, Point point)
    {
        var stroke = new Stroke(
            [new StylusPoint(point.X - 5, point.Y), new StylusPoint(point.X + 5, point.Y)],
            new DrawingAttributes { Color = Colors.Black, Width = 3, Height = 3 });
        host.Canvas.Strokes.Add(stroke);
        return stroke;
    }
}
