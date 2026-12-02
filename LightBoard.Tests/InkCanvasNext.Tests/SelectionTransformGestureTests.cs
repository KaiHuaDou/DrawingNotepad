using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Ink;
using System.Windows.Input;
using System.Windows.Media;

using static InkCanvasNext.Tests.SelectionTestHelpers;

// 对应：LightBoard/InkCanvasNext/SelectionTransform.cs
namespace InkCanvasNext.Tests;

/// <summary>选区变换：双指相似变换、拖动、抬指接手与撤销结算</summary>
public class SelectionTransformGestureTests
{
    /// <summary>
    /// 双指相似变换：基线两指 (200,100)/(300,100) 移到 (280,10)/(280,210)，
    /// 即绕基线中点 (250,100) 旋转 90 度、间距放大 2 倍、中点平移到 (280,110)
    /// 基线瞬间位于第一指处的笔画触点必须落在第一指终点，其余触点按同一相似变换映射
    /// </summary>
    [Fact]
    public void SelectMode_Pinch_RotateScaleTranslate_SelectionTracksFingers( )
    {
        StaTest.Run(( ) =>
        {
            using var host = CreateSelectHost(PinchStrokePoints);

            var a = host.Device( );
            var b = host.Device( );
            a.Down(host.Target, new Point(200, 100));
            b.Down(host.Target, new Point(300, 100));

            a.Move(host.Target, new Point(280, 10));
            b.Move(host.Target, new Point(280, 210));
            a.Up(host.Target, new Point(280, 10));
            b.Up(host.Target, new Point(280, 210));

            var points = host.Canvas.Strokes[0].StylusPoints;
            var shift = host.ContentShift;
            AssertPoint(points[0], 288 + shift.X, -30 + shift.Y);
            AssertPoint(points[1], 280 + shift.X, 10 + shift.Y);
            AssertPoint(points[2], 280 + shift.X, 210 + shift.Y);
            AssertPoint(points[3], 272 + shift.X, 250 + shift.Y);
        });
    }

    /// <summary>捏合中抬起一指后，剩余指继续拖动，位移从抬指瞬间开始累计（不跳变、不吞掉这一帧）</summary>
    [Fact]
    public void SelectMode_PinchThenLiftOneFinger_DragContinuesFromRemainingFinger( )
    {
        StaTest.Run(( ) =>
        {
            using var host = CreateSelectHost(PinchStrokePoints);

            var a = host.Device( );
            var b = host.Device( );
            a.Down(host.Target, new Point(200, 100));
            b.Down(host.Target, new Point(300, 100));

            b.Up(host.Target, new Point(300, 100));
            Assert.Equal(TouchState.Selection, host.Canvas.State);

            a.Move(host.Target, new Point(210, 110));
            a.Up(host.Target, new Point(210, 110));

            AssertPoints(host.Canvas.Strokes[0].StylusPoints, new Point(190, 106), new Point(210, 110), new Point(310, 110), new Point(330, 114));
        });
    }

    /// <summary>框内按下拖动后落第二指即升级为双指相似变换：随后两指纯平移，选区位移等于平移量</summary>
    [Fact]
    public void SelectMode_DragThenSecondFinger_BecomesPinch( )
    {
        StaTest.Run(( ) =>
        {
            using var host = CreateSelectHost(PinchStrokePoints);

            var a = host.Device( );
            var b = host.Device( );
            a.Down(host.Target, new Point(320, 100));
            b.Down(host.Target, new Point(200, 100));

            a.Move(host.Target, new Point(335, 125));
            b.Move(host.Target, new Point(215, 125));
            a.Up(host.Target, new Point(335, 125));
            b.Up(host.Target, new Point(215, 125));

            AssertPoints(host.Canvas.Strokes[0].StylusPoints, new Point(195, 121), new Point(215, 125), new Point(315, 125), new Point(335, 129));
        });
    }

