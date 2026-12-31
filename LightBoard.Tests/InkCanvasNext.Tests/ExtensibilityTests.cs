using System;
using System.Windows.Input;

namespace InkCanvasNext.Tests;

/// <summary>新笔画的点集描述配置</summary>
public class ExtensibilityTests
{
    [Fact]
    public void DefaultStylusPointDescription_StoresValue( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            var description = new StylusPointDescription( );

            host.Canvas.DefaultStylusPointDescription = description;

            Assert.Same(description, host.Canvas.DefaultStylusPointDescription);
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
