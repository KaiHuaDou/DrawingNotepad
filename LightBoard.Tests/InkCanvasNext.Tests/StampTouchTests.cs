using System.IO;
using System.Windows;
using System.Windows.Ink;

using LightBoard.Tests.Toolbar;

namespace InkCanvasNext.Tests;

/// <summary>
/// 盖章模式的手势路由：多指手势照常（MultiDraw 被排除、不出笔画），
/// 未升级为手势的单指序列在抬手位置落章，按下时不落章
/// 所有测试体在 STA 线程上执行（WPF 控件与触摸输入管线要求）
/// </summary>
public class StampTouchTests
{
    private static readonly Point P1 = new(100, 100);
    private static readonly Point End1 = new(500, 320);        // 第一指的结束点

    [Fact]
    public void SingleFingerTap_StampsAtLiftPoint( )
    {
        StaTest.Run(( ) =>
        {
            using var host = CreateStampHost( );

            var finger = host.Device( );
            finger.Down(host.Target, P1);
            finger.Up(host.Target, End1);

            Assert.Equal(2, host.Canvas.Strokes.Count);
            AssertStampCenter(host.Canvas.Strokes[1], End1);
            Assert.True(SessionAssert.Idle(host.Canvas));
        });
    }

    [Fact]
    public void PasteStamp_SingleFingerTap_StampsAtLiftPoint( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            IDataObject? previous;
            try
            {
                previous = Clipboard.GetDataObject( );
            }
            catch (System.Runtime.InteropServices.ExternalException e)
            {
                Assert.Skip($"剪贴板不可用：{e.Message}");
                return;
            }

            try
            {
                var source = new StrokeCollection { TestStrokes.MakeStroke( ) };
                using var stream = new MemoryStream( );
                source.Save(stream);
                Clipboard.SetDataObject(new DataObject(StrokeCollection.InkSerializedFormat, stream), true);

                host.Canvas.DrawingAttributes = host.Canvas.DrawingAttributes with { Stamp = StampAction.Paste };
                var finger = host.Device( );
                finger.Down(host.Target, P1);
                Assert.Empty(host.Canvas.Strokes);

                finger.Up(host.Target, End1);

                var stroke = Assert.Single(host.Canvas.Strokes);
                AssertStampCenter(stroke, End1);
                Assert.True(SessionAssert.Idle(host.Canvas));
            }
            finally
            {
                if (previous is null)
                {
                    Clipboard.Clear( );
                }
                else
                {
                    Clipboard.SetDataObject(previous, true);
                }
            }
        });
    }

    [Fact]
    public void CloneStamp_DuringPalmEraser_StampsAtLiftPoint( )
    {
        StaTest.Run(( ) =>
        {
            using var host = CreateStampHost( );
            var palm = host.Device( );
            palm.Down(host.Target, new Point(600, 600), new Size(320, 220));
            Assert.True(host.Canvas.EraserActive);

            var finger = host.Device( );
            var stampPoint = new Point(900, 500);
            finger.Down(host.Target, stampPoint);
            Assert.Single(host.Canvas.Strokes);

            finger.Up(host.Target, stampPoint);

            Assert.Equal(2, host.Canvas.Strokes.Count);
            AssertStampCenter(host.Canvas.Strokes[1], stampPoint);
        });
    }

    [Fact]
    public void SingleFingerDrag_StampsAtLiftPoint( )
    {
        StaTest.Run(( ) =>
        {
            using var host = CreateStampHost( );
            var finger = host.Device( );

            finger.Down(host.Target, P1);
            finger.Move(host.Target, TestPoints.BeyondDisplacement(host, P1));
            Assert.True(SessionAssert.Draw(host.Canvas));
            finger.Up(host.Target, End1);

            Assert.Equal(2, host.Canvas.Strokes.Count);
            AssertStampCenter(host.Canvas.Strokes[1], End1);
        });
    }

    [Fact]
    public void TwoFingerPinch_GestureWorksAndNoStamp( )
    {
        StaTest.Run(( ) =>
        {
            using var host = CreateStampHost( );
            var finger1 = host.Device( );
            var finger2 = host.Device( );

            finger1.Down(host.Target, P1);
            finger2.Down(host.Target, TestPoints.CloseTo(host, P1));
            Assert.True(SessionAssert.Pending(host.Canvas));

            finger1.Move(host.Target, new Point(120, 80));
            finger2.Move(host.Target, new Point(220, 160));
            Assert.True(SessionAssert.ViewTransform(host.Canvas));
            finger1.Up(host.Target, new Point(120, 80));
            finger2.Up(host.Target, new Point(220, 160));

            // 双指捏合缩放照常可用，全程不落章
            Assert.Single(host.Canvas.Strokes);
            Assert.True(SessionAssert.Idle(host.Canvas));
        });
    }

    [Fact]
    public void FarFingers_StayPending_NoStrokeAndNoStamp( )
    {
        StaTest.Run(( ) =>
        {
            using var host = CreateStampHost(new( ) { MultiDrawFromDrawOnly = false });
            var finger1 = host.Device( );
            var finger2 = host.Device( );
            var farPoint = TestPoints.FarFrom(host, P1);

            finger1.Down(host.Target, P1);
            finger2.Down(host.Target, farPoint);
            Assert.True(SessionAssert.Pending(host.Canvas));

            finger1.Move(host.Target, TestPoints.BeyondDisplacement(host, P1));
            finger2.Move(host.Target, new Point(farPoint.X, farPoint.Y + 500));
            Assert.True(SessionAssert.Pending(host.Canvas));
            finger1.Up(host.Target, End1);
            finger2.Up(host.Target, new Point(farPoint.X + 100, farPoint.Y + 600));

            Assert.Single(host.Canvas.Strokes);
            Assert.True(SessionAssert.Idle(host.Canvas));
        });
    }

    [Fact]
    public void StampExitDuringGesture_DisarmsStamp( )
    {
        StaTest.Run(( ) =>
        {
            using var host = CreateStampHost( );
            var finger = host.Device( );

            finger.Down(host.Target, P1);
            host.Canvas.DrawingAttributes = host.Canvas.DrawingAttributes with { Stamp = StampAction.None };
            finger.Up(host.Target, End1);

            // 序列中途退出盖章：抬手不落章
            Assert.Single(host.Canvas.Strokes);
            Assert.True(SessionAssert.Idle(host.Canvas));
        });
    }

    /// <summary>武装随手势解除、随下一单指序列重新武装：捏合手势不落章，其后的单击照常落章</summary>
    [Fact]
    public void PinchGesture_Disarms_NextTapRestamps( )
    {
        StaTest.Run(( ) =>
        {
            using var host = CreateStampHost( );

            var secondPoint = TestPoints.CloseTo(host, P1);
            var a = host.Device( );
            var b = host.Device( );
            a.Down(host.Target, P1);
            b.Down(host.Target, secondPoint);
            Assert.True(SessionAssert.Pending(host.Canvas));
            a.Move(host.Target, new Point(P1.X + 40, P1.Y + 20));
            b.Move(host.Target, new Point(secondPoint.X + 40, secondPoint.Y + 20));
            Assert.True(SessionAssert.ViewTransform(host.Canvas));

            a.Up(host.Target, new Point(P1.X + 40, P1.Y + 20));
            b.Up(host.Target, new Point(secondPoint.X + 40, secondPoint.Y + 20));
            Assert.True(SessionAssert.Idle(host.Canvas));
            Assert.Single(host.Canvas.Strokes);

            var finger = host.Device( );
            finger.Down(host.Target, End1);
            finger.Up(host.Target, TestPoints.BeyondDisplacement(host, P1));
            Assert.Equal(2, host.Canvas.Strokes.Count);
            AssertStampCenter(host.Canvas.Strokes[1], TestPoints.BeyondDisplacement(host, P1));
        });
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void TwoFingerTap_NoMove_StampsBoth(bool viewTransform)
    {
        StaTest.Run(( ) =>
        {
            using var host = CreateStampHost(new( ) { ViewTransformEnabled = viewTransform });
            var first = host.Device( );
            var second = host.Device( );
            var secondPoint = TestPoints.CloseTo(host, P1);
            first.Down(host.Target, P1);
            second.Down(host.Target, secondPoint);

            first.Up(host.Target, P1);
            second.Up(host.Target, secondPoint);

            Assert.Equal(3, host.Canvas.Strokes.Count);
            AssertStampCenter(host.Canvas.Strokes[1], P1);
            AssertStampCenter(host.Canvas.Strokes[2], secondPoint);
            Assert.True(SessionAssert.Idle(host.Canvas));
        });
    }

    [Fact]
    public void TwoFarFingersTap_NoMove_StampsBoth( )
    {
        StaTest.Run(( ) =>
        {
            using var host = CreateStampHost( );
            var first = host.Device( );
            var second = host.Device( );
            var farPoint = TestPoints.FarFrom(host, P1);
            first.Down(host.Target, P1);
            second.Down(host.Target, farPoint);

            first.Up(host.Target, P1);
            second.Up(host.Target, farPoint);

            Assert.Equal(3, host.Canvas.Strokes.Count);
            AssertStampCenter(host.Canvas.Strokes[1], P1);
            AssertStampCenter(host.Canvas.Strokes[2], farPoint);
            Assert.True(SessionAssert.Idle(host.Canvas));
        });
    }

    [Fact]
    public void ThreeFingerTap_NoMove_StampsAll( )
    {
        StaTest.Run(( ) =>
        {
            using var host = CreateStampHost( );
            var points = new[]
            {
                P1,
                TestPoints.CloseTo(host, P1),
                TestPoints.FarFrom(host, P1)
            };
            var devices = points.Select(_ => host.Device( )).ToArray( );
            for (var i = 0; i < devices.Length; i++)
            {
                devices[i].Down(host.Target, points[i]);
            }

            Assert.True(SessionAssert.Pending(host.Canvas));
            for (var i = 0; i < devices.Length; i++)
            {
                devices[i].Up(host.Target, points[i]);
            }

            Assert.Equal(1 + points.Length, host.Canvas.Strokes.Count);
            Assert.True(SessionAssert.Idle(host.Canvas));
        });
    }

    [Fact]
    public void TwoFarFingersTap_OneMoves_CancelsBothStamps( )
    {
        StaTest.Run(( ) =>
        {
            using var host = CreateStampHost( );
            var first = host.Device( );
            var second = host.Device( );
            var farPoint = TestPoints.FarFrom(host, P1);
            first.Down(host.Target, P1);
            second.Down(host.Target, farPoint);
            first.Move(host.Target, TestPoints.BeyondDisplacement(host, P1));

            first.Up(host.Target, TestPoints.BeyondDisplacement(host, P1));
            second.Up(host.Target, farPoint);

            Assert.Single(host.Canvas.Strokes);
            Assert.True(SessionAssert.Idle(host.Canvas));
        });
    }

    private static TouchHost CreateStampHost(InkCanvasNextOptions? options = null)
    {
        var host = new TouchHost(options: options);
        host.Canvas.Strokes.Add(TestStrokes.MakeStroke( ));
        TestSelection.ForceSelection(host.Canvas, host.Canvas.Strokes);
        host.Canvas.DrawingAttributes = host.Canvas.DrawingAttributes with { Stamp = StampAction.Clone };
        return host;
    }

    private static void AssertStampCenter(Stroke stroke, Point expected)
    {
        var bounds = stroke.GetBounds( );
        Assert.Equal(expected.X, bounds.Left + bounds.Width / 2, 6);
        Assert.Equal(expected.Y, bounds.Top + bounds.Height / 2, 6);
    }
}
