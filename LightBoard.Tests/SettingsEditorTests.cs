using System.Linq;

using InkCanvasNext;

namespace LightBoard.Tests;

// 对应：LightBoard/Settings/SettingsEditor.cs
public class SettingsEditorTests
{
    [Fact]
    public void Editor_Build_ReturnsSameWhenUntouched( )
    {
        var settings = new LightBoardSettings
        {
            TouchDisplacementThreshold = 21,
            EdgeScrollLeftThreshold = 120,
            MaxHistoryCount = 120,
            PalmEraseFingers = 4,
            EraserRebuildThreshold = 0.25,
            ToolbarScale = 1.25
        };

        Assert.Equal(settings, new SettingsEditor(settings).Build( ));
    }

    [Fact]
    public void Editor_Build_CollectsEveryItem( )
    {
        var editor = new SettingsEditor(new LightBoardSettings( ));

        Item<SettingsField>(editor, nameof(LightBoardSettings.TouchDisplacementThreshold)).Text = "25";
        Item<SettingsField>(editor, nameof(LightBoardSettings.TaperPoints)).Text = "12";
        Item<SettingsField>(editor, nameof(LightBoardSettings.EdgeScrollRightThreshold)).Text = "128";
        Item<SettingsField>(editor, nameof(LightBoardSettings.EraserMinLogicalDiameter)).Text = "2.5";
        Item<SettingsField>(editor, nameof(LightBoardSettings.MaxHistoryCount)).Text = "300";
        Item<SettingsField>(editor, nameof(LightBoardSettings.ToolbarScale)).Text = "1.5";
        Item<SettingsChoice>(editor, nameof(LightBoardSettings.PalmEraseFingers)).First = true;
        Item<SettingsChoice>(editor, nameof(LightBoardSettings.SelectionDragMode)).Second = true;
        Item<SettingsToggle>(editor, nameof(LightBoardSettings.EdgeScrollHint)).Checked = false;
        Item<SettingsToggle>(editor, nameof(LightBoardSettings.SmoothZoom)).Checked = false;
        Item<SettingsToggle>(editor, nameof(LightBoardSettings.Taper)).Checked = false;
        Item<SettingsToggle>(editor, nameof(LightBoardSettings.ToolAutoRevert)).Checked = true;
        Item<SettingsField>(editor, nameof(LightBoardSettings.ToolAutoRevertCount)).Text = "2";
        Item<SettingsToggle>(editor, nameof(LightBoardSettings.ShowRevertCount)).Checked = false;
        Item<SettingsToggle>(editor, nameof(LightBoardSettings.HideInkInScreenPassthrough)).Checked = false;
        Item<SettingsToggle>(editor, nameof(LightBoardSettings.HideInkInSlideShowPassthrough)).Checked = false;
        Item<SettingsToggle>(editor, nameof(LightBoardSettings.ScreenAnnotationDisableViewTransform)).Checked = true;
        Item<SettingsToggle>(editor, nameof(LightBoardSettings.SlideShowAnnotationDisableViewTransform)).Checked = true;
        Item<SettingsToggle>(editor, nameof(LightBoardSettings.CameraHighestFpsOnly)).Checked = true;

        var settings = editor.Build( );

        Assert.Equal(25, settings.TouchDisplacementThreshold);
        Assert.Equal(12, settings.TaperPoints);
        Assert.Equal(128, settings.EdgeScrollRightThreshold);
        Assert.Equal(2.5, settings.EraserMinLogicalDiameter);
        Assert.Equal(300, settings.MaxHistoryCount);
        Assert.Equal(1.5, settings.ToolbarScale);
        Assert.Equal(4, settings.PalmEraseFingers);
        Assert.Equal(SelectionDragMode.Rectangle, settings.SelectionDragMode);
        Assert.False(settings.EdgeScrollHint);
        Assert.False(settings.SmoothZoom);
        Assert.False(settings.Taper);
        Assert.True(settings.ToolAutoRevert);
        Assert.Equal(2, settings.ToolAutoRevertCount);
        Assert.False(settings.ShowRevertCount);
        Assert.False(settings.HideInkInScreenPassthrough);
        Assert.False(settings.HideInkInSlideShowPassthrough);
        Assert.True(settings.ScreenAnnotationDisableViewTransform);
        Assert.True(settings.SlideShowAnnotationDisableViewTransform);
        Assert.True(settings.CameraHighestFpsOnly);
        Assert.Null(settings.PinchLockDistance);
    }

    [Fact]
    public void Editor_Reset_RestoresDefaults( )
    {
        var editor = new SettingsEditor(new LightBoardSettings
        {
            ToolbarScale = 1.5,
            PalmEraseFingers = 4,
            SwitchOutProcessName = "chrome"
        });
        Item<SettingsField>(editor, nameof(LightBoardSettings.TouchDisplacementThreshold)).Text = "99";

        editor.Reset( );

        Assert.Equal(new LightBoardSettings( ), editor.Build( ));
        Assert.False(editor.HasErrors);
        Assert.Equal(new LightBoardSettings( ).EffectiveSwitchOutProcess,
            Item<SettingsText>(editor, nameof(LightBoardSettings.SwitchOutProcessName)).Text);
    }

    [Fact]
    public void Editor_Load_KeepsHandEditedPrecision( )
    {
        var settings = new LightBoardSettings { EraserRebuildThreshold = 1.2345 };

        Assert.Equal(settings, new SettingsEditor(settings).Build( ));
    }

    [Fact]
    public void Editor_InvalidField_RaisesHasErrors( )
    {
        var editor = new SettingsEditor(new LightBoardSettings( ));
        var raised = 0;
        editor.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(SettingsEditor.HasErrors))
            {
                raised++;
            }
        };

        Item<SettingsField>(editor, nameof(LightBoardSettings.TouchDisplacementThreshold)).Text = "abc";

        Assert.True(editor.HasErrors);
        Assert.True(raised > 0);
    }

    [Fact]
    public void Editor_FirstError_ReportsSectionAndItem( )
    {
        var editor = new SettingsEditor(new LightBoardSettings( ));

        Item<SettingsField>(editor, nameof(LightBoardSettings.ToolbarScale)).Text = "9";

        var error = editor.FirstError;

        Assert.NotNull(error);
        Assert.Equal("工具", error.Value.Section.Title);
        Assert.Equal(nameof(LightBoardSettings.ToolbarScale), error.Value.Item.Key);
    }

    [Fact]
    public void Items_CoverEverySettingProperty( )
    {
        var editor = new SettingsEditor(new LightBoardSettings( ));
        var keys = editor.Items.Select(item => item.Key).ToHashSet( );
        var properties = typeof(LightBoardSettings).GetProperties( )
            .Where(property => property.CanWrite)
            .Select(property => property.Name)
            .ToHashSet( );

        Assert.True(properties.SetEquals(keys),
            $"设置属性与设置编辑器项不一致，新增设置属性需补对应的编辑项。缺少项：{string.Join("，", properties.Except(keys))}；多余项：{string.Join("，", keys.Except(properties))}");
    }

    private static T Item<T>(SettingsEditor editor, string key)
        where T : class, ISettingItem
    {
        return editor.Sections
            .SelectMany(section => section.Items)
            .OfType<T>( )
            .First(item => item.Key == key);
    }
}
