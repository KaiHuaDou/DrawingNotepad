using System.Windows;

namespace InkCanvasNext;

/// <summary>
/// 掌擦调试快照：仅调试读取，触摸事件路径不参与计算
/// </summary>
public partial class InkCanvasNext
{
    private PalmDebugSnapshot? CapturePalmDebug(InputSession session)
    {
        var palmCount = 0;
        var last = default(Size);

        foreach (var contact in session.Contacts.Values)
        {
            if (!contact.IsPalm)
            {
                continue;
            }

            palmCount++;
            last = contact.Size;
        }

        if (palmCount == 0)
        {
            return null;
        }

        var erase = session.Erase ?? new EraseState( );
        var geometry = GetPalmGeometry(erase, session.Contacts);
        var final = erase is { AreaEraseCycle: true, FrozenPalmDiameter: > 0 }
            ? erase.FrozenPalmDiameter
            : geometry.RawDiameter;

        return new(
            palmCount,
            TouchContact.IsUsableSize(last),
            last,
            geometry.Width,
            geometry.Height,
            geometry.Diagonal,
            geometry.AreaDiameter,
            geometry.EnvelopeDiameter,
            final,
            erase.AreaEraseCycle,
            options.PalmMinWidth,
            options.PalmMinHeight);
    }
}

internal readonly record struct PalmDebugSnapshot(
    int PalmCount,
    bool HasContactSize,
    Size LastContact,
    double ClusterWidth,
    double ClusterHeight,
    double Diagonal,
    double AreaDiameter,
    double EnvelopeDiameter,
    double FinalDiameter,
    bool IsAreaPalm,
    double MinWidth,
    double MinHeight);
