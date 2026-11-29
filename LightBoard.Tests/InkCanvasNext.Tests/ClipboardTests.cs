using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Ink;

using static InkCanvasNext.Tests.SelectionTestHelpers;

namespace InkCanvasNext.Tests;

/// <summary>剪贴板的边界路径。会临时改写系统剪贴板，结束后恢复原内容</summary>
public class ClipboardTests
{
    [Fact]
    public void CopySelected_NoSelection_ReturnsFalse( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );

            Assert.False(host.Canvas.CopySelected( ));
        });
    }

    [Fact]
    public void CutSelected_NoSelection_ReturnsFalse( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );

            Assert.False(host.Canvas.CutSelected( ));
        });
    }

    [Fact]
    public void StampPasteAt_EmptyInkData_ReturnsFalse( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );

            IDataObject? previous;
            try
            {
                previous = Clipboard.GetDataObject( );
            }
            catch (ExternalException e)
            {
                Assert.Skip($"剪贴板不可用：{e.Message}");
                return;
            }

            try
            {
                var empty = new StrokeCollection( );
                using var stream = new MemoryStream( );
                empty.Save(stream);
                Clipboard.SetDataObject(new DataObject(StrokeCollection.InkSerializedFormat, stream), true);

                Assert.False(host.Canvas.StampPasteAt(new Point(100, 100)));
            }
            finally
            {
                if (previous is null)
                {
                    Clipboard.Clear( );
                }
                else
                {
                    Clipboard.SetDataObject(previous, true);
                }
            }
        });
    }

    [Fact]
    public void CanPaste_ReadOnly_ReturnsFalse( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );
            host.Canvas.IsReadOnly = true;

            Assert.False(host.Canvas.CanPaste);
        });
    }

    [Fact]
    public void Paste_TopLeftAtPoint( )
    {
        StaTest.Run(( ) =>
        {
            using var host = new TouchHost( );

            IDataObject? previous;
            try
            {
                previous = Clipboard.GetDataObject( );
            }
            catch (ExternalException e)
            {
                Assert.Skip($"剪贴板不可用：{e.Message}");
                return;
            }

            try
            {
                var source = new StrokeCollection { MakeStroke(new Point(100, 100), new Point(200, 100)) };
                using var stream = new MemoryStream( );
                source.Save(stream);
                Clipboard.SetDataObject(new DataObject(StrokeCollection.InkSerializedFormat, stream), true);

                Assert.True(host.Canvas.CanPaste);
                Assert.True(host.Canvas.Paste(new Point(300, 400)));

                var bounds = host.Canvas.Strokes[0].GetBounds( );
                Assert.Equal(300, bounds.Left, 6);
                Assert.Equal(400, bounds.Top, 6);
            }
            finally
            {
                if (previous is null)
                {
                    Clipboard.Clear( );
                }
                else
                {
                    Clipboard.SetDataObject(previous, true);
                }
            }
        });
    }
}
