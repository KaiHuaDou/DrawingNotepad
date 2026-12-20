using System.Windows;

namespace InkCanvasNext.Tests;

/// <summary>
/// 橡皮反馈圆上的剩余次数：随反馈圆显隐，null 或空串只显示圆
/// </summary>
public class EraserLabelTests
{
    private static readonly Point Start = new(160, 300);

    [Fact]
    public void Label_ShowsWithFeedback( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            host.Canvas.DrawingAttributes = host.Canvas.DrawingAttributes with { Mode = InkCanvasNextMode.EraseArea };
            host.Canvas.EraserLabel = "3";

            var finger = host.Device( );
            finger.Down(host.Target, Start);

            Assert.True(host.Canvas.Eraser.FeedbackVisible);
            Assert.True(host.Canvas.Eraser.FeedbackLabelVisible);
            Assert.Equal("3", host.Canvas.Eraser.Label);

            finger.Up(host.Target, Start);

            Assert.False(host.Canvas.Eraser.FeedbackVisible);
            Assert.False(host.Canvas.Eraser.FeedbackLabelVisible);
        });
    }

    [Fact]
    public void NoLabel_FeedbackOnly( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            host.Canvas.DrawingAttributes = host.Canvas.DrawingAttributes with { Mode = InkCanvasNextMode.EraseArea };

            var finger = host.Device( );
            finger.Down(host.Target, Start);

            Assert.True(host.Canvas.Eraser.FeedbackVisible);
            Assert.False(host.Canvas.Eraser.FeedbackLabelVisible);

            finger.Up(host.Target, Start);
        });
    }

    [Fact]
    public void LabelCleared_HidesWhileFeedbackStays( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            host.Canvas.DrawingAttributes = host.Canvas.DrawingAttributes with { Mode = InkCanvasNextMode.EraseArea };
            host.Canvas.EraserLabel = "2";

            var finger = host.Device( );
            finger.Down(host.Target, Start);
            Assert.True(host.Canvas.Eraser.FeedbackLabelVisible);

            host.Canvas.EraserLabel = null;

            Assert.False(host.Canvas.Eraser.FeedbackLabelVisible);
            Assert.True(host.Canvas.Eraser.FeedbackVisible);

            finger.Up(host.Target, Start);
        });
    }
}
