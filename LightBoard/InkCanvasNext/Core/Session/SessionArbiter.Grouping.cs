using System.Windows;

namespace InkCanvasNext;

public partial class InkCanvasNext
{
    /// <summary>
    /// 落指批次位置分组准入：加入同组已有会话；无同组会话时新建
    /// </summary>
    private bool TryAdmitLandingGroup(
        int id,
        TouchContact contact,
        Point canvasPos,
        ToolSnapshot tool,
        out PointerAdmission admission)
    {
        admission = default;
        if (contact.IsPalm
            || tool.IsStamp
            || tool.IsSelectionEntry
            || !options.ViewTransformEnabled
            || options.SimultaneousTouchWindow <= 0)
        {
            return false;
        }

        var batch = TouchGrouping.CollectBatch(
            touches,
            id,
            options.SimultaneousTouchWindow,
            options.SimultaneousTouchMoveTolerance2);
        if (batch.Count < 2 || batch.Count >= options.PalmEraseFingers)
        {
            return false;
        }

        var targetId = TouchGrouping.ResolveTarget(
            touches,
            batch,
            id,
            options.SimultaneousTouchGroupDistance2,
            options.SimultaneousTouchGroupIgnorePositionMaxFingers);
        if (targetId >= 0 && sessions.Owner(targetId) is { } owner)
        {
            admission = AttachPointer(owner, id);
            return true;
        }

        admission = StartTask(id, contact, canvasPos, tool);
        return true;
    }
}
