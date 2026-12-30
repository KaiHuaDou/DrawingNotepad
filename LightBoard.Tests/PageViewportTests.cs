// 对应：LightBoard/Canvas/Page.Viewport.cs 与 Page 上的视图属性。
using System.Windows;

using InkCanvasNext;

using LightBoard.Tests.Toolbar;

namespace LightBoard.Tests;

/// <summary>缩略图视口框的几何与通知</summary>
public class PageViewportTests
{
    [Fact]
    public void ViewportRect_KnownFit_MapsViewportIntoBitmap( )
    {
        UiThread.Run(( ) =>
        {
            var page = CreatePage(new PreviewFit(0.15, 6, 0), scale: 0.5, offsetX: 100, offsetY: 50);

            AssertRect(page.ViewportRect, 36, 15, 240, StrokeCollectionExtension.PreviewHeight - 15);
        });
    }

    [Fact]
    public void ViewportRect_ContentOutsideBitmap_ClipsToVisiblePart( )
    {
        UiThread.Run(( ) =>
        {
            var page = CreatePage(
                new PreviewFit(1, -50, -20), scale: 1, offsetX: 0, offsetY: 0, viewport: new Size(200, 200));

            AssertRect(page.ViewportRect, 0, 0, 150, StrokeCollectionExtension.PreviewHeight);
        });
    }

    [Fact]
    public void ViewportRect_NoFit_IsEmpty( )
    {
        UiThread.Run(( ) =>
        {
            var page = new Page { ViewportSize = new Size(800, 600) };

            Assert.True(page.ViewportRect.IsEmpty);
            Assert.False(page.HasViewportRect);
            Assert.Equal(0, page.ViewportLeft);
            Assert.Equal(0, page.ViewportWidth);
        });
    }

    [Fact]
    public void ViewportRect_ZeroViewport_IsEmpty( )
    {
        UiThread.Run(( ) =>
        {
            var page = CreatePage(
                new PreviewFit(0.15, 6, 0), scale: 1, offsetX: 0, offsetY: 0, viewport: new Size(0, 0));

            Assert.True(page.ViewportRect.IsEmpty);
        });
    }

    [Fact]
    public void ViewportRect_ZeroScale_IsEmpty( )
    {
        UiThread.Run(( ) =>
        {
            var page = CreatePage(new PreviewFit(0.15, 6, 0), scale: 0, offsetX: 0, offsetY: 0);

            Assert.True(page.ViewportRect.IsEmpty);
        });
    }

    [Fact]
    public void RebaseContent_KeepsViewportRect( )
    {
        UiThread.Run(( ) =>
        {
            var page = CreatePage(new PreviewFit(0.15, 6, 0), scale: 0.5, offsetX: 100, offsetY: 50);
            var before = page.ViewportRect;

            page.RebaseContent(new Vector(40, 20), page.Scale);

            // 内容坐标整体平移后，同一个物理位置仍映射到缩略图的同一处
            AssertRect(page.ViewportRect, before.X, before.Y, before.Width, before.Height);
            Assert.Equal(120, page.OffsetX, 6);
            Assert.Equal(60, page.OffsetY, 6);
        });
    }

    [Fact]
    public void HasViewportRect_FrameCoversThumbnail_IsFalse( )
    {
        UiThread.Run(( ) =>
        {
            // 视口远大于内容边界：框裁成整张缩略图，不画框
            var page = CreatePage(
                new PreviewFit(0.15, 0, 0), scale: 1, offsetX: 0, offsetY: 0, viewport: new Size(4000, 3000));

            Assert.False(page.HasViewportRect);
            Assert.Equal(StrokeCollectionExtension.PreviewWidth, page.ViewportWidth, 6);
            Assert.Equal(StrokeCollectionExtension.PreviewHeight, page.ViewportHeight, 6);
        });
    }

    [Fact]
    public void HasViewportRect_FrameSmallerThanThumbnail_IsTrue( )
    {
        UiThread.Run(( ) =>
        {
            var page = CreatePage(
                new PreviewFit(0.15, 6, 0), scale: 1, offsetX: 0, offsetY: 0, viewport: new Size(1200, 800));

            Assert.True(page.HasViewportRect);
            Assert.True(page.ViewportWidth < StrokeCollectionExtension.PreviewWidth);
        });
    }

