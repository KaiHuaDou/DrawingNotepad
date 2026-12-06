using System.ComponentModel;
using System.Windows;

using InkCanvasNext;

namespace LightBoard;

public partial class Page
{
    /// <summary>
    /// 主画布视口尺寸，视口 DIP；当前页随画布变化写入
    /// </summary>
    public Size ViewportSize
    {
        get;
        set
        {
            if (field == value)
            {
                return;
            }

            field = value;
            RaiseViewportChanged( );
        }
    }

    /// <summary>
    /// 视口在缩略图中的矩形，缩略图 DIP；缩略图没有内容边界或视口不可见时为空
    /// </summary>
    public Rect ViewportRect
    {
        get
        {
            if (Preview.Fit is not { } fit)
            {
                return Rect.Empty;
            }

            var content = new View(Scale, OffsetX, OffsetY).ContentRect(ViewportSize);
            if (content.IsEmpty)
            {
                return Rect.Empty;
            }

            var rect = Rect.Intersect(
                fit.ToPreview(content),
                new Rect(0, 0, StrokeCollectionExtension.PreviewWidth, StrokeCollectionExtension.PreviewHeight));

            // 相接时 Intersect 返回宽或高为 0 的矩形，不算 Empty
            return rect.IsEmpty || rect.Width <= 0 || rect.Height <= 0 ? Rect.Empty : rect;
        }
    }

    /// <summary>
    /// 视口框在缩略图中的位置与尺寸，缩略图 DIP；没有框时各项为 0
    /// </summary>
    public double ViewportLeft
    {
        get
        {
            var rect = ViewportRect;
            return rect.IsEmpty ? 0 : rect.X;
        }
    }

    public double ViewportTop
    {
        get
        {
            var rect = ViewportRect;
            return rect.IsEmpty ? 0 : rect.Y;
        }
    }

    public double ViewportWidth
    {
        get
        {
            var rect = ViewportRect;
            return rect.IsEmpty ? 0 : rect.Width;
        }
    }

    public double ViewportHeight
    {
        get
        {
            var rect = ViewportRect;
            return rect.IsEmpty ? 0 : rect.Height;
        }
    }

    /// <summary>
    /// 缩略图上是否需要画出视口框；框铺满整张缩略图时为 false，几何仍是实际值
    /// </summary>
    public bool HasViewportRect
    {
        get
        {
            var rect = ViewportRect;

            return !rect.IsEmpty
                && (rect.Width < StrokeCollectionExtension.PreviewWidth
                    || rect.Height < StrokeCollectionExtension.PreviewHeight);
        }
    }

    private void RaiseViewportChanged( )
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(ViewportRect)));
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(ViewportLeft)));
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(ViewportTop)));
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(ViewportWidth)));
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(ViewportHeight)));
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(HasViewportRect)));
    }
}
