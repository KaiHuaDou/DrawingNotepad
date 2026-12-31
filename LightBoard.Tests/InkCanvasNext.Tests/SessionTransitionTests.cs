using System;
using System.Linq;
using System.Windows;

namespace InkCanvasNext.Tests;

/// <summary>会话状态与迁移边：名义状态、工具冻结、边表完整性</summary>
public class SessionTransitionTests
{
    private static readonly Point P1 = new(220, 320);

    [Fact]
    public void EdgeTable_EveryEdgeId_HasRow( )
    {
        foreach (var id in Enum.GetValues<EdgeId>( ))
        {
            Assert.Contains(EdgeTable.All, def => def.Id == id);
        }
    }

    [Fact]
    public void EdgeTable_ExitEdges_EndAtNone( )
    {
        foreach (var def in EdgeTable.All)
        {
            if (def.Id is EdgeId.ContactExit or EdgeId.ExclusiveExit
                or EdgeId.ResetExit or EdgeId.MergeSource or EdgeId.ToolChanged)
            {
                Assert.Equal(SessionState.None, def.To);
            }
        }
    }

    [Fact]
    public void LineErase_DownAndMove_TraversesLineStates( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            host.Mode = InkCanvasNextMode.EraseStroke;
            var finger = host.Device( );
            finger.Down(host.Target, P1);

            var pending = Assert.Single(host.Canvas.CaptureDebugSnapshot( ).Sessions);
            Assert.Equal(SessionState.LineErasePending, pending.Position.State);

            finger.Move(host.Target, TestPoints.BeyondDisplacement(host, P1));
            var active = Assert.Single(host.Canvas.CaptureDebugSnapshot( ).Sessions);
            Assert.Equal(SessionState.LineEraseActive, active.Position.State);

            finger.Up(host.Target, TestPoints.BeyondDisplacement(host, P1));
            Assert.True(SessionAssert.Idle(host.Canvas));
        });
    }

    [Fact]
    public void AreaErase_DownAndMove_TraversesAreaStates( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            host.Mode = InkCanvasNextMode.EraseArea;
            var finger = host.Device( );
            finger.Down(host.Target, P1);

            var pending = Assert.Single(host.Canvas.CaptureDebugSnapshot( ).Sessions);
            Assert.Equal(SessionState.AreaErasePending, pending.Position.State);

            var moved = TestPoints.BeyondDisplacement(host, P1);
            finger.Move(host.Target, moved);
            var active = Assert.Single(host.Canvas.CaptureDebugSnapshot( ).Sessions);
            Assert.Equal(SessionState.AreaEraseActive, active.Position.State);

            finger.Up(host.Target, moved);
        });
    }

    [Fact]
    public void ToolChanged_AreaEraseSession_ExitsAndHidesEraser( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            host.Mode = InkCanvasNextMode.EraseArea;
            var finger = host.Device( );
            finger.Down(host.Target, P1);
            Assert.True(host.Canvas.Eraser.FeedbackVisible);

            host.Mode = InkCanvasNextMode.Ink;

            Assert.Empty(host.Canvas.CaptureDebugSnapshot( ).Sessions);
            Assert.False(host.Canvas.Eraser.FeedbackVisible);
            finger.Up(host.Target, P1);
        });
    }

    [Fact]
    public void ToolSwitch_PrimarySession_KeepsFrozenInkTool( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            var finger = host.Device( );
            finger.Down(host.Target, P1);
            var before = Assert.Single(host.Canvas.CaptureDebugSnapshot( ).Sessions);
            Assert.Equal(InkCanvasNextMode.Ink, before.Tool.Mode);

            host.Mode = InkCanvasNextMode.EraseStroke;
            finger.Move(host.Target, TestPoints.BeyondDisplacement(host, P1));

            var after = Assert.Single(host.Canvas.CaptureDebugSnapshot( ).Sessions);
            Assert.Equal(SessionState.PrimaryActive, after.Position.State);
            Assert.Equal(InkCanvasNextMode.Ink, after.Tool.Mode);
            finger.Up(host.Target, TestPoints.BeyondDisplacement(host, P1));
        });
    }
}
