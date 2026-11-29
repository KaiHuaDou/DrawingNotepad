// 对应：LightBoard/MainWindow.Toolbar.cs。
using InkCanvasNext;

namespace LightBoard.Tests.Toolbar;

[Collection("Toolbar")]
public class ToolbarToolModeTests
{
    private static readonly InkCanvasNextMode[] AllTools =
        [InkCanvasNextMode.EraseStroke, InkCanvasNextMode.EraseArea, InkCanvasNextMode.Select];

    public static TheoryData<InkCanvasNextMode> Tools
    {
        get
        {
            var data = new TheoryData<InkCanvasNextMode>( );
            foreach (var tool in AllTools)
            {
                data.Add(tool);
            }

            return data;
        }
    }

    [Theory]
    [MemberData(nameof(Tools))]
    public void Ink_ClickTool_ActivatesTool(InkCanvasNextMode tool)
    {
        UiThread.Run(( ) =>
        {
            using var host = new MainWindowHost( );

            ToolEntry.Enter(host, tool);

            Assert.Equal(tool, host.Canvas.DrawingAttributes.Mode);
            ToolbarAssertions.AssertConsistent(host);
        });
    }

    [Theory]
    [InlineData(InkCanvasNextMode.EraseStroke)]
    [InlineData(InkCanvasNextMode.EraseArea)]
    [InlineData(InkCanvasNextMode.Select)]
    public void ReclickTool_ReturnsToInk(InkCanvasNextMode tool)
    {
        UiThread.Run(( ) =>
        {
            using var host = new MainWindowHost( );
            ToolEntry.Enter(host, tool);
            Assert.Equal(tool, host.Canvas.DrawingAttributes.Mode);

            var radio = tool switch
            {
                InkCanvasNextMode.EraseStroke => host.Window.EraseStrokeRadio,
                InkCanvasNextMode.EraseArea => host.Window.EraseAreaRadio,
                _ => host.Window.SelectRadio
            };
            ToolDriver.ClickRadio(host, radio);

            Assert.Equal(InkCanvasNextMode.Ink, host.Canvas.DrawingAttributes.Mode);
            ToolbarAssertions.AssertConsistent(host);
        });
    }

    [Fact]
    public void ReclickTool_ThenClickAgain_Reactivates( )
    {
        UiThread.Run(( ) =>
        {
            using var host = new MainWindowHost( );
            ToolEntry.Enter(host, InkCanvasNextMode.Select);
            Assert.Equal(InkCanvasNextMode.Select, host.Canvas.DrawingAttributes.Mode);

            ToolDriver.ClickRadio(host, host.Window.SelectRadio);
            Assert.Equal(InkCanvasNextMode.Ink, host.Canvas.DrawingAttributes.Mode);

            ToolDriver.ClickRadio(host, host.Window.SelectRadio);
            Assert.Equal(InkCanvasNextMode.Select, host.Canvas.DrawingAttributes.Mode);
            ToolbarAssertions.AssertConsistent(host);
        });
    }
}
