using System.Windows;
using System.Windows.Controls;
using System.Windows.Ink;
using System.Windows.Input;
using System.Windows.Media;

namespace InkCanvasNext.Tests;

/// <summary>
/// 通过自定义 MockTouchDevice 驱动 InkCanvasNext 触摸状态机，断言各状态的迁移
/// 所有测试体在 STA 线程上执行（WPF 控件与触摸输入管线要求）
/// </summary>
public class TouchStateMachineTests
{
    // 坐标位于根可视（InkCanvasNext）坐标系。MockTouchDevice 预先捕获到 InnerCanvas，
    // 命中测试被跳过，因此坐标无需落在视口内；间距/位移相关的坐标一律由 TestPoints 按运行时参数推导。
    private static readonly Point P1 = new(100, 100);

    [Fact]
    public void Idle_OneFinger_EntersEvalDraw_ThenRelease_ReturnsIdle( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            var finger = host.Device( );

            finger.Down(host.Target, P1);
            Assert.True(SessionAssert.Pending(host.Canvas));

            finger.Up(host.Target, P1);
            Assert.True(SessionAssert.Idle(host.Canvas));
        });
    }

    [Fact]
    public void EvalDraw_MoveBeyondThreshold_EntersDraw( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            var finger = host.Device( );

            finger.Down(host.Target, P1);
            finger.Move(host.Target, TestPoints.BeyondDisplacement(host, P1));
            Assert.True(SessionAssert.Draw(host.Canvas));
        });
    }

    [Fact]
    public void Idle_TwoCloseFingers_EntersPanZoom( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );

            host.Device( ).Down(host.Target, P1);
            host.Device( ).Down(host.Target, TestPoints.CloseTo(host, P1));
            Assert.True(SessionAssert.ViewTransform(host.Canvas));
        });
    }

    /// <summary>多指书写须先起笔：两指张开落下按平移评估接管，不落笔</summary>
    [Fact]
    public void EvalDraw_TwoFarFingers_DrawOnly_EntersEvalPan( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );

            host.Device( ).Down(host.Target, P1);
            host.Device( ).Down(host.Target, TestPoints.FarFrom(host, P1));
            Assert.True(SessionAssert.ViewTransform(host.Canvas));
        });
    }

    /// <summary>多指书写须先起笔：已进入绘制后落第二指仍进多指书写</summary>
    [Fact]
    public void Draw_SecondFinger_DrawOnly_EntersMultiDraw( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );

            var finger = host.Device( );
            finger.Down(host.Target, P1);
            finger.Move(host.Target, TestPoints.BeyondDisplacement(host, P1));
            Assert.True(SessionAssert.Draw(host.Canvas));

            host.Device( ).Down(host.Target, TestPoints.FarFrom(host, P1));

            Assert.True(SessionAssert.MultiDraw(host.Canvas));
        });
    }

    [Fact]
    public void Draw_SecondFingerFar_EntersMultiDraw( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );

            var finger = host.Device( );
            finger.Down(host.Target, P1);
            finger.Move(host.Target, TestPoints.BeyondDisplacement(host, P1)); // EvalDraw -> Draw
            host.Device( ).Down(host.Target, TestPoints.FarFrom(host, P1));

            Assert.True(SessionAssert.MultiDraw(host.Canvas));
        });
    }

    /// <summary>Draw 中落第二指不看间距：并拢的第二指同样结束原生笔画并迁入多指书写</summary>
    [Fact]
    public void Draw_SecondFingerClose_EntersMultiDraw( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );

            var finger = host.Device( );
            finger.Down(host.Target, P1);
            finger.Move(host.Target, TestPoints.BeyondDisplacement(host, P1));
            Assert.True(SessionAssert.Draw(host.Canvas));

            host.Device( ).Down(host.Target, TestPoints.CloseTo(host, P1));

            Assert.True(SessionAssert.MultiDraw(host.Canvas));
        });
    }

    [Fact]
    public void Draw_Release_ReturnsIdle( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );

            var finger = host.Device( );
            finger.Down(host.Target, P1);
            finger.Move(host.Target, TestPoints.BeyondDisplacement(host, P1));
            Assert.True(SessionAssert.Draw(host.Canvas));

            finger.Up(host.Target, TestPoints.BeyondDisplacement(host, P1));
            Assert.True(SessionAssert.Idle(host.Canvas));
        });
    }

    [Fact]
    public void Idle_ThreeFingers_EntersEvalPan( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            var cluster = TestPoints.CloseCluster(host, P1, 3);

            host.Device( ).Down(host.Target, cluster[0]);
            host.Device( ).Down(host.Target, cluster[1]);
            host.Device( ).Down(host.Target, cluster[2]);
            Assert.True(SessionAssert.ViewTransform(host.Canvas));
        });
    }

    /// <summary>五指并拢先进入视口会话，手指数量达到掌擦阈值时转入掌擦</summary>
    [Fact]
    public void Idle_FiveCloseFingers_EntersPalmErase( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            var cluster = TestPoints.CloseCluster(host, P1, 5);

            foreach (var point in cluster)
            {
                host.Device( ).Down(host.Target, point);
            }

            Assert.True(SessionAssert.PalmErase(host.Canvas));
        });
    }

    /// <summary>掌擦抬起部分手指后仍留在擦除状态：剩余单指继续擦除抬指后落入的笔画</summary>
    [Fact]
    public void Eraser_ReleaseToSingleFinger_KeepsErasing( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            var cluster = TestPoints.CloseCluster(host, P1, 5);
            var palmSize = new Size(200, 200);
            var fingers = cluster.Select(_ => host.Device( )).ToArray( );
            for (var i = 0; i < fingers.Length; i++)
            {
                fingers[i].Down(host.Target, cluster[i], palmSize);
            }

            Assert.True(SessionAssert.PalmErase(host.Canvas));

            for (var i = 1; i < fingers.Length; i++)
            {
                fingers[i].Up(host.Target, cluster[i]);
            }

            Assert.True(SessionAssert.PalmErase(host.Canvas));
            Assert.Equal(1, host.Canvas.ActiveTouchCount);

            // 抬指后才落笔：五指初始包络不覆盖它，擦除只能由剩余触点完成
            var touchPoint = new Point(cluster[0].X + TestPoints.Spacing(host), cluster[0].Y);
            var strokePoint = host.Canvas.TranslatePoint(touchPoint, host.Target);
            var stroke = new Stroke(
                [new StylusPoint(strokePoint.X - 35, strokePoint.Y), new StylusPoint(strokePoint.X + 35, strokePoint.Y)],
                new DrawingAttributes { Color = Colors.Black, Width = 3, Height = 3 });
            host.Canvas.Strokes.Add(stroke);

            fingers[0].Move(host.Target, touchPoint, palmSize);

            Assert.DoesNotContain(stroke, host.Canvas.Strokes);
        });
    }

    // 掌擦触点数（设置项：四指 / 五指）

    /// <summary>默认掌擦触点数五：四指并拢仍进入平移评估</summary>
    [Fact]
    public void Idle_FourCloseFingers_DefaultPalmFingers_EntersEvalPan( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            var cluster = TestPoints.CloseCluster(host, P1, 4);

            foreach (var point in cluster)
            {
                host.Device( ).Down(host.Target, point);
            }

            Assert.True(SessionAssert.ViewTransform(host.Canvas));
        });
    }

    /// <summary>掌擦触点数为四：三指并拢仍进入平移评估</summary>
    [Fact]
    public void Idle_ThreeCloseFingers_PalmFingersFour_EntersEvalPan( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost(options: new( ) { PalmEraseFingers = 4 });
            var cluster = TestPoints.CloseCluster(host, P1, 3);

            foreach (var point in cluster)
            {
                host.Device( ).Down(host.Target, point);
            }

            Assert.True(SessionAssert.ViewTransform(host.Canvas));
        });
    }

    /// <summary>掌擦触点数为四：四指并拢进入视口会话后随第四指转入掌擦</summary>
    [Fact]
    public void Idle_FourCloseFingers_PalmFingersFour_EntersPalmErase( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost(options: new( ) { PalmEraseFingers = 4 });
            var cluster = TestPoints.CloseCluster(host, P1, 4);

            foreach (var point in cluster)
            {
                host.Device( ).Down(host.Target, point);
            }

            Assert.True(SessionAssert.PalmErase(host.Canvas));
        });
    }

    /// <summary>掌擦触点数为四：四指张开仍按间距判为多指书写</summary>
    [Fact]
    public void Idle_FourSpreadFingers_PalmFingersFour_EntersMultiDraw( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost(options: new( ) { PalmEraseFingers = 4, MultiDrawFromDrawOnly = false });
            var step = TestPoints.Spacing(host) + 1;

            for (var i = 0; i < 4; i++)
            {
                host.Device( ).Down(host.Target, new Point(P1.X + i * step, P1.Y));
            }

            Assert.True(SessionAssert.MultiDraw(host.Canvas));
        });
    }

    /// <summary>掌擦触点数为四：视口会话中第三指保持视口变换，第四指达到阈值转掌擦</summary>
    [Fact]
    public void ViewTransform_MoreCloseFingers_PalmFingersFour_EntersPalmErase( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost(options: new( ) { PalmEraseFingers = 4 });
            var cluster = TestPoints.CloseCluster(host, P1, 4);

            host.Device( ).Down(host.Target, cluster[0]);
            host.Device( ).Down(host.Target, cluster[1]);
            Assert.True(SessionAssert.ViewTransform(host.Canvas));

            host.Device( ).Down(host.Target, cluster[2]);
            Assert.True(SessionAssert.ViewTransform(host.Canvas));

            host.Device( ).Down(host.Target, cluster[3]);

            Assert.True(SessionAssert.PalmErase(host.Canvas));
        });
    }

    /// <summary>掌擦触点数为四：张开四指在擦除工具下进入掌擦，再落远距手指仍保持掌擦，橡皮大小只取前四指</summary>
    [Fact]
    public void Eraser_ExtraFarFinger_StaysEraserAndKeepsSize( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost(options: new( ) { PalmEraseFingers = 4 });
            host.Canvas.DrawingAttributes = host.Canvas.DrawingAttributes with { Mode = InkCanvasNextMode.EraseArea };
            var step = TestPoints.Spacing(host) + 1;

            for (var i = 0; i < 4; i++)
            {
                host.Device( ).Down(host.Target, new Point(P1.X + i * step, P1.Y));
            }

            Assert.True(SessionAssert.PalmErase(host.Canvas));

            host.Device( ).Down(host.Target, TestPoints.FarFrom(host, P1));

            Assert.True(SessionAssert.PalmErase(host.Canvas));
            var expected = Math.Clamp(
                step * 3 + host.Canvas.options.Eraser.PalmExtra,
                EraserParameters.DiameterMin,
                EraserParameters.DiameterMax);
            Assert.Equal(expected, host.Canvas.Eraser.Diameter, 9);
        });
    }

    [Fact]
    public void Idle_SelectMode_OneFinger_EntersSelection( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            host.Canvas.DrawingAttributes = host.Canvas.DrawingAttributes with { Mode = InkCanvasNextMode.Select };

            var finger = host.Device( );
            finger.Down(host.Target, P1);
            Assert.True(SessionAssert.Selection(host.Canvas));

            // 选区入口优先于 EvalDraw，且 count==0 回 Idle
            finger.Up(host.Target, P1);
            Assert.True(SessionAssert.Idle(host.Canvas));
        });
    }

    // PanZoom（附加指不参与迁移，减为单指迁平移评估）

    [Fact]
    public void PanZoom_StaysPanZoom_WhileTwoFingers( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );

            var a = host.Device( );
            var b = host.Device( );
            a.Down(host.Target, P1);
            b.Down(host.Target, TestPoints.CloseTo(host, P1));
            Assert.True(SessionAssert.ViewTransform(host.Canvas));

            a.Move(host.Target, new Point(150, 150));
            Assert.True(SessionAssert.ViewTransform(host.Canvas));
        });
    }

    [Fact]
    public void PanZoom_ReleaseToOneFinger_EntersEvalPan( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );

            var a = host.Device( );
            var b = host.Device( );
            a.Down(host.Target, P1);
            b.Down(host.Target, TestPoints.CloseTo(host, P1));
            Assert.True(SessionAssert.ViewTransform(host.Canvas));

            b.Up(host.Target, TestPoints.CloseTo(host, P1));
            Assert.True(SessionAssert.ViewTransform(host.Canvas));
        });
    }

    /// <summary>视口变换会话独占输入：并拢的新触点并入同一会话，阈值外的新触点保持忽略</summary>
    [Fact]
    public void ViewTransform_Exclusive_FarTouchIgnored_NearTouchJoinsSameSession( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            var a = host.Device( );
            var b = host.Device( );
            a.Down(host.Target, P1);
            b.Down(host.Target, TestPoints.CloseTo(host, P1));
            Assert.True(SessionAssert.ViewTransform(host.Canvas));
            var owner = Assert.Single(host.Canvas.CaptureDebugSnapshot( ).Sessions);

            var far = host.Device( );
            far.Down(host.Target, TestPoints.FarFrom(host, P1));
            var afterFar = host.Canvas.CaptureDebugSnapshot( );
            var item = Assert.Single(afterFar.Sessions);
            Assert.True(host.Canvas.IsGestureActive);
            Assert.Equal(BehaviorKind.ViewTransform, item.Position.Kind);
            Assert.Equal(owner.Index, afterFar.Sessions[0].Index);
            Assert.Equal(-1, Assert.Single(afterFar.Touches, touch => touch.Id == far.Id).Owner);

            var near = host.Device( );
            near.Down(host.Target, TestPoints.CloseTo(host, P1));
            var afterNear = host.Canvas.CaptureDebugSnapshot( );
            var session = Assert.Single(afterNear.Sessions);
            Assert.Equal(BehaviorKind.ViewTransform, session.Position.Kind);
            Assert.Equal(3, session.Fingers);
            Assert.All(
                afterNear.Touches.Where(touch => touch.Id != far.Id),
                touch => Assert.Equal(session.Index, touch.Owner));
        });
    }

    /// <summary>PanZoom 中张开的附加指不参与迁移：不迁多指书写，双指手势继续按前两指执行</summary>
    [Fact]
    public void PanZoom_ExtraFarFinger_StaysPanZoom( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );

            var a = host.Device( );
            var b = host.Device( );
            a.Down(host.Target, P1);
            b.Down(host.Target, TestPoints.CloseTo(host, P1));
            Assert.True(SessionAssert.ViewTransform(host.Canvas));

            host.Device( ).Down(host.Target, TestPoints.FarFrom(host, P1));
            Assert.True(SessionAssert.ViewTransform(host.Canvas));
        });
    }

    /// <summary>平移评估没有回 PanZoom 的迁移：抬指后再落第二指仍留在评估态，需全部抬起重新开始双指手势</summary>
    [Fact]
    public void EvalPan_FingerCountChanges_StaysEvalPan( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            var cluster = TestPoints.CloseCluster(host, P1, 3);

            var a = host.Device( );
            var b = host.Device( );
            var c = host.Device( );
            a.Down(host.Target, cluster[0]);
            b.Down(host.Target, cluster[1]);
            c.Down(host.Target, cluster[2]);
            Assert.True(SessionAssert.ViewTransform(host.Canvas));

            c.Up(host.Target, cluster[2]);
            Assert.True(SessionAssert.ViewTransform(host.Canvas));

            host.Device( ).Down(host.Target, TestPoints.CloseTo(host, cluster[0]));
            Assert.True(SessionAssert.ViewTransform(host.Canvas));
        });
    }

    [Fact]
    public void PanZoom_ReleaseAll_ReturnsIdle( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );

            var a = host.Device( );
            var b = host.Device( );
            a.Down(host.Target, P1);
            b.Down(host.Target, TestPoints.CloseTo(host, P1));
            Assert.True(SessionAssert.ViewTransform(host.Canvas));

            a.Up(host.Target, P1);
            b.Up(host.Target, TestPoints.CloseTo(host, P1));
            Assert.True(SessionAssert.Idle(host.Canvas));
        });
    }

    /// <summary>双指手势减为单指后拖动：平移评估随位移提交为 Pan 并平移画布</summary>
    [Fact]
    public void PanZoom_ReleaseToOneFinger_MoveCommitsPanAndPans( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );

            var a = host.Device( );
            var b = host.Device( );
            a.Down(host.Target, P1);
            b.Down(host.Target, TestPoints.CloseTo(host, P1));
            b.Up(host.Target, TestPoints.CloseTo(host, P1)); // PanZoom -> EvalPan（剩 a）

            var before = host.Canvas.OffsetX;
            a.Move(host.Target, new Point(50, 100)); // 向左平移 50px，位移超过阈值提交 Pan
            Assert.True(SessionAssert.ViewTransform(host.Canvas));

            // 平移直接写入视图变换，读取的偏移就是屏幕位置
            Assert.Equal(before + 50, host.Canvas.OffsetX, 6);

            a.Up(host.Target, new Point(50, 100));
            Assert.True(SessionAssert.Idle(host.Canvas));
            host.Canvas.UpdateLayout( );
            Assert.Equal(before + 50, host.Canvas.OffsetX, 6);
        });
    }

    // EvalPan（多指平移评估：位移提交前可迁掌擦与多指书写，提交后锁定）

    /// <summary>三指并拢进入评估，位移超过阈值提交为 Pan；提交后张开与附加指均不迁移，触点清空才回 Idle</summary>
    [Fact]
    public void EvalPan_MoveBeyondThreshold_CommitsPan_AndLocks( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            var cluster = TestPoints.CloseCluster(host, P1, 3);

            var a = host.Device( );
            var b = host.Device( );
            var c = host.Device( );
            a.Down(host.Target, cluster[0]);
            b.Down(host.Target, cluster[1]);
            c.Down(host.Target, cluster[2]);
            Assert.True(SessionAssert.ViewTransform(host.Canvas));

            a.Move(host.Target, TestPoints.BeyondDisplacement(host, cluster[0]));
            Assert.True(SessionAssert.ViewTransform(host.Canvas));

            // 提交后手指张开仍留在 Pan：平移锁定，不迁多指书写
            b.Move(host.Target, TestPoints.FarFrom(host, cluster[1]));
            Assert.True(SessionAssert.ViewTransform(host.Canvas));

            // 附加指同样不引发迁移
            var farPoint = TestPoints.FarFrom(host, P1);
            var d = host.Device( );
            d.Down(host.Target, farPoint);
            Assert.True(SessionAssert.ViewTransform(host.Canvas));

            a.Up(host.Target, TestPoints.BeyondDisplacement(host, cluster[0]));
            b.Up(host.Target, TestPoints.FarFrom(host, cluster[1]));
            c.Up(host.Target, cluster[2]);
            d.Up(host.Target, farPoint);
            Assert.True(SessionAssert.Idle(host.Canvas));
        });
    }

    /// <summary>视口会话中张开手指保持视口变换，不转多指书写</summary>
    [Fact]
    public void ViewTransform_SpreadFingers_StaysViewTransform( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost(options: new( ) { MultiDrawFromDrawOnly = false });
            var cluster = TestPoints.CloseCluster(host, P1, 3);

            var a = host.Device( );
            var b = host.Device( );
            var c = host.Device( );
            a.Down(host.Target, cluster[0]);
            b.Down(host.Target, cluster[1]);
            c.Down(host.Target, cluster[2]);
            Assert.True(SessionAssert.ViewTransform(host.Canvas));

            c.Move(host.Target, TestPoints.FarFrom(host, cluster[2]));

            Assert.True(SessionAssert.ViewTransform(host.Canvas));
        });
    }

    /// <summary>多指书写须先起笔：平移评估中张开手指仍留在评估，位移超过阈值才提交平移</summary>
    [Fact]
    public void EvalPan_SpreadFingers_DrawOnly_StaysEvalPan( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            var cluster = TestPoints.CloseCluster(host, P1, 3);

            var a = host.Device( );
            var b = host.Device( );
            var c = host.Device( );
            a.Down(host.Target, cluster[0]);
            b.Down(host.Target, cluster[1]);
            c.Down(host.Target, cluster[2]);
            Assert.True(SessionAssert.ViewTransform(host.Canvas));

            c.Move(host.Target, TestPoints.FarFrom(host, cluster[2]));

            Assert.True(SessionAssert.ViewTransform(host.Canvas));
        });
    }

    /// <summary>视口会话中落满掌擦触点数转入掌擦：不足阈值仍保持视口变换</summary>
    [Fact]
    public void ViewTransform_PalmFingers_EntersPalmEraseAtThreshold( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            var cluster = TestPoints.CloseCluster(host, P1, 5);
            for (var i = 0; i < 3; i++)
            {
                host.Device( ).Down(host.Target, cluster[i]);
            }

            Assert.True(SessionAssert.ViewTransform(host.Canvas));

            host.Device( ).Down(host.Target, cluster[3]);
            Assert.True(SessionAssert.ViewTransform(host.Canvas));

            host.Device( ).Down(host.Target, cluster[4]);

            Assert.True(SessionAssert.PalmErase(host.Canvas));
        });
    }

    // MultiDraw

    /// <summary>MultiDraw 抬到单指后，剩余手指的笔画不被截断，继续追加点直到抬手提交</summary>
    [Fact]
    public void MultiDraw_ReleaseToOneFinger_ContinuesDrawing( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost(options: new( ) { MultiDrawFromDrawOnly = false });

            var a = host.Device( );
            var b = host.Device( );
            var farPoint = TestPoints.FarFrom(host, P1);
            a.Down(host.Target, P1);
            b.Down(host.Target, farPoint);
            a.Move(host.Target, new Point(P1.X + 10, P1.Y));
            Assert.True(SessionAssert.MultiDraw(host.Canvas));

            b.Up(host.Target, farPoint);
            Assert.True(SessionAssert.Draw(host.Canvas));

            var committed = host.Canvas.Strokes.Count;
            a.Move(host.Target, new Point(P1.X + 60, P1.Y));
            Assert.Equal(committed, host.Canvas.Strokes.Count);

            a.Up(host.Target, new Point(P1.X + 60, P1.Y));
            Assert.Equal(committed + 1, host.Canvas.Strokes.Count);
            Assert.True(host.Canvas.Strokes[^1].StylusPoints.Count >= 3);
        });
    }

    [Fact]
    public void MultiDraw_ReleaseAll_ReturnsIdle( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost(options: new( ) { MultiDrawFromDrawOnly = false });

            var a = host.Device( );
            var b = host.Device( );
            a.Down(host.Target, P1);
            b.Down(host.Target, TestPoints.FarFrom(host, P1));
            Assert.True(SessionAssert.MultiDraw(host.Canvas));

            a.Up(host.Target, P1);
            b.Up(host.Target, TestPoints.FarFrom(host, P1));
            Assert.True(SessionAssert.Idle(host.Canvas));
        });
    }

    /// <summary>控件卸载：在途触摸复位，多指笔画按抬手提交</summary>
    [Fact]
    public void Unloaded_ResetsTouchState( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            var finger = host.Device( );
            finger.Down(host.Target, new Point(100, 100));
            Assert.True(SessionAssert.Pending(host.Canvas));

            host.Canvas.RaiseEvent(new RoutedEventArgs(FrameworkElement.UnloadedEvent));

            Assert.True(SessionAssert.Idle(host.Canvas));
        });
    }

    /// <summary>多指作画中重置输入（换页/窗口失活路径）：在途笔画按抬手提交，状态回 Idle</summary>
    [Fact]
    public void MultiDraw_ResetTouchState_CommitsInflightStrokes( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost(options: new( ) { MultiDrawFromDrawOnly = false });

            var a = host.Device( );
            var b = host.Device( );
            var farPoint = TestPoints.FarFrom(host, P1);
            a.Down(host.Target, P1);
            b.Down(host.Target, farPoint);
            Assert.True(SessionAssert.MultiDraw(host.Canvas));

            a.Move(host.Target, new Point(120, 120));
            b.Move(host.Target, new Point(farPoint.X, farPoint.Y + 100));

            host.Canvas.ResetTouchState( );

            Assert.True(SessionAssert.Idle(host.Canvas));
            Assert.Equal(2, host.Canvas.Strokes.Count);
        });
    }

    // 编辑模式的覆盖与恢复（OverridesEditing 元数据）

    /// <summary>MultiDraw --> Draw：迁出覆盖编辑模式的接管态时，把编辑模式恢复为当前工具</summary>
    [Fact]
    public void MultiDraw_ReleaseToOneFinger_KeepsEditingModeNone( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost(options: new( ) { MultiDrawFromDrawOnly = false });
            var farPoint = TestPoints.FarFrom(host, P1);

            var a = host.Device( );
            var b = host.Device( );
            a.Down(host.Target, P1);
            b.Down(host.Target, farPoint);
            Assert.True(SessionAssert.MultiDraw(host.Canvas));
            Assert.Equal(InkCanvasEditingMode.None, host.Canvas.InnerCanvas.EditingMode);

            b.Up(host.Target, farPoint);
            Assert.True(SessionAssert.Draw(host.Canvas));
            Assert.Equal(InkCanvasEditingMode.None, host.Canvas.InnerCanvas.EditingMode);

            a.Up(host.Target, P1);
            Assert.True(SessionAssert.Idle(host.Canvas));
            Assert.Equal(InkCanvasEditingMode.None, host.Canvas.InnerCanvas.EditingMode);
        });
    }

    /// <summary>双指手势中切换工具：EditingMode 延迟到迁出路径统一应用为当前模式（取代 prevMode/RestoreMode）</summary>
    [Fact]
    public void PanZoom_ModeSwitchDuringGesture_AppliesNewModeOnExit( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            var closePoint = TestPoints.CloseTo(host, P1);

            var a = host.Device( );
            var b = host.Device( );
            a.Down(host.Target, P1);
            b.Down(host.Target, closePoint);
            Assert.True(SessionAssert.ViewTransform(host.Canvas));
            Assert.Equal(InkCanvasEditingMode.None, host.Canvas.InnerCanvas.EditingMode);

            host.Canvas.DrawingAttributes = host.Canvas.DrawingAttributes with { Mode = InkCanvasNextMode.EraseStroke };
            Assert.Equal(InkCanvasEditingMode.None, host.Canvas.InnerCanvas.EditingMode);

            a.Up(host.Target, P1);
            b.Up(host.Target, closePoint);
            Assert.True(SessionAssert.Idle(host.Canvas));
            Assert.Equal(InkCanvasEditingMode.None, host.Canvas.InnerCanvas.EditingMode);
        });
    }

    /// <summary>单指按住未起笔时切换工具：迁出 EvalDraw 回 Idle 时应用新模式</summary>
    [Fact]
    public void EvalDraw_ModeSwitchDuringStroke_AppliesNewModeOnRelease( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );

            var finger = host.Device( );
            finger.Down(host.Target, P1);
            Assert.True(SessionAssert.Pending(host.Canvas));
            Assert.Equal(InkCanvasEditingMode.None, host.Canvas.InnerCanvas.EditingMode);

            host.Canvas.DrawingAttributes = host.Canvas.DrawingAttributes with { Mode = InkCanvasNextMode.EraseStroke };
            Assert.Equal(InkCanvasEditingMode.None, host.Canvas.InnerCanvas.EditingMode);

            finger.Up(host.Target, P1);
            Assert.True(SessionAssert.Idle(host.Canvas));
            Assert.Equal(InkCanvasEditingMode.None, host.Canvas.InnerCanvas.EditingMode);
            Assert.Empty(host.Canvas.Strokes);
        });
    }

    // ResetTouchState（换页/窗口失活路径）

    [Fact]
    public void PanZoom_ResetTouchState_RestoresEditingMode( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            var closePoint = TestPoints.CloseTo(host, P1);

            var a = host.Device( );
            var b = host.Device( );
            a.Down(host.Target, P1);
            b.Down(host.Target, closePoint);
            Assert.True(SessionAssert.ViewTransform(host.Canvas));
            Assert.Equal(InkCanvasEditingMode.None, host.Canvas.InnerCanvas.EditingMode);

            host.Canvas.ResetTouchState( );

            Assert.True(SessionAssert.Idle(host.Canvas));
            Assert.Equal(InkCanvasEditingMode.None, host.Canvas.InnerCanvas.EditingMode);
        });
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void SequentialTwoFingersInk_DrawsStrokesWithoutViewTransform(bool highlighter)
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost(options: new( ) { SimultaneousTouchWindow = 0 });
            var attributes = host.Canvas.DrawingAttributes.DrawingAttributes;
            attributes.IsHighlighter = highlighter;
            host.Canvas.DrawingAttributes = host.Canvas.DrawingAttributes with { DrawingAttributes = attributes };
            var startA = P1;
            var startB = TestPoints.CloseTo(host, startA);
            var a = host.Device( );
            var b = host.Device( );

            a.Down(host.Target, startA);
            b.Down(host.Target, startB);

            var pending = host.Canvas.CaptureDebugSnapshot( );
            Assert.Equal(2, pending.Sessions.Length);
            Assert.All(pending.Sessions, session => Assert.Equal(BehaviorKind.Primary, session.Position.Kind));
            Assert.All(pending.Sessions, session => Assert.Equal(SessionPhase.Pending, session.Position.Phase));

            var endA = TestPoints.BeyondDisplacement(host, startA);
            var endB = TestPoints.BeyondDisplacement(host, startB);
            a.Move(host.Target, endA);
            b.Move(host.Target, endB);
            a.Up(host.Target, endA);
            b.Up(host.Target, endB);

            Assert.Equal(2, host.Canvas.Strokes.Count);
            Assert.All(host.Canvas.Strokes, stroke => Assert.Equal(highlighter, stroke.DrawingAttributes.IsHighlighter));
            Assert.True(SessionAssert.Idle(host.Canvas));
        });
    }

    [Theory]
    [InlineData(4)]
    [InlineData(5)]
    public void SequentialFingers_PalmThreshold_DoNotEnterEraser(int palmFingers)
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost(options: new( )
            {
                PalmEraseFingers = palmFingers,
                SimultaneousTouchWindow = 0
            });
            var points = Enumerable.Range(0, palmFingers)
                .Select(index => new Point(P1.X + index * host.Canvas.options.SimultaneousTouchMoveTolerance, P1.Y))
                .ToArray( );
            foreach (var point in points)
            {
                host.Device( ).Down(host.Target, point);
            }

            var snapshot = host.Canvas.CaptureDebugSnapshot( );
            Assert.Equal(palmFingers, snapshot.Sessions.Length);
            Assert.All(snapshot.Sessions, session => Assert.Equal(BehaviorKind.Primary, session.Position.Kind));
            Assert.All(snapshot.Sessions, session => Assert.Equal(SessionPhase.Pending, session.Position.Phase));
            Assert.False(SessionAssert.PalmErase(host.Canvas));
            Assert.False(SessionAssert.ViewTransform(host.Canvas));
        });
    }

    [Fact]
    public void SequentialTwoCloseFingersEraseArea_StaysErase( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost(options: new( ) { SimultaneousTouchWindow = 0 });
            host.Mode = InkCanvasNextMode.EraseArea;
            var first = host.Device( );
            var second = host.Device( );

            first.Down(host.Target, P1);
            second.Down(host.Target, new Point(P1.X + host.Canvas.options.PalmMergeDistance * 0.5, P1.Y));

            var snapshot = host.Canvas.CaptureDebugSnapshot( );
            var session = Assert.Single(snapshot.Sessions);
            Assert.Equal(BehaviorKind.Erase, session.Position.Kind);
            Assert.Equal(SessionPhase.Pending, session.Position.Phase);
            Assert.Equal(2, session.Fingers);
            Assert.False(SessionAssert.ViewTransform(host.Canvas));
        });
    }

    [Fact]
    public void NearSimultaneous_SmallMoveKeepsGesture_LargeMoveSplits( )
    {
        StaTest.Run(( ) =>
        {
            using var allowed = new TouchHost( );
            var tolerance = allowed.Canvas.options.SimultaneousTouchMoveTolerance;
            var first = allowed.Device( );
            var second = allowed.Device( );
            first.Down(allowed.Target, P1);
            first.Move(allowed.Target, new Point(P1.X + tolerance * 0.5, P1.Y));
            second.Down(allowed.Target, TestPoints.CloseTo(allowed, P1));
            Assert.True(SessionAssert.ViewTransform(allowed.Canvas));
        });

        StaTest.Run(( ) =>
        {
            using var split = new TouchHost( );
            var tolerance = split.Canvas.options.SimultaneousTouchMoveTolerance;
            var first = split.Device( );
            var second = split.Device( );
            first.Down(split.Target, P1);
            var moved = new Point(P1.X + Math.Min(tolerance + 2, TestPoints.Displacement(split) - 1), P1.Y);
            first.Move(split.Target, moved);
            second.Down(split.Target, TestPoints.CloseTo(split, P1));

            var snapshot = split.Canvas.CaptureDebugSnapshot( );
            Assert.Equal(2, snapshot.Sessions.Length);
            Assert.All(snapshot.Sessions, session => Assert.Equal(BehaviorKind.Primary, session.Position.Kind));
            Assert.False(SessionAssert.ViewTransform(split.Canvas));
        });
    }

    [Fact]
    public void Eraser_ResetTouchState_RestoresEditingMode( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            var spacing = TestPoints.Spacing(host);
            var palmSize = new Size(200, 200);

            for (var i = 0; i < 5; i++)
            {
                host.Device( ).Down(host.Target, new Point(P1.X + i * spacing / 10, P1.Y), palmSize);
            }

            Assert.True(SessionAssert.PalmErase(host.Canvas));
            Assert.Equal(InkCanvasEditingMode.None, host.Canvas.InnerCanvas.EditingMode);

            host.Canvas.ResetTouchState( );

            Assert.True(SessionAssert.Idle(host.Canvas));
            Assert.Equal(InkCanvasEditingMode.None, host.Canvas.InnerCanvas.EditingMode);
        });
    }
}
