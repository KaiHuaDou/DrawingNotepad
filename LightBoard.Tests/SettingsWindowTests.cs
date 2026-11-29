using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;

namespace LightBoard.Tests.Toolbar;

/// <summary>设置窗口：主题里的控件样式全部可解析，内容装在可滚动区域里，每项生成一行</summary>
[Collection("Toolbar")]
public class SettingsWindowTests
{
    [Fact]
    public void Window_LoadsFromTheme( )
    {
        UiThread.Run(( ) =>
        {
            var window = new SettingsWindow( );
            try
            {
                Assert.IsType<SettingsEditor>(window.DataContext);
                Assert.NotNull(window.Content);

                var scroll = Assert.IsType<ScrollViewer>(window.FindName("ContentScroll"));
                Assert.Equal(ScrollBarVisibility.Auto, scroll.VerticalScrollBarVisibility);

                var notice = Assert.IsType<TextBlock>(window.FindName("RestartNoticeText"));
                Assert.False(string.IsNullOrWhiteSpace(notice.Text));
            }
            finally
            {
                window.Close( );
            }
        });
    }

    [Fact]
    public void CancelButton_ClosesWindow( )
    {
        UiThread.Run(( ) =>
        {
            var window = new SettingsWindow( );
            try
            {
                window.Show( );
                window.UpdateLayout( );

                // 非模态窗口不会再由 IsCancel 自动关闭
                window.CancelButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

                Assert.False(window.IsVisible);
            }
            finally
            {
                window.Close( );
            }
        });
    }

    [Fact]
    public void Window_BuildsOneRowPerField( )
    {
        UiThread.Run(( ) =>
        {
            var window = new SettingsWindow( );
            try
            {
                var root = (FrameworkElement) window.Content;
                window.Content = null;
                root.DataContext = window.DataContext;

                // 脱离窗口后行模板（隐式 DataTemplate）仍在窗口资源里，合并进来才能实例化
                root.Resources.MergedDictionaries.Add(window.Resources);
                var editor = Assert.IsType<SettingsEditor>(window.DataContext);

                var parameters = new HwndSourceParameters("settings-test") { Width = 780, Height = 620 };
                using var source = new HwndSource(parameters);
                source.RootVisual = root;
                root.UpdateLayout( );

                // 侧栏一次只显示一个分区，逐个切换核对每个设置项的绑定控件与绑定值
                foreach (var section in editor.Sections)
                {
                    editor.SelectedSection = section;
                    root.UpdateLayout( );

                    var controls = Descendants(root).ToList( );
                    foreach (var item in section.Items)
                    {
                        AssertBound(controls, item);
                    }
                }
            }
            finally
            {
                window.Close( );
            }
        });
    }

    private static void AssertBound(IReadOnlyList<FrameworkElement> controls, ISettingItem item)
    {
        var bound = controls.Where(control => ReferenceEquals(control.DataContext, item)).ToList( );
        Assert.NotEmpty(bound);

        switch (item)
        {
            case SettingsField field:
                Assert.Contains(bound.OfType<TextBox>( ), box => box.Text == field.Text);
                break;
            case SettingsText text:
                Assert.Contains(bound.OfType<TextBox>( ), box => box.Text == text.Text);
                break;
            case SettingsToggle toggle:
                Assert.Contains(bound.OfType<CheckBox>( ), box => box.IsChecked == toggle.Checked);
                break;
            case SettingsChoice choice:
                Assert.Contains(bound.OfType<RadioButton>( ), radio => radio.IsChecked == choice.First);
                break;
            case SettingsOptions options:
                foreach (var option in options.Options)
                {
                    var optionBound = controls
                        .Where(control => ReferenceEquals(control.DataContext, option))
                        .ToList( );

                    Assert.NotEmpty(optionBound);
                    Assert.Contains(optionBound.OfType<RadioButton>( ), radio => radio.IsChecked == option.IsSelected);
                }

                break;
        }
    }

    private static IEnumerable<FrameworkElement> Descendants(DependencyObject root)
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            if (child is FrameworkElement element)
            {
                yield return element;
            }

            foreach (var descendant in Descendants(child))
            {
                yield return descendant;
            }
        }
    }
}
