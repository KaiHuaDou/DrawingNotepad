using System.IO;

namespace LightBoard.Tests;

public class AppDataPathsTests
{
    private static readonly string AppPath = Path.Join(Path.GetTempPath( ), "lb-app");
    private static readonly string SharedPath = Path.Join(Path.GetTempPath( ), "lb-shared");
    private static readonly string LocalPath = Path.Join(Path.GetTempPath( ), "lb-local");

    [Fact]
    public void Choose_PortableWritable_UsesAppPath( )
    {
        var path = AppDataPaths.Choose(AppPath, SharedPath, LocalPath, true, true, true);

        Assert.Equal(AppPath, path);
    }

    [Fact]
    public void Choose_PortableNotWritable_UsesSharedPath( )
    {
        var path = AppDataPaths.Choose(AppPath, SharedPath, LocalPath, true, false, true);

        Assert.Equal(SharedPath, path);
    }

    [Fact]
    public void Choose_PortableNotWritableSharedNotWritable_UsesLocalPath( )
    {
        var path = AppDataPaths.Choose(AppPath, SharedPath, LocalPath, true, false, false);

        Assert.Equal(LocalPath, path);
    }

    [Fact]
    public void Choose_NotPortableAppWritable_UsesSharedPath( )
    {
        var path = AppDataPaths.Choose(AppPath, SharedPath, LocalPath, false, true, true);

        Assert.Equal(SharedPath, path);
    }

    [Fact]
    public void Choose_SharedNotWritable_UsesLocalPath( )
    {
        var path = AppDataPaths.Choose(AppPath, SharedPath, LocalPath, false, true, false);

        Assert.Equal(LocalPath, path);
    }
}