    [Fact]
    public void Preview_NewFit_ChangesViewportRect( )
    {
        UiThread.Run(( ) =>
        {
            var page = CreatePage(new PreviewFit(0.15, 6, 0), scale: 0.5, offsetX: 100, offsetY: 50);
            var before = page.ViewportRect;

            page.Preview = page.Preview with { Fit = new PreviewFit(0.1, 0, 0) };

            Assert.NotEqual(before, page.ViewportRect);
        });
    }

    [Fact]
    public void Scale_SameValue_DoesNotNotify( )
    {
        UiThread.Run(( ) =>
        {
            var page = CreatePage(new PreviewFit(0.15, 6, 0), scale: 0.5, offsetX: 100, offsetY: 50);
            var raised = 0;
            page.PropertyChanged += (_, e) =>
            {
                if (e.PropertyName == nameof(Page.ViewportRect))
                {
                    raised++;
                }
            };

            page.Scale = page.Scale;
            Assert.Equal(0, raised);

            page.Scale = 0.25;
            Assert.Equal(1, raised);
        });
    }

    [Fact]
    public void ClampViewportToPreview_WithinContent_KeepsOffset( )
    {
        var fit = new PreviewFit(0.15, 0, 0);
        var view = new View(1, 500, 300);

        var clamped = Page.ClampViewportToPreview(view, fit, new Size(100, 50));

        Assert.Equal(view, clamped);
    }

    [Fact]
    public void ClampViewportToPreview_BeyondContent_ClampsToEdges( )
    {
        var fit = new PreviewFit(0.15, 0, 0);
        var view = new View(1, -100, 2000);

        var clamped = Page.ClampViewportToPreview(view, fit, new Size(100, 50));

        Assert.Equal(0, clamped.OffsetX, 6);
        Assert.Equal(StrokeCollectionExtension.PreviewHeight / 0.15 - 50, clamped.OffsetY, 6);
    }

    [Fact]
    public void ClampViewportToPreview_NonzeroFitOffset_AccountsForOffset( )
    {
        var fit = new PreviewFit(1, -50, -20);

        var clamped = Page.ClampViewportToPreview(new View(1, 0, 0), fit, new Size(200, 100));

        Assert.Equal(50, clamped.OffsetX, 6);
        Assert.Equal(20, clamped.OffsetY, 6);
    }

    [Fact]
    public void ClampViewportToPreview_ViewportLargerThanContent_Centers( )
    {
        var fit = new PreviewFit(0.15, 0, 0);

        var clamped = Page.ClampViewportToPreview(new View(1, 0, 0), fit, new Size(4000, 3000));

        Assert.Equal((StrokeCollectionExtension.PreviewWidth / 0.15 - 4000) / 2.0, clamped.OffsetX, 6);
        Assert.Equal((StrokeCollectionExtension.PreviewHeight / 0.15 - 3000) / 2.0, clamped.OffsetY, 6);
    }

    [Fact]
    public void ClampViewportToPreview_InvalidFitScale_KeepsOffset( )
    {
        var view = new View(1, 400, 300);

        Assert.Equal(view, Page.ClampViewportToPreview(view, new PreviewFit(0, 0, 0), new Size(100, 50)));
    }

    private static Page CreatePage(
        PreviewFit fit,
        double scale,
        double offsetX,
        double offsetY,
        Size? viewport = null)
    {
        return new Page
        {
            Scale = scale,
            OffsetX = offsetX,
            OffsetY = offsetY,
            ViewportSize = viewport ?? new Size(800, 600),
            Preview = new PreviewResult(StrokeCollectionExtension.PreviewEmpty( ).Bitmap, fit),
        };
    }

    private static void AssertRect(Rect rect, double x, double y, double width, double height)
    {
        Assert.False(rect.IsEmpty);
        Assert.Equal(x, rect.X, 6);
        Assert.Equal(y, rect.Y, 6);
        Assert.Equal(width, rect.Width, 6);
        Assert.Equal(height, rect.Height, 6);
    }
}
