using System;
using System.IO;
using System.Windows;
using System.Windows.Interop;

using LightBoard.External;

namespace LightBoard;

/// <summary>
/// 侧边面板：无主界面时显示，折叠为边缘标签，可打开白板与批注栏
/// </summary>
public sealed partial class SidePanel : Window
{
    private readonly string statePath = Path.Join(App.DataPath, "panel.json");
    private PanelState state = PanelState.Default;
    private bool loaded;

    private bool Collapsed
    {
        get;
        set
        {
            if (field == value)
            {
                return;
            }

            field = value;
            CollapsedBorder.Visibility = value ? Visibility.Visible : Visibility.Collapsed;
            ExpandedBorder.Visibility = value ? Visibility.Collapsed : Visibility.Visible;
            UpdateLayout( );
            ApplyPlacement( );
        }
    } = true;

    public SidePanel( )
    {
        InitializeComponent( );

        Workspace.Changed += WorkspaceChanged;
        Closed += (_, _) => Workspace.Changed -= WorkspaceChanged;
        Render( );
    }

    private void WorkspaceChanged(object? o, EventArgs e)
    {
        Render( );
    }

    private void Render( )
    {
        BoardToggle.IsChecked = Workspace.BoardShown;
        ScreenToggle.IsChecked = Workspace.ScreenEnabled;
        PresentationToggle.IsChecked = Workspace.PresentationEnabled;
        BoardToggle.IsEnabled = !Workspace.PresentationShowing;
        ScreenToggle.IsEnabled = !Workspace.PresentationShowing;

        if (IsLoaded)
        {
            UpdateVisibility( );
        }
    }

    private void UpdateVisibility( )
    {
        if (Workspace.PanelVisible)
        {
            if (!IsVisible)
            {
                Show( );
                ApplyPlacement( );
            }
        }
        else if (IsVisible)
        {
            Hide( );
        }
    }

    private void WindowSourceInitialized(object o, EventArgs e)
    {
        NativeMethods.DisableActivation(new WindowInteropHelper(this).Handle);
    }

    private void WindowLoaded(object o, RoutedEventArgs e)
    {
        if (!loaded)
        {
            loaded = true;
            state = PanelStateStore.Load(statePath);
            Opacity = 1;
        }

        ApplyPlacement( );
        UpdateVisibility( );
    }

    private void WindowSizeChanged(object o, SizeChangedEventArgs e)
    {
        ApplyPlacement( );
    }

    private void TabButtonClick(object o, RoutedEventArgs e)
    {
        Collapsed = false;
    }

    private void CollapseButtonClick(object o, RoutedEventArgs e)
    {
        Collapsed = true;
    }

    private void BoardToggleClick(object o, RoutedEventArgs e)
    {
        Workspace.ToggleBoard( );
    }

    private void ScreenToggleClick(object o, RoutedEventArgs e)
    {
        Workspace.ScreenEnabled = !Workspace.ScreenEnabled;
    }

    private void PresentationToggleClick(object o, RoutedEventArgs e)
    {
        Workspace.PresentationEnabled = !Workspace.PresentationEnabled;
    }

    private void SettingsButtonClick(object o, RoutedEventArgs e)
    {
        Workspace.OpenSettings( );
    }

    private void ExitPanelButtonClick(object o, RoutedEventArgs e)
    {
        Workspace.Exit( );
    }
}
