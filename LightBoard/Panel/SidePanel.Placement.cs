using System;
using System.Windows.Interop;
using System.Windows.Media;

using LightBoard.External;

namespace LightBoard;

// 停靠位置计算
public sealed partial class SidePanel
{
    private void ApplyPlacement( )
    {
        if (!IsLoaded || pressing)
        {
            return;
        }

        var handle = new WindowInteropHelper(this).Handle;
        if (handle == IntPtr.Zero || ActualWidth <= 0 || ActualHeight <= 0)
        {
            return;
        }

        if (NativeMethods.TryGetMonitorWorkArea(handle, out var work))
        {
            ApplyPlacement(work);
        }
    }

    private void ApplyPlacement((int Left, int Top, int Width, int Height) work)
    {
        var dpi = VisualTreeHelper.GetDpi(this);
        var width = ActualWidth * dpi.DpiScaleX;
        var height = ActualHeight * dpi.DpiScaleY;
        var bounds = PanelGeometry.Place(state.Side, state.Offset, width, height, work.Left, work.Top, work.Width, work.Height);

        NativeMethods.MoveWindowTo(new WindowInteropHelper(this).Handle, (int) Math.Round(bounds.Left), (int) Math.Round(bounds.Top));
        UpdateTabIcons( );
    }

    private void UpdateTabIcons( )
    {
        var left = state.Side == PanelSide.Left;
        TabButton.Tag = left ? "\uF2B1" : "\uF2AB";
        CollapseButton.Tag = left ? "\uF2AB" : "\uF2B1";
    }
}
