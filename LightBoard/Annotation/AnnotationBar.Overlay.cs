using System.Windows.Interop;

namespace LightBoard;

// 穿透墨迹：批注窗口的区域只含工具栏，需要显示墨迹时交给只读覆盖窗口
public partial class AnnotationBar
{
    private InkOverlayWindow? inkOverlay;

    private bool HideInkInPassthrough => Mode == AnnotationBarMode.Screen
        ? SettingsStore.Current.EffectiveHideInkInScreenPassthrough
        : SettingsStore.Current.EffectiveHideInkInSlideShowPassthrough;

    private void UpdateInkOverlay( )
    {
        if (!IsLoaded || !cursorMode || HideInkInPassthrough || Ink.Strokes.Count == 0)
        {
            inkOverlay?.Hide( );
            return;
        }

        inkOverlay ??= new InkOverlayWindow( );
        inkOverlay.Display(Ink.Strokes, Ink.CurrentView, Ink.ViewportSize, new WindowInteropHelper(this).Handle);
    }

    private void FollowInkOverlay( )
    {
        inkOverlay?.Follow(new WindowInteropHelper(this).Handle);
    }

    private void CloseInkOverlay( )
    {
        inkOverlay?.Close( );
        inkOverlay = null;
    }
}