    /// <summary>一次"双指捏合 -> 抬一指 -> 拖动"的手势只产生一条撤销记录</summary>
    [Fact]
    public void SelectMode_PinchWithRebase_UndoRestoresWholeGesture( )
    {
        StaTest.Run(( ) =>
        {
            using var host = CreateSelectHost(PinchStrokePoints);

            var a = host.Device( );
            var b = host.Device( );
            a.Down(host.Target, new Point(200, 100));
            b.Down(host.Target, new Point(300, 100));
            a.Move(host.Target, new Point(280, 10));
            b.Move(host.Target, new Point(280, 210));
            b.Up(host.Target, new Point(280, 210));
            a.Move(host.Target, new Point(290, 20));
            a.Up(host.Target, new Point(290, 20));

            Assert.True(host.Canvas.CanUndo);
            host.Canvas.Undo( );

            var shift = host.ContentShift;
            AssertPoints(
                host.Canvas.Strokes[0].StylusPoints,
                [.. PinchStrokePoints.Select(p => new Point(p.X + shift.X, p.Y + shift.Y))]);
        });
    }
    /// <summary>3 指全落在选区内：保持选区手势但降为只平移，后续移动仅平移选区，不缩放旋转</summary>
    [Fact]
    public void SelectMode_ThreeFingersInsideSelection_TranslatesOnly( )
    {
        StaTest.Run(( ) =>
        {
            using var host = CreateSelectHost(PinchStrokePoints);

            var a = host.Device( );
            var b = host.Device( );
            var c = host.Device( );
            // 三指全部落在选区包围盒内
            a.Down(host.Target, new Point(200, 100));
            b.Down(host.Target, new Point(205, 100));
            c.Down(host.Target, new Point(210, 100));
            Assert.Equal(TouchState.Selection, host.Canvas.State);

            a.Move(host.Target, new Point(250, 100));
            a.Up(host.Target, new Point(250, 100));
            b.Up(host.Target, new Point(205, 100));
            c.Up(host.Target, new Point(210, 100));

            // 只平移 (+50, 0)：点间距与形状不变
            AssertPoints(host.Canvas.Strokes[0].StylusPoints,
                new Point(230, 96), new Point(250, 100), new Point(350, 100), new Point(370, 104));
        });
    }

    /// <summary>选区手势进行中附加手指横跨选区内外：不升级双指变换、不迁入平移评估，移动手势继续</summary>
    [Fact]
    public void SelectMode_MixedFingers_KeepsSelectionGesture( )
    {
        StaTest.Run(( ) =>
        {
            using var host = CreateSelectHost(PinchStrokePoints);

            var a = host.Device( );
            a.Down(host.Target, new Point(200, 100));
            Assert.Equal(TouchState.Selection, host.Canvas.State);

            // 第二指落在选区外：横跨内外，不升级为双指变换
            var b = host.Device( );
            b.Down(host.Target, new Point(500, 100));
            Assert.Equal(TouchState.Selection, host.Canvas.State);

            // 第三指仍在选区外：横跨内外，不迁入平移评估
            var c = host.Device( );
            c.Down(host.Target, new Point(505, 100));
            Assert.Equal(TouchState.Selection, host.Canvas.State);

            a.Move(host.Target, new Point(250, 100));
            a.Up(host.Target, new Point(250, 100));
            b.Up(host.Target, new Point(500, 100));
            c.Up(host.Target, new Point(505, 100));

            // 移动手势未被接管：选区只平移 (+50, 0)，点间距不变
            AssertPoints(host.Canvas.Strokes[0].StylusPoints,
                new Point(230, 96), new Point(250, 100), new Point(350, 100), new Point(370, 104));
        });
    }

    /// <summary>选区外的手先落、选区内的手后落：由在内的第一根手指拖动，套索不生效、选型保留</summary>
    [Fact]
    public void SelectMode_OutsideFingerFirst_InsideFingerDragsSelection( )
    {
        StaTest.Run(( ) =>
        {
            // 笔画在竖向留出余量，使选区内存在离所有手柄都超过命中半径的落指点
            using var host = CreateSelectHost(new Point(180, 60), new Point(320, 150));

            var outside = host.Device( );
            var inside = host.Device( );

            outside.Down(host.Target, new Point(600, 600));
            Assert.Equal(TouchState.Selection, host.Canvas.State);
            Assert.NotNull(host.Canvas.GetSelectionScreenBounds(host.Canvas));

            inside.Down(host.Target, new Point(250, 105));
            Assert.Equal(TouchState.Selection, host.Canvas.State);

            inside.Move(host.Target, new Point(290, 105));
            inside.Up(host.Target, new Point(290, 105));
            outside.Up(host.Target, new Point(600, 600));

            // 只平移 (+40, 0)
            AssertPoints(host.Canvas.Strokes[0].StylusPoints,
                new Point(220, 60), new Point(360, 150));
        });
    }

