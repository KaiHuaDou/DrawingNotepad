using System;
using System.Linq;
using System.Windows;
using System.Windows.Ink;
using System.Windows.Interop;
using System.Windows.Media;

using InkCanvasNext;

using LightBoard.External;

namespace LightBoard;

/// <summary>
/// 穿透墨迹的显示层：只显示当前页墨迹，不接收输入
/// </summary>
public sealed partial class InkOverlayWindow : Window
{
    public InkOverlayWindow( )
    {
        InitializeComponent( );
    }

    /// <summary>
    /// 按视口坐标显示笔画副本，并跟随锚点窗口的矩形与层级
    /// </summary>
    public void Display(StrokeCollection strokes, View view, Size viewport, IntPtr anchor)
    {
        var copy = new StrokeCollection([.. strokes.Select(stroke => stroke.Clone( ))]);
        copy.Transform(new Matrix(view.Scale, 0, 0, view.Scale, -view.OffsetX, -view.OffsetY), true);

        InkHost.Strokes = copy;
        InkHost.Width = Math.Max(1, viewport.Width);
        InkHost.Height = Math.Max(1, viewport.Height);

        if (!IsVisible)
        {
            // 先透明显示，定位完成后再恢复，避免窗口在默认位置闪一帧
            Opacity = 0;
            Show( );
            Follow(anchor);
            Opacity = 1;
            return;
        }

        Follow(anchor);
    }

    /// <summary>
    /// 跟随锚点窗口的位置、尺寸与层级
    /// </summary>
    public void Follow(IntPtr anchor)
    {
        if (!IsVisible || anchor == IntPtr.Zero || !NativeMethods.TryGetWindowBounds(anchor, out var bounds))
        {
            return;
        }

        NativeMethods.PlaceBelow(new WindowInteropHelper(this).Handle, anchor, bounds);
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        NativeMethods.DisableInput(new WindowInteropHelper(this).Handle);
    }
}
