using System.Windows.Controls;

namespace InkCanvasNext.Tests;

/// <summary>生效模式查询与反转笔配置</summary>
public class EditingModeTests
{
    [Fact]
    public void ActiveEditingMode_FollowsTool( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );

            Assert.Equal(InkCanvasNextMode.Ink, host.Canvas.ActiveEditingMode);

            host.Mode = InkCanvasNextMode.EraseArea;
            Assert.Equal(InkCanvasNextMode.EraseArea, host.Canvas.ActiveEditingMode);

            host.Mode = InkCanvasNextMode.Select;
            Assert.Equal(InkCanvasNextMode.Select, host.Canvas.ActiveEditingMode);
        });
    }

    [Fact]
    public void ActiveEditingModeChanged_FiresOnModeChange( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            var count = 0;
            host.Canvas.ActiveEditingModeChanged += (_, _) => count++;

            host.Mode = InkCanvasNextMode.Select;

            Assert.Equal(1, count);
        });
    }

    [Fact]
    public void ActiveEditingMode_PenInverted_ReportsInvertedMode( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            host.Mode = InkCanvasNextMode.Select;
            host.Canvas.DrawingAttributes = host.Canvas.DrawingAttributes with
            {
                InvertedMode = InkCanvasNextMode.EraseArea
            };

            host.Canvas.PenInverted = true;

            Assert.Equal(InkCanvasNextMode.EraseArea, host.Canvas.ActiveEditingMode);
        });
    }

    [Fact]
    public void ActiveEditingMode_PenInverted_NullInvertedMode_ReturnsNull( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            host.Canvas.DrawingAttributes = host.Canvas.DrawingAttributes with { InvertedMode = null };

            host.Canvas.PenInverted = true;

            Assert.Null(host.Canvas.ActiveEditingMode);
        });
    }

    [Fact]
    public void ActiveEditingMode_PenInverted_EraseAreaTool_ReturnsMode( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            host.Mode = InkCanvasNextMode.EraseArea;

            host.Canvas.PenInverted = true;

            Assert.Equal(InkCanvasNextMode.EraseArea, host.Canvas.ActiveEditingMode);
        });
    }

    [Fact]
    public void ActiveEditingMode_PenInverted_ReadOnly_ReturnsMode( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            host.Canvas.IsReadOnly = true;

            host.Canvas.PenInverted = true;

            Assert.Equal(InkCanvasNextMode.Ink, host.Canvas.ActiveEditingMode);
        });
    }

    [Fact]
    public void ActiveEditingModeChanged_PenInverted_RaisesOnEffectiveChange( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            var count = 0;
            host.Canvas.ActiveEditingModeChanged += (_, _) => count++;

            host.Canvas.PenInverted = true;
            Assert.Equal(1, count);

            host.Canvas.PenInverted = true;
            Assert.Equal(1, count);

            host.Canvas.PenInverted = false;
            Assert.Equal(2, count);
        });
    }

    [Fact]
    public void InvertedMode_Invalid_FallsBackToEraseStroke( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );

            host.Canvas.DrawingAttributes = host.Canvas.DrawingAttributes with
            {
                InvertedMode = InkCanvasNextMode.Select
            };

            Assert.Equal(InkCanvasNextMode.EraseStroke, host.Canvas.DrawingAttributes.InvertedMode);
        });
    }

    [Fact]
    public void InvertedMode_Null_IsPreserved( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );

            host.Canvas.DrawingAttributes = host.Canvas.DrawingAttributes with { InvertedMode = null };

            Assert.Null(host.Canvas.DrawingAttributes.InvertedMode);
        });
    }

    [Fact]
    public void InvertedMode_Configured_UpdatesInnerEditingMode( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            host.Mode = InkCanvasNextMode.Ink;

            host.Canvas.DrawingAttributes = host.Canvas.DrawingAttributes with
            {
                InvertedMode = InkCanvasNextMode.Ink
            };
            Assert.Equal(InkCanvasEditingMode.Ink, host.Canvas.InnerCanvas.EditingModeInverted);

            host.Canvas.DrawingAttributes = host.Canvas.DrawingAttributes with { InvertedMode = null };
            Assert.Equal(InkCanvasEditingMode.None, host.Canvas.InnerCanvas.EditingModeInverted);

            host.Canvas.DrawingAttributes = host.Canvas.DrawingAttributes with
            {
                InvertedMode = InkCanvasNextMode.EraseStroke
            };
            Assert.Equal(InkCanvasEditingMode.EraseByStroke, host.Canvas.InnerCanvas.EditingModeInverted);
        });
    }

    [Fact]
    public void InvertedMode_EraseAreaTool_KeepsInnerDisabled( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            host.Mode = InkCanvasNextMode.EraseArea;

            host.Canvas.DrawingAttributes = host.Canvas.DrawingAttributes with
            {
                InvertedMode = InkCanvasNextMode.Ink
            };

            Assert.Equal(InkCanvasEditingMode.None, host.Canvas.InnerCanvas.EditingModeInverted);
        });
    }
}
