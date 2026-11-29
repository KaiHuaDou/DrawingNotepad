using System.Linq;

namespace LightBoard.Tests;

// 对应：LightBoard/Settings/SettingsText.cs
public class SettingsTextTests
{
    [Fact]
    public void Text_ProcessNameAndExportPath_TrimAndClear( )
    {
        var editor = new SettingsEditor(new LightBoardSettings( ));
        var process = Item<SettingsText>(editor, nameof(LightBoardSettings.SwitchOutProcessName));

        process.Text = "  notepad  ";
        Assert.Equal("notepad", editor.Build( ).SwitchOutProcessName);

        process.Text = "   ";
        Assert.Null(editor.Build( ).SwitchOutProcessName);

        var path = Item<SettingsText>(editor, nameof(LightBoardSettings.LastExportPath));

        path.Text = @"  D:\out  ";
        Assert.Equal(@"D:\out", editor.Build( ).LastExportPath);

        path.Text = "   ";
        Assert.Null(editor.Build( ).LastExportPath);
    }

    [Fact]
    public void Text_EmptyProcessName_StaysUnset( )
    {
        var editor = new SettingsEditor(new LightBoardSettings { SwitchOutProcessName = "chrome" });

        Item<SettingsText>(editor, nameof(LightBoardSettings.SwitchOutProcessName)).Text = "   ";

        Assert.Null(editor.Build( ).SwitchOutProcessName);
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
