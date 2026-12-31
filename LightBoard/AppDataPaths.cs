using System;
using System.IO;

namespace LightBoard;

internal static class AppDataPaths
{
    private const string DirectoryName = "LightBoard";

    internal static string Resolve(string appPath)
    {
        var sharedPath = Path.Join(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), DirectoryName);
        var localPath = Path.Join(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), DirectoryName);
        var portable = File.Exists(Path.Join(appPath, "portable"));
        var appPathWritable = portable && CanWriteDirectory(appPath);
        var sharedWritable = !appPathWritable && Directory.Exists(sharedPath) && CanWriteDirectory(sharedPath);
        var path = Choose(
            appPath,
            sharedPath,
            localPath,
            portable,
            appPathWritable,
            sharedWritable);
        // 共享与程序目录已通过写入探测，只有用户目录由应用创建；创建失败时保留路径，后续写入按调用点处理
        if (path == localPath)
        {
            CanWriteDirectory(localPath);
        }

        return path;
    }

    internal static string Choose(string appPath, string sharedPath, string localPath, bool portable, bool appPathWritable, bool sharedWritable)
    {
        if (portable && appPathWritable)
        {
            return appPath;
        }

        return sharedWritable ? sharedPath : localPath;
    }

    internal static bool CanWriteDirectory(string directory)
    {
        var file = Path.Join(directory, Path.GetRandomFileName( ));
        try
        {
            Directory.CreateDirectory(directory);
            using FileStream stream = new(file, FileMode.CreateNew, FileAccess.Write, FileShare.None);
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or NotSupportedException)
        {
            return false;
        }
        finally
        {
            try
            {
                File.Delete(file);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
            }
        }
    }
}
