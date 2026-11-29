using System.Windows;

namespace LightBoard.Tests;

// 对应：LightBoard/Camera/PhotoPlacement.cs
public class PhotoPlacementTests
{
    [Fact]
    public void PhotoPlacementFor_NoBackground_StaysOnOriginalPage( )
    {
        var page = new Page( ) { Number = 1 };

        Assert.Equal(PhotoPlacement.OriginalPage, PhotoPlacementPolicy.For(page));
    }

    [Fact]
    public void PhotoPlacementFor_HasBackground_GoesToNewPage( )
    {
        var page = new Page
        {
            Number = 1,
            Background = new DocumentBackground(@"C:\a.png", 1, new Rect(0, 0, 10, 10))
        };

        Assert.Equal(PhotoPlacement.NewPage, PhotoPlacementPolicy.For(page));
    }
}
