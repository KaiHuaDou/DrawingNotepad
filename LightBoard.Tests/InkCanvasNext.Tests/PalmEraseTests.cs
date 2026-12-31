using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Ink;
using System.Windows.Input;
using System.Windows.Media;

// 对应：LightBoard/InkCanvasNext/PalmErase.cs
namespace InkCanvasNext.Tests;

/// <summary>
/// 手掌面积通道：尺寸分流、笔迹提交、包络与直径
/// </summary>
public class PalmEraseTests
{
    private static readonly Point P1 = new(160, 300);
    private static readonly Point P2 = new(420, 360);
    private static readonly Size Palm = new(320, 220);
    private static readonly Size Finger = new(45, 60);

    [Fact]
    public void PalmDown_EntersEraser( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            var palm = host.Device( );

            palm.Down(host.Target, P1, Palm);

            Assert.True(SessionAssert.PalmErase(host.Canvas));
            Assert.True(host.Canvas.EraserActive);
        });
    }

    [Fact]
    public void FingerDown_StaysEvalDraw( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            var finger = host.Device( );

            finger.Down(host.Target, P1, Finger);

            Assert.True(SessionAssert.Pending(host.Canvas));
        });
    }

    [Fact]
    public void PalmAtThreshold_DoesNotErase( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            var palm = host.Device( );

            palm.Down(host.Target, P1, new Size(150, 100));

            Assert.True(SessionAssert.Pending(host.Canvas));
        });
    }

    [Fact]
    public void PalmAboveThreshold_Erases( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            var palm = host.Device( );

            palm.Down(host.Target, P1, new Size(151, 101));

            Assert.True(SessionAssert.PalmErase(host.Canvas));
        });
    }

    [Fact]
    public void PalmErase_BlankArea_NoHistoryEntry( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            var palm = host.Device( );

            palm.Down(host.Target, P1, Palm);
            Assert.True(SessionAssert.PalmErase(host.Canvas));

            palm.Up(host.Target, P1);

            Assert.True(SessionAssert.Idle(host.Canvas));
            Assert.False(host.Canvas.CanUndo);
            Assert.Equal(0, host.Canvas.Position);
        });
    }

    [Fact]
    public void ContactSizeOneByOne_DoesNotErase( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            host.Device( ).Down(host.Target, P1, new Size(1, 1));

            Assert.True(SessionAssert.Pending(host.Canvas));
        });
    }

    [Fact]
    public void ContactSizeOneByOne_StaysFingerBesidePalm( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            host.Device( ).Down(host.Target, P1, Palm);
            host.Device( ).Down(host.Target, new Point(P1.X + 10, P1.Y), new Size(1, 1));

            Assert.Equal(2, host.Canvas.ActiveTouchCount);
        });
    }

    [Fact]
    public void PalmThenFinger_KeepsEraser( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            host.Device( ).Down(host.Target, P1, Palm);
            host.Device( ).Down(host.Target, P2, Finger);

            Assert.True(SessionAssert.PalmErase(host.Canvas));
            Assert.Equal(2, host.Canvas.ActiveTouchCount);
        });
    }

    [Fact]
    public void FingerThenPalm_EntersEraser( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            host.Device( ).Down(host.Target, P1, Finger);
            host.Device( ).Down(host.Target, P2, Palm);

            Assert.True(SessionAssert.PalmErase(host.Canvas));
        });
    }

    [Fact]
    public void ThreeFragments_EnterEraser( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            var size = new Size(150, 150);

            host.Device( ).Down(host.Target, P1, size);
            host.Device( ).Down(host.Target, new Point(P1.X + 80, P1.Y), size);
            host.Device( ).Down(host.Target, new Point(P1.X + 40, P1.Y + 100), size);

            Assert.True(SessionAssert.PalmErase(host.Canvas));
            Assert.Equal(3, host.Canvas.ActiveTouchCount);
        });
    }

    [Fact]
    public void PalmUpWithFarFingerRemaining_KeepsFingerSession( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            var palm = host.Device( );
            var finger = host.Device( );
            var far = new Point(P1.X + 600, P1.Y);
            palm.Down(host.Target, P1, Palm);
            finger.Down(host.Target, far, Finger);

            palm.Up(host.Target, P1);

            var sessions = host.Canvas.CaptureDebugSnapshot( ).Sessions;
            Assert.DoesNotContain(sessions, s => s.Position.IsPalmErase);
            var remaining = Assert.Single(sessions);
            Assert.Equal(BehaviorKind.Primary, remaining.Position.Kind);
            Assert.Equal(SessionPhase.Pending, remaining.Position.Phase);
            Assert.False(host.Canvas.EraserActive);

            finger.Up(host.Target, far);
            Assert.True(SessionAssert.Idle(host.Canvas));
        });
    }

    [Fact]
    public void PalmUp_ReturnsIdle( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            var palm = host.Device( );
            palm.Down(host.Target, P1, Palm);

            palm.Up(host.Target, P1);

            Assert.True(SessionAssert.Idle(host.Canvas));
        });
    }

    [Fact]
    public void EraseAreaPalm_UsesAreaDiameter( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            host.Mode = InkCanvasNextMode.EraseArea;
            var palm = host.Device( );

            palm.Down(host.Target, P1, new Size(320, 240));

            Assert.True(SessionAssert.PalmErase(host.Canvas));
            Assert.True(host.Canvas.Eraser.Diameter >= EraserParameters.DiameterDefault);
        });
    }

    [Fact]
    public void SecondPalm_RestartsAdjustWindow( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            var palm = host.Device( );
            var finger = host.Device( );
            var far = new Point(P1.X + 600, P1.Y);
            palm.Down(host.Target, P1, Palm);
            finger.Down(host.Target, far, Finger);

            var firstWidth = host.Canvas.Eraser.Diameter;

            palm.Up(host.Target, P1);
            Assert.Single(host.Canvas.CaptureDebugSnapshot( ).Sessions, s => s.Position.Kind == BehaviorKind.Primary);

            var second = new Size(700, 500);
            host.Device( ).Down(host.Target, new Point(900, 300), second);

            var sessions = host.Canvas.CaptureDebugSnapshot( ).Sessions;
            var newest = sessions[^1];
            Assert.True(newest.Position.IsPalmErase);
            Assert.True(newest.Eraser is { Diameter: var diameter } && diameter > firstWidth);
        });
    }

    [Fact]
    public void PalmDuringDraw_ErasesAfterFingerLifts( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            var finger = host.Device( );
            finger.Down(host.Target, P1, Finger);
            finger.Move(host.Target, TestPoints.BeyondDisplacement(host, P1), Finger);
            Assert.True(SessionAssert.Draw(host.Canvas));

            var palm = host.Device( );
            palm.Down(host.Target, P2, Palm);
            // 掌擦另开会话，原主操作继续自绘
            Assert.True(SessionAssert.Draw(host.Canvas));

            finger.Up(host.Target, TestPoints.BeyondDisplacement(host, P1));

            Assert.True(SessionAssert.PalmErase(host.Canvas));
            Assert.True(host.Canvas.EraserActive);
        });
    }

    [Fact]
    public void PalmInsideSelection_DoesNotErase( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            host.Mode = InkCanvasNextMode.Select;
            host.Canvas.Strokes.Add(ShortStroke( ));
            Lasso(host, new Point(150, 100), new Point(300, 400));
            Assert.True(host.Canvas.HasSelection);

            host.Device( ).Down(host.Target, new Point(225, 250), Finger);
            Assert.True(SessionAssert.Selection(host.Canvas));

            host.Device( ).Down(host.Target, new Point(225, 250), Palm);

            Assert.True(SessionAssert.Selection(host.Canvas));
            Assert.False(host.Canvas.EraserActive);
        });
    }

    [Fact]
    public void TwoDistantPalms_UseNewestCluster( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            host.Device( ).Down(host.Target, P1, Palm);
            var firstWidth = host.Canvas.Eraser.Diameter;

            var second = new Point(900, 300);
            host.Device( ).Down(host.Target, second, new Size(700, 500));

            var eraser = host.Canvas.Eraser;
            var sessions = host.Canvas.CaptureDebugSnapshot( ).Sessions;
            var newest = sessions[^1];
            Assert.True(newest.Position.IsPalmErase);
            Assert.True(newest.Eraser is { Diameter: var diameter } && diameter > firstWidth);
        });
    }

    [Fact]
    public void TwoDistantPalms_DoNotEraseBetweenThem( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost(options: new( )
            {
                Eraser = new( ) { PalmSizeAdjustDuration = 0 }
            });
            var second = new Point(900, P1.Y);
            var bridge = BetweenPalms(host, P1, second);
            host.Canvas.Strokes.Add(bridge);

            host.Device( ).Down(host.Target, P1, Palm);
            host.Device( ).Down(host.Target, second, Palm);

            Assert.Contains(bridge, host.Canvas.Strokes);
        });
    }

    [Fact]
    public void LiftingSeedPalm_DoesNotEraseBetweenPalms( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost(options: new( )
            {
                Eraser = new( ) { PalmSizeAdjustDuration = 0 }
            });
            var second = new Point(900, P1.Y);
            var bridge = BetweenPalms(host, P1, second);
            host.Canvas.Strokes.Add(bridge);

            host.Device( ).Down(host.Target, P1, Palm);
            var seed = host.Device( );
            seed.Down(host.Target, second, Palm);
            seed.Up(host.Target, second);

            Assert.True(host.Canvas.EraserActive);
            Assert.Contains(bridge, host.Canvas.Strokes);
        });
    }

    [Theory]
    [InlineData(150.0, 120.0)]
    [InlineData(300.0, 100.0)]
    public void SingleContactBelowLongShortSideThreshold_DoesNotErase(double width, double height)
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            host.Device( ).Down(host.Target, P1, new Size(width, height));

            Assert.True(SessionAssert.Pending(host.Canvas));
        });
    }

    [Fact]
    public void PalmDown_ErasesStrokeUnderPalm( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            var center = host.Canvas.TranslatePoint(P1, host.Target);
            var stroke = HorizontalLine(center.Y, center.X);
            host.Canvas.Strokes.Add(stroke);

            var palm = host.Device( );
            palm.Down(host.Target, P1, Palm);
            palm.Move(host.Target, new Point(P1.X + 10, P1.Y), Palm);

            Assert.DoesNotContain(stroke, host.Canvas.Strokes);
        });
    }

    [Fact]
    public void FiveFingerEraser_PalmJoins_DoesNotEraseAtOrigin( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            var originStroke = HorizontalLine(0, 0);
            host.Canvas.Strokes.Add(originStroke);

            // 与原点保持距离，避免五指通道自身的包络覆盖原点笔画
            var start = new Point(700, 600);
            var cluster = TestPoints.CloseCluster(host, start, 5);
            var fingers = cluster.Select(_ => host.Device( )).ToArray( );
            for (var i = 0; i < fingers.Length; i++)
            {
                fingers[i].Down(host.Target, cluster[i]);
            }

            Assert.True(SessionAssert.PalmErase(host.Canvas));

            var palmPoint = new Point(900, 200);
            var palm = host.Device( );
            palm.Down(host.Target, palmPoint, Palm);

            for (var i = 0; i < fingers.Length; i++)
            {
                fingers[i].Up(host.Target, cluster[i]);
            }

            palm.Move(host.Target, new Point(palmPoint.X + 10, palmPoint.Y), Palm);

            Assert.True(SessionAssert.PalmErase(host.Canvas));
            Assert.Contains(originStroke, host.Canvas.Strokes);
        });
    }

    [Fact]
    public void PalmDiameter_IgnoresContactHeight( )
    {
        StaTest.Run(( ) =>
        {
            using var shortHost = new TouchHost( );
            using var tallHost = new TouchHost( );
            var shortPalm = shortHost.Device( );
            var tallPalm = tallHost.Device( );

            shortPalm.Down(shortHost.Target, P1, new Size(200, 101));
            tallPalm.Down(tallHost.Target, P1, new Size(200, 1000));

            Assert.Equal(shortHost.Canvas.Eraser.Diameter, tallHost.Canvas.Eraser.Diameter, 0.5);
            Assert.True(shortHost.Canvas.Eraser.Diameter >= shortHost.Canvas.options.Eraser.PalmMinDiameter);
        });
    }

    [Fact]
    public void PalmDiameter_FreezesAfterAdjustWindow( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost(options: new( )
            {
                Eraser = new( ) { PalmSizeAdjustDuration = 0 }
            });
            var palm = host.Device( );

            palm.Down(host.Target, P1, new Size(320, 240));
            var first = host.Canvas.Eraser.Diameter;

            palm.Move(host.Target, P1, new Size(700, 500));

            Assert.Equal(first, host.Canvas.Eraser.Diameter, 0.5);
        });
    }

    [Fact]
    public void SelectionPalmOutside_EntersEraser( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            host.Mode = InkCanvasNextMode.Select;
            host.Device( ).Down(host.Target, P1, Finger);
            Assert.True(SessionAssert.Selection(host.Canvas));

            host.Device( ).Down(host.Target, P2, Palm);

            Assert.True(SessionAssert.PalmErase(host.Canvas));
        });
    }

    [Fact]
    public void ReadOnlyPalm_DoesNotErase( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            host.Canvas.IsReadOnly = true;
            var palm = host.Device( );

            palm.Down(host.Target, P1, Palm);

            Assert.True(SessionAssert.Pending(host.Canvas));
            Assert.False(host.Canvas.EraserActive);
        });
    }

    [Fact]
    public void TwoPalmErases_ProduceTwoEraseBatches( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            var erases = 0;
            host.Canvas.OperationCompleted += (_, e) =>
            {
                if (e.Operation == InkCanvasOperation.Erase)
                {
                    erases++;
                }
            };

            host.Canvas.Strokes.Add(HorizontalLine(P1.Y, P1.X));

            var first = host.Device( );
            first.Down(host.Target, P1, Palm);
            first.Up(host.Target, P1);

            host.Canvas.Strokes.Add(HorizontalLine(P2.Y, P2.X));
            var second = host.Device( );
            second.Down(host.Target, P2, Palm);
            second.Up(host.Target, P2);

            Assert.Equal(2, erases);
        });
    }

    /// <summary>
    /// 两只手掌内容坐标之间的一条横线：两端远离两个擦除中心，只可能被中心跳变的扫掠擦到
    /// </summary>
    private static Stroke BetweenPalms(TouchHost host, Point firstViewport, Point secondViewport)
    {
        var first = host.Canvas.TranslatePoint(firstViewport, host.Target);
        var second = host.Canvas.TranslatePoint(secondViewport, host.Target);
        return HorizontalLine(first.Y, (first.X + second.X) / 2);
    }

    private static Stroke HorizontalLine(double y, double centerX)
    {
        const double reach = 200;
        var points = new StylusPointCollection( );
        for (var x = centerX - reach; x <= centerX + reach; x += 20)
        {
            points.Add(new StylusPoint(x, y, 0.5f));
        }

        return new Stroke(points, new DrawingAttributes { Color = Colors.Black, Width = 3, Height = 3 });
    }

    private static Stroke ShortStroke( )
    {
        return new Stroke(
            [new StylusPoint(200, 200), new StylusPoint(250, 300)],
            new DrawingAttributes { Color = Colors.Black, Width = 3, Height = 3 });
    }

    private static void Lasso(TouchHost host, Point topLeft, Point bottomRight)
    {
        var finger = host.Device( );
        finger.Down(host.Target, topLeft);
        finger.Move(host.Target, new Point(bottomRight.X, topLeft.Y));
        finger.Move(host.Target, new Point(bottomRight.X, bottomRight.Y));
        finger.Move(host.Target, new Point(topLeft.X, bottomRight.Y));
        finger.Move(host.Target, topLeft);
        finger.Up(host.Target, topLeft);
    }
}
