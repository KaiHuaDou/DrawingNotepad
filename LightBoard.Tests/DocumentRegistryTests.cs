using System.IO;
using System.Windows;

using LightBoard.Tests.Toolbar;

namespace LightBoard.Tests;

// 对应：LightBoard/Document/DocumentRegistry.cs
public class DocumentRegistryTests
{
    // 同一路径只开一个服务；页码 1 基换算到 PdfSource 的 0 基索引
    [Fact]
    public async Task OpenDocumentSource_SamePath_ReusesServiceAndResolvesPage( )
    {
        List<Page> pages = [new( ) { Number = 1 }, new( ) { Number = 2 }];
        var path = Path.Join(Path.GetTempPath( ), $"lb-bg-{Guid.NewGuid( ):N}.pdf");

        try
        {
            // 导出在 UI 线程取页快照，需要 App 存在
            UiThread.Run(( ) => PdfWriter.Export(path, pages, new DpiScale(1, 1), 100));

            var first = await DocumentRegistry.OpenSourceAsync(path);
            var second = await DocumentRegistry.OpenSourceAsync(path);
            Assert.Same(first, second);

            var box = new Rect(0, 0, 100, 100);
            Assert.NotNull(DocumentRegistry.Image(new DocumentBackground(path, 2, box)));
            Assert.Null(DocumentRegistry.Image(new DocumentBackground(path, 3, box)));
        }
        finally
        {
            DocumentRegistry.CloseAll( );
            File.Delete(path);
        }
    }
}