    /// <summary>全部触点都在选区外：双指并拢按一般手势迁入双指缩放，选型保留</summary>
    [Fact]
    public void SelectMode_AllFingersOutside_TwoFingersEnterPanZoom( )
    {
        StaTest.Run(( ) =>
        {
            using var host = CreateSelectHost(PinchStrokePoints);

            var a = host.Device( );
            var b = host.Device( );
            var outside = new Point(600, 600);

            a.Down(host.Target, outside);
            Assert.Equal(TouchState.Selection, host.Canvas.State);

            b.Down(host.Target, TestPoints.CloseTo(host, outside));
            Assert.Equal(TouchState.PanZoom, host.Canvas.State);

            a.Up(host.Target, outside);
            b.Up(host.Target, TestPoints.CloseTo(host, outside));
            Assert.Equal(TouchState.Idle, host.Canvas.State);
            Assert.NotNull(host.Canvas.GetSelectionScreenBounds(host.Canvas));
        });
    }

    /// <summary>拖动中重置输入（换页、窗口失活）：位移结算为一步撤销，撤销能回到原位</summary>
    [Fact]
    public void SelectMode_DragThenReset_CommitsAsUndoStep( )
    {
        StaTest.Run(( ) =>
        {
            using var host = CreateSelectHost(PinchStrokePoints);

            var finger = host.Device( );
            finger.Down(host.Target, new Point(200, 100));
            finger.Move(host.Target, new Point(240, 100));

            host.Canvas.ResetTouchState( );

            Assert.Equal(TouchState.Idle, host.Canvas.State);
            Assert.True(host.Canvas.CanUndo);

            host.Canvas.Undo( );
            AssertPoints(host.Canvas.Strokes[0].StylusPoints, PinchStrokePoints);
        });
    }

    /// <summary>驱动指抬起后由仍在选区内的手指接手：按插入序的下一根在选区外时不被选中，接手瞬间不跳变</summary>
    [Fact]
    public void SelectMode_DriverLift_RebasesToInsideFinger( )
    {
        StaTest.Run(( ) =>
        {
            using var host = CreateSelectHost(PinchStrokePoints);

            var a = host.Device( );
            var outside = host.Device( );
            var c = host.Device( );

            a.Down(host.Target, new Point(200, 100));
            outside.Down(host.Target, new Point(600, 600));
            c.Down(host.Target, new Point(300, 100));
            Assert.Equal(TouchState.Selection, host.Canvas.State);

            a.Up(host.Target, new Point(200, 100));
            c.Move(host.Target, new Point(340, 100));
            c.Up(host.Target, new Point(340, 100));
            outside.Up(host.Target, new Point(600, 600));

            AssertPoints(host.Canvas.Strokes[0].StylusPoints,
                new Point(220, 96), new Point(240, 100), new Point(340, 100), new Point(360, 104));
        });
    }

    /// <summary>选区手势中全部触点都落在选区外（旋转手柄在包围盒上方）：附加并拢手指按一般手势迁入平移评估</summary>
    [Fact]
    public void SelectMode_AllFingersOutsideSelection_EntersEvalPan( )
    {
        StaTest.Run(( ) =>
        {
            using var host = CreateSelectHost(PinchStrokePoints);

            // 旋转手柄悬于选框正上方，触点在选框外
            var box = host.Canvas.SelectionBounds;
            var handle = SelectionVisual.RotateHandleCenter(box, host.Canvas.ViewportContent, host.Canvas.CurrentScale);

            var a = host.Device( );
            a.Down(host.Target, handle);
            Assert.Equal(TouchState.Selection, host.Canvas.State);

            var bPoint = TestPoints.CloseTo(host, handle);
            var cPoint = TestPoints.CloseTo(host, bPoint);
            var b = host.Device( );
            var c = host.Device( );
            b.Down(host.Target, bPoint);
            Assert.Equal(TouchState.Selection, host.Canvas.State);
            c.Down(host.Target, cPoint);
            Assert.Equal(TouchState.EvalPan, host.Canvas.State);

            a.Up(host.Target, handle);
            b.Up(host.Target, bPoint);
            c.Up(host.Target, cPoint);
            Assert.NotNull(host.Canvas.GetSelectionScreenBounds(host.Canvas));
        });
      }
}

