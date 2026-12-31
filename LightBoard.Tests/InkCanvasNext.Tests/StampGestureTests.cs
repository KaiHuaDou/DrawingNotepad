using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Ink;
using System.Windows.Input;
using System.Windows.Media;

using LightBoard.Tests.Toolbar;

using static InkCanvasNext.Tests.SelectionTestHelpers;

// 对应：LightBoard/InkCanvasNext/Strokes.cs
namespace InkCanvasNext.Tests;

/// <summary>盖章模式下的手势路由</summary>
public class StampGestureTests
{
    // 盖章模式

    /// <summary>盖章模式下远距多指留在待定，不进入多指绘制，抬手不落章</summary>
    [Fact]
    public void StampMode_FarFingers_StayPending_WithoutStrokesOrStamp( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost(options: new( ) { MultiDrawFromDrawOnly = false });
            host.Canvas.DrawingAttributes = host.Canvas.DrawingAttributes with { Stamp = StampAction.Clone };
            host.Canvas.Strokes.Add(TestStrokes.MakeStroke( ));
            TestSelection.ForceSelection(host.Canvas, host.Canvas.Strokes);

            var a = host.Device( );
            var b = host.Device( );
            var farPoint = TestPoints.FarFrom(host, P1);
            a.Down(host.Target, P1);
            b.Down(host.Target, farPoint);
            Assert.True(SessionAssert.Pending(host.Canvas));

            a.Move(host.Target, TestPoints.BeyondDisplacement(host, P1));
            b.Up(host.Target, farPoint);
            a.Up(host.Target, TestPoints.BeyondDisplacement(host, P1));
            Assert.True(SessionAssert.Idle(host.Canvas));
            Assert.Single(host.Canvas.Strokes);
        });
    }
}

