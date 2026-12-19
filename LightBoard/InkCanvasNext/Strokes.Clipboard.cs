using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Ink;

namespace InkCanvasNext;

internal static class StrokeClipboard
{
    internal static bool ContainsStrokes
    {
        get
        {
            try
            {
                return Clipboard.ContainsData(StrokeCollection.InkSerializedFormat);
            }
            catch (ExternalException)
            {
                return false;
            }
        }
    }

    internal static bool TryRead(out StrokeCollection strokes)
    {
        strokes = [];

        try
        {
            if (!Clipboard.ContainsData(StrokeCollection.InkSerializedFormat))
            {
                return false;
            }

            var data = Clipboard.GetData(StrokeCollection.InkSerializedFormat);
            if (data is not MemoryStream ms)
            {
                return false;
            }

            ms.Position = 0;
            var loaded = new StrokeCollection(ms);
            if (loaded.Count == 0)
            {
                return false;
            }

            strokes = loaded;
            return true;
        }
        catch (ExternalException)
        {
            return false;
        }
        catch (ArgumentException)
        {
            return false;
        }
    }
}
