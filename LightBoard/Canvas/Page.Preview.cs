using System;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Ink;
using System.Windows.Threading;

using InkCanvasNext;

namespace LightBoard;

public partial class Page
{
    private bool previewRendering;
    private int previewVersion;
    private Vector contentShift;

    /// <summary>
    /// 页面缩略图与内容变换；尚未生成时为占位图
    /// 过期时在后台重建，完成后触发绑定刷新
    /// </summary>
    public PreviewResult Preview
    {
        get
        {
            RefreshPreview( );
            return field;
        }

        internal set
        {
            field = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Preview)));
            RaiseViewportChanged( );
        }
    } = StrokeCollectionExtension.PreviewEmpty( );

    internal bool PreviewStale { get; private set; }

    /// <summary>
    /// 标记缩略图过期：墨迹或文档背景变化后调用，等下一次读取或显式刷新时重建
    /// </summary>
    internal void InvalidatePreview( )
    {
        previewVersion++;
        PreviewStale = true;
    }

    /// <summary>
    /// 过期时重建缩略图；同一页同时只跑一个
    /// 快照只取引用列表，深拷贝与渲染都在后台线程
    /// </summary>
    internal void RefreshPreview( )
    {
        if (!PreviewStale || previewRendering)
        {
            return;
        }

        previewRendering = true;
        var version = previewVersion;

        // 取应用 Dispatcher：CurrentDispatcher 在非 UI 线程首次调用会新建一个不泵送的实例
        // 可见项在绑定里请求缩略图，快照只是一次引用复制，按最高优先级排队即取
        Application.Current.Dispatcher.BeginInvoke(
            DispatcherPriority.Send,
            ( ) => StartPreviewRender(version)
        );
    }

    private void StartPreviewRender(int version)
    {
        var strokes = Strokes.ToList( );
        var background = Background;
        var image = background is null ? null : DocumentRegistry.Image(background);
        var box = background?.Box;
        var canvas = BoardState.Underlay.ToColor( );
        var shiftAtStart = contentShift;

        Task.Run(( ) =>
        {
            PreviewResult? rendered = null;
            try
            {
                // 笔画在 UI 线程仍可能被变换，深拷贝读到的是那一刻的内容
                rendered = new StrokeCollection([.. strokes.Select(s => s.Clone( ))])
                    .Preview(image, box, canvas);
            }
            catch (Exception e)
            {
                App.LogException(e);
            }

            // 失败时同样要复位 previewRendering，否则这一页的缩略图此后再无重建机会
            // 回填会触发列表项重新布局，让输入与渲染先走
            Application.Current.Dispatcher.BeginInvoke(DispatcherPriority.Background, ( ) =>
            {
                try
                {
                    if (rendered is { } result)
                    {
                        // 渲染期间内容又整体平移过：位图逐像素不变，只有变换原点要跟上
                        var shift = contentShift - shiftAtStart;
                        Preview = shift == default ? result : result with { Fit = result.Fit?.Rebase(shift) };
                    }
                }
                finally
                {
                    previewRendering = false;
                    PreviewStale = previewVersion != version;
                }
            });
        });
    }

    private void ShiftPreviewFit(Vector shift)
    {
        var current = Preview;
        if (current.Fit is not { } fit)
        {
            return;
        }

        Preview = current with { Fit = fit.Rebase(shift) };
    }
}
