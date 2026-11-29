using InkCanvasNext;

namespace LightBoard.Tests;

// 对应：LightBoard/Settings/SettingsChoice.cs
public class SettingsChoiceTests
{
    [Fact]
    public void Choice_Second_AppliesAndClears( )
    {
        var choice = Create( );

        Assert.True(choice.First);
        Assert.False(choice.Second);
        Assert.False(choice.IsSet);

        choice.Second = true;

        Assert.False(choice.First);
        Assert.True(choice.IsSet);
        Assert.Equal(SelectionDragMode.Rectangle, choice.Apply(new LightBoardSettings( )).SelectionDragMode);

        choice.Clear( );

        Assert.True(choice.First);
        Assert.False(choice.IsSet);
        Assert.Null(choice.Apply(new LightBoardSettings( )).SelectionDragMode);
    }

    private static SettingsChoice Create( )
    {
        return new SettingsChoice("空白处拖动选区", nameof(LightBoardSettings.SelectionDragMode), "圈选", "框选",
            settings => settings.EffectiveSelectionDragMode == SelectionDragMode.Lasso,
            settings => settings.SelectionDragMode is null ? null : settings.SelectionDragMode == SelectionDragMode.Lasso,
            (settings, first) => settings with
            {
                SelectionDragMode = first is null
                    ? null
                    : first.Value ? SelectionDragMode.Lasso : SelectionDragMode.Rectangle
            });
    }
}
