namespace InkCanvasNext;

public partial class InkCanvasNext
{
    private static (BehaviorKind Kind, SessionPhase Phase, EraseSource Source)? ReconcileEmpty(
        int count,
        double d2,
        double l2,
        bool palm,
        bool canEnterMultiDraw,
        in ToolSnapshot tool,
        bool selectionMixed,
        bool selectionAllInside)
    {
        if (count == 0)
        {
            return null;
        }

        if (count == 1 && tool.IsSelectionEntry)
        {
            return (BehaviorKind.SelectionTransform, SessionPhase.Active, EraseSource.Tool);
        }

        if (count >= 2 && tool.IsSelectionEntry && selectionMixed)
        {
            return (BehaviorKind.SelectionTransform, SessionPhase.Active, EraseSource.Tool);
        }

        if (count == 2 && tool.IsSelectionEntry && selectionAllInside)
        {
            return (BehaviorKind.SelectionTransform, SessionPhase.Active, EraseSource.Tool);
        }

        if (count == 1 && tool.IsErase)
        {
            return (BehaviorKind.Erase, SessionPhase.Pending, EraseSource.Tool);
        }

        if (count == 1)
        {
            return (BehaviorKind.Primary, SessionPhase.Pending, EraseSource.Tool);
        }

        if (count == 2 && d2 <= l2)
        {
            return (BehaviorKind.ViewTransform, SessionPhase.Active, EraseSource.Tool);
        }

        if (count >= 3 && palm && d2 <= l2)
        {
            return (BehaviorKind.Erase, SessionPhase.Active, EraseSource.Palm);
        }

        if (count >= 3 && d2 <= l2)
        {
            return (BehaviorKind.ViewTransform, SessionPhase.Active, EraseSource.Tool);
        }

        if (count >= 2 && d2 > l2 && canEnterMultiDraw)
        {
            return (BehaviorKind.Primary, SessionPhase.Active, EraseSource.Tool);
        }

        return null;
    }

    private static (BehaviorKind Kind, SessionPhase Phase, EraseSource Source)? ReconcilePending(
        BehaviorKind kind,
        int count,
        double d2,
        double l2,
        double c2,
        double x2,
        bool palm,
        bool canEnterMultiDraw,
        bool multiDrawFromDrawOnly,
        in ToolSnapshot tool)
    {
        if (count == 0)
        {
            return null;
        }

        if (count == 1 && x2 > c2)
        {
            return (kind, SessionPhase.Active, EraseSource.Tool);
        }

        if (count >= 3 && palm && (d2 <= l2 || tool.IsErase))
        {
            return (BehaviorKind.Erase, SessionPhase.Active, EraseSource.Palm);
        }

        if (count == 2 && d2 <= l2)
        {
            return (BehaviorKind.ViewTransform, SessionPhase.Active, EraseSource.Tool);
        }

        if (count >= 3 && d2 <= l2)
        {
            return (BehaviorKind.ViewTransform, SessionPhase.Active, EraseSource.Tool);
        }

        if (count >= 2 && d2 > l2 && canEnterMultiDraw)
        {
            return (BehaviorKind.Primary, SessionPhase.Active, EraseSource.Tool);
        }

        if (count >= 2 && d2 > l2 && multiDrawFromDrawOnly && tool.AllowsMultiDraw)
        {
            return (BehaviorKind.ViewTransform, SessionPhase.Active, EraseSource.Tool);
        }

        return (kind, SessionPhase.Pending, EraseSource.Tool);
    }

    private static (BehaviorKind Kind, SessionPhase Phase, EraseSource Source)? ReconcilePrimary(
        InputSession state,
        int count,
        double d2,
        double l2,
        double c2,
        double x2,
        bool palm,
        bool canEnterMultiDraw,
        bool multiDrawFromDrawOnly,
        in ToolSnapshot tool)
    {
        if (state.Phase == SessionPhase.Pending)
        {
            return ReconcilePending(
                BehaviorKind.Primary,
                count,
                d2,
                l2,
                c2,
                x2,
                palm,
                canEnterMultiDraw,
                multiDrawFromDrawOnly,
                tool);
        }

        return count == 0
            ? null
            : (BehaviorKind.Primary, SessionPhase.Active, EraseSource.Tool);
    }

    private static (BehaviorKind Kind, SessionPhase Phase, EraseSource Source)? ReconcileErase(
        InputSession state,
        int count,
        int touchCount,
        double d2,
        double l2,
        double c2,
        double x2,
        bool palm,
        bool canEnterMultiDraw,
        bool multiDrawFromDrawOnly,
        in ToolSnapshot tool)
    {
        if (state.Phase == SessionPhase.Pending)
        {
            return ReconcilePending(
                BehaviorKind.Erase,
                count,
                d2,
                l2,
                c2,
                x2,
                palm,
                canEnterMultiDraw,
                multiDrawFromDrawOnly,
                tool);
        }

        if (SourceOf(state) == EraseSource.Palm)
        {
            return touchCount == 0
                ? null
                : (BehaviorKind.Erase, SessionPhase.Active, EraseSource.Palm);
        }

        return count == 0
            ? null
            : (BehaviorKind.Erase, SessionPhase.Active, EraseSource.Tool);
    }

    private static (BehaviorKind Kind, SessionPhase Phase, EraseSource Source)? ReconcileView(
        InputSession state,
        int count)
    {
        return count == 0
            ? null
            : (BehaviorKind.ViewTransform, SessionPhase.Active, EraseSource.Tool);
    }

    private static (BehaviorKind Kind, SessionPhase Phase, EraseSource Source)? ReconcileSelection(
        int count,
        double d2,
        double l2,
        bool selectionMixed,
        bool selectionAllOutside,
        bool palm,
        bool canEnterMultiDraw,
        bool isPathGesture)
    {
        if (count == 0)
        {
            return null;
        }

        if (count >= 3 && selectionMixed)
        {
            return (BehaviorKind.SelectionTransform, SessionPhase.Active, EraseSource.Tool);
        }

        if (count >= 3 && selectionAllOutside && palm && d2 <= l2)
        {
            return (BehaviorKind.Erase, SessionPhase.Active, EraseSource.Palm);
        }

        if (count >= 3 && selectionAllOutside && d2 <= l2)
        {
            return (BehaviorKind.ViewTransform, SessionPhase.Active, EraseSource.Tool);
        }

        if (count == 2 && selectionAllOutside && d2 <= l2 && isPathGesture)
        {
            return (BehaviorKind.ViewTransform, SessionPhase.Active, EraseSource.Tool);
        }

        if (count >= 2 && selectionAllOutside && d2 > l2 && canEnterMultiDraw)
        {
            return (BehaviorKind.Primary, SessionPhase.Active, EraseSource.Tool);
        }

        return (BehaviorKind.SelectionTransform, SessionPhase.Active, EraseSource.Tool);
    }
}
