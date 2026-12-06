using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Ink;
using System.Windows.Input;
using System.Windows.Media;

using static InkCanvasNext.Tests.SelectionTestHelpers;

// 对应：LightBoard/InkCanvasNext/Strokes.cs
namespace InkCanvasNext.Tests;

/// <summary>盖章模式下的手势路由</summary>
public class StampGestureTests
{
    // 盖章模式

    /// <summary>盖章期间迁入 MultiDraw：多指不创建笔画、抬手不落章</summary>
    [Fact]
    public void StampMode_FarFingers_EnterMultiDraw_WithoutStrokesOrStamp( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost(options: new( ) { MultiDrawFromDrawOnly = false });
            host.Canvas.DrawingAttributes = host.Canvas.DrawingAttributes with { Stamp = StampAction.Clone };

            var a = host.Device( );
            var b = host.Device( );
            var farPoint = TestPoints.FarFrom(host, P1);
            a.Down(host.Target, P1);
            b.Down(host.Target, farPoint);
            Assert.Equal(TouchState.MultiDraw, host.Canvas.State);

            a.Up(host.Target, P1);
            b.Up(host.Target, farPoint);
            Assert.Equal(TouchState.Idle, host.Canvas.State);
            Assert.Empty(host.Canvas.Strokes);
        });
    }
}

