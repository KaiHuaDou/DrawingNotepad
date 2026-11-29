using System;
using System.Windows.Input;

namespace InkCanvasNext.Tests;

/// <summary>内层墨迹画布的可配置项</summary>
public class ExtensibilityTests
{
    [Fact]
    public void UseCustomCursor_DefaultTrue_ForwardsToInnerCanvas( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );

            Assert.True(host.Canvas.UseCustomCursor);

            host.Canvas.UseCustomCursor = false;

            Assert.False(host.Canvas.InnerCanvas.UseCustomCursor);
        });
    }

    [Fact]
    public void DefaultStylusPointDescription_ForwardsToInnerCanvas( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            var description = new StylusPointDescription( );

            host.Canvas.DefaultStylusPointDescription = description;

            Assert.Same(description, host.Canvas.InnerCanvas.DefaultStylusPointDescription);
        });
    }

    [Fact]
    public void DefaultStylusPointDescription_Null_Throws( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );

            Assert.Throws<ArgumentNullException>(( ) => host.Canvas.DefaultStylusPointDescription = null!);
        });
    }
}
