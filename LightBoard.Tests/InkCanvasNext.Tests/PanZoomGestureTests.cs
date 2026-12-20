using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Ink;
using System.Windows.Input;
using System.Windows.Media;

using static InkCanvasNext.Tests.SelectionTestHelpers;

// 对应：LightBoard/InkCanvasNext/Gestures.cs
namespace InkCanvasNext.Tests;

/// <summary>双指平移缩放的可用性</summary>
public class PanZoomGestureTests
{
    // PanZoom 手势可用性

    [Fact]
    public void PanZoom_TwoFingers_SymmetricPinchChangesScale( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );

            var spacing = TestPoints.PinchSpacing(host);
            var baseB = new Point(P1.X + spacing, P1.Y);

            var a = host.Device( );
            var b = host.Device( );
            a.Down(host.Target, P1);           // (100, 100)
            b.Down(host.Target, baseB);
            Assert.True(SessionAssert.ViewTransform(host.Canvas));
            Assert.Equal(1.0, host.Canvas.CurrentScale);

            // 两指围绕初始中点对称张开，中点位移为 0，不触发位移锁死
            a.Move(host.Target, new Point(P1.X - 20, P1.Y - 20));
            b.Move(host.Target, new Point(baseB.X + 20, baseB.Y + 20));
            Assert.True(SessionAssert.ViewTransform(host.Canvas));
            Assert.True(host.Canvas.CurrentScale > 1.0, "对称张开应放大画布");
        });
    }

    [Fact]
    public void PanZoom_TranslateBeyondThreshold_LocksZoom( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );

            // 逐指上报时中间帧只有一指到位：中间帧中点位移低于平移锁死阈值，末帧才触发锁死
            var displace = host.Canvas.options.PanZoomDisplaceThreshold;
            var dy = displace * 1.05 + 1;
            var spacing = TestPoints.PinchSpacing(host);
            var baseA = P1;
            var baseB = new Point(P1.X + spacing, P1.Y);

            var a = host.Device( );
            var b = host.Device( );
            a.Down(host.Target, baseA);
            b.Down(host.Target, baseB);
            Assert.True(SessionAssert.ViewTransform(host.Canvas));
            Assert.Equal(1.0, host.Canvas.CurrentScale);

            // 两指同向上移超过平移锁死阈值：视为纯平移，缩放锁死
            a.Move(host.Target, new Point(baseA.X, baseA.Y - dy));
            b.Move(host.Target, new Point(baseB.X, baseB.Y - dy));
            var frozen = host.Canvas.CurrentScale;
            Assert.True(frozen > 1.0, "中间帧应产生缩放");

            // 大幅张开（远超初始间距）仍不更新缩放
            var spread = TestPoints.Spacing(host);
            a.Move(host.Target, new Point(baseA.X - spread, baseA.Y - dy));
            b.Move(host.Target, new Point(baseB.X + spread, baseB.Y - dy));
            Assert.Equal(frozen, host.Canvas.CurrentScale);
        });
    }

    [Fact]
    public void PanZoom_FingersBelowMinDistance_LocksZoom( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );

            var spacing = TestPoints.PinchSpacing(host);
            var pinch = host.Canvas.options.PinchLockDistance;
            var baseA = P1;
            var baseB = new Point(P1.X + spacing, P1.Y);

            var a = host.Device( );
            var b = host.Device( );
            a.Down(host.Target, baseA);
            b.Down(host.Target, baseB);
            Assert.True(SessionAssert.ViewTransform(host.Canvas));
            Assert.Equal(1.0, host.Canvas.CurrentScale);

            // 收拢一帧：间距降至初始与锁死阈值之间，且中点位移低于平移锁死阈值 → 先产生缩放
            var midSpacing = (spacing + pinch) / 2;
            a.Move(host.Target, new Point(baseA.X + spacing - midSpacing, baseA.Y));
            Assert.NotEqual(1.0, host.Canvas.CurrentScale);

            // 间距降到锁死阈值以下 → 距离锁死
            b.Move(host.Target, new Point(baseA.X + pinch / 4, baseA.Y));
            var frozen = host.Canvas.CurrentScale;

            // 大幅张开仍不更新缩放
            var spread = TestPoints.Spacing(host);
            a.Move(host.Target, new Point(baseA.X - spread, baseA.Y));
            b.Move(host.Target, new Point(baseA.X + pinch / 4 + spread, baseA.Y));
            Assert.Equal(frozen, host.Canvas.CurrentScale);
        });
    }

    /// <summary>关闭平滑曲线后按指距比例线性缩放：越过死区的微小张合立即产生对应缩放</summary>
    [Fact]
    public void PanZoom_SmoothZoomOff_FollowsSpanRatioLinearly( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost(options: new( ) { SmoothZoom = false });

            var spacing = TestPoints.PinchSpacing(host);
            var baseA = P1;
            var baseB = new Point(P1.X + spacing, P1.Y);

            var a = host.Device( );
            var b = host.Device( );
            a.Down(host.Target, baseA);
            b.Down(host.Target, baseB);
            Assert.True(SessionAssert.ViewTransform(host.Canvas));

            // 对称张开：中点不动不触发平移锁死，缩放等于末帧指距与基线之比
            a.Move(host.Target, new Point(baseA.X - 5, baseA.Y));
            b.Move(host.Target, new Point(baseB.X + 5, baseB.Y));

            Assert.Equal((spacing + 10) / spacing, host.Canvas.CurrentScale, 3);
        });
    }

    /// <summary>缩放倍数偏离起点超过阈值后，中点位移不触发缩放锁定</summary>
    [Fact]
    public void PanZoom_ZoomChangedBeyondThreshold_DisplaceDoesNotLock( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost(options: new( ) { SmoothZoom = false });

            var spacing = TestPoints.PinchSpacing(host);
            var baseA = P1;
            var baseB = new Point(P1.X + spacing, P1.Y);
            var a = host.Device( );
            var b = host.Device( );
            a.Down(host.Target, baseA);
            b.Down(host.Target, baseB);

            // 先张开一倍，缩放倍数偏离起点，再共同上移超过中点位移阈值
            b.Move(host.Target, new Point(baseB.X + spacing, baseB.Y));
            Assert.Equal(2, host.Canvas.CurrentScale, 6);

            var dy = host.Canvas.options.PanZoomDisplaceThreshold * 1.05 + 1;
            a.Move(host.Target, new Point(baseA.X, baseA.Y - dy));
            b.Move(host.Target, new Point(baseB.X + spacing, baseB.Y - dy));

            Assert.True(SessionAssert.ViewTransform(host.Canvas));
            Assert.Equal(2, host.Canvas.CurrentScale, 6);

            b.Move(host.Target, new Point(baseB.X + 2 * spacing, baseB.Y - dy));
            Assert.Equal(3, host.Canvas.CurrentScale, 6);
        });
    }

    /// <summary>缩放倍数偏离未超过阈值时，中点位移仍触发缩放锁定</summary>
    [Fact]
    public void PanZoom_ZoomChangeWithinThreshold_DisplaceLocks( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost(options: new( ) { SmoothZoom = false, TouchSpacingThreshold = 1000 });

            const double spacing = 500;
            var baseA = P1;
            var baseB = new Point(P1.X + spacing, P1.Y);
            var a = host.Device( );
            var b = host.Device( );
            a.Down(host.Target, baseA);
            b.Down(host.Target, baseB);

            var step = host.Canvas.options.PanZoomDisplaceThreshold * 1.1;
            a.Move(host.Target, new Point(baseA.X - step, baseA.Y));
            b.Move(host.Target, new Point(baseB.X - step, baseB.Y));

            var frozen = host.Canvas.CurrentScale;
            Assert.NotEqual(1.0, frozen);

            b.Move(host.Target, new Point(baseB.X + 100 - step, baseB.Y));
            Assert.Equal(frozen, host.Canvas.CurrentScale);
        });
    }

    /// <summary>缩放倍数偏离起点后，指距过近仍触发缩放锁定</summary>
    [Fact]
    public void PanZoom_ZoomChanged_DistanceBelowMinStillLocks( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost(options: new( ) { SmoothZoom = false });

            var spacing = TestPoints.PinchSpacing(host);
            var baseA = P1;
            var baseB = new Point(P1.X + spacing, P1.Y);
            var a = host.Device( );
            var b = host.Device( );
            a.Down(host.Target, baseA);
            b.Down(host.Target, baseB);

            b.Move(host.Target, new Point(baseB.X + spacing, baseB.Y));
            Assert.Equal(2, host.Canvas.CurrentScale, 6);

            a.Move(host.Target, new Point(baseA.X + 8, baseA.Y));
            b.Move(host.Target, new Point(baseA.X + 23, baseB.Y));

            var frozen = host.Canvas.CurrentScale;
            Assert.True(SessionAssert.ViewTransform(host.Canvas));

            a.Move(host.Target, new Point(baseA.X, baseA.Y));
            Assert.Equal(frozen, host.Canvas.CurrentScale);
        });
    }
}

