namespace InkCanvasNext;

internal static class SessionRules
{
    internal static bool IsPalmTakeover(
        SessionPosition position,
        int fingerCount,
        int palmCount,
        bool eraseByPalm,
        bool allContactsOutsideSelection)
    {
        if (palmCount == 0 || !eraseByPalm)
        {
            return false;
        }

        if (position.Kind == BehaviorKind.SelectionTransform)
        {
            return allContactsOutsideSelection;
        }

        if (position.Phase == SessionPhase.Pending)
        {
            return true;
        }

        if (position.Kind == BehaviorKind.ViewTransform)
        {
            return fingerCount == 0;
        }

        if (position.Kind == BehaviorKind.Primary && position.Phase == SessionPhase.Active)
        {
            return fingerCount == 0;
        }

        if (position.IsToolErase && position.Phase == SessionPhase.Active)
        {
            return fingerCount == 0;
        }

        return false;
    }

    internal static SessionPosition? ReconcilePending(
        BehaviorKind kind,
        int count,
        double d2,
        double l2,
        double c2,
        double x2,
        bool palm,
        bool simultaneous,
        bool canEnterMultiDraw,
        bool multiDrawFromDrawOnly,
        bool viewTransformEnabled,
        in ToolSnapshot tool)
    {
        if (count == 0)
        {
            return null;
        }

        if (count == 1 && x2 > c2)
        {
            return kind == BehaviorKind.Erase
                ? SessionPosition.Erase(SessionPhase.Active, EraseSource.Tool)
                : SessionPosition.Primary(SessionPhase.Active);
        }

        if (count >= 3 && palm && simultaneous && (d2 <= l2 || tool.IsErase))
        {
            return SessionPosition.Erase(SessionPhase.Active, EraseSource.Palm);
        }

        if (viewTransformEnabled && count >= 2 && d2 <= l2 && simultaneous)
        {
            return SessionPosition.ViewActive;
        }

        if (count >= 2 && d2 > l2 && canEnterMultiDraw)
        {
            return SessionPosition.Primary(SessionPhase.Active);
        }

        if (viewTransformEnabled && count >= 2 && d2 > l2 && multiDrawFromDrawOnly && tool.AllowsMultiDraw && simultaneous)
        {
            return SessionPosition.ViewActive;
        }

        return kind == BehaviorKind.Erase
            ? SessionPosition.Erase(SessionPhase.Pending, EraseSource.Tool)
            : SessionPosition.Primary(SessionPhase.Pending);
    }

    internal static SessionPosition? ReconcilePrimary(
        InputSession state,
        int count,
        double d2,
        double l2,
        double c2,
        double x2,
        bool palm,
        bool simultaneous,
        bool canEnterMultiDraw,
        bool multiDrawFromDrawOnly,
        bool viewTransformEnabled,
        in ToolSnapshot tool)
    {
        if (state.Position.Phase == SessionPhase.Pending)
        {
            return ReconcilePending(
                BehaviorKind.Primary,
                count,
                d2,
                l2,
                c2,
                x2,
                palm,
                simultaneous,
                canEnterMultiDraw,
                multiDrawFromDrawOnly,
                viewTransformEnabled,
                tool);
        }

        return count == 0 ? null : SessionPosition.Primary(SessionPhase.Active);
    }

    internal static SessionPosition? ReconcileErase(
        InputSession state,
        int count,
        int touchCount,
        double d2,
        double l2,
        double c2,
        double x2,
        bool palm,
        bool simultaneous,
        bool canEnterMultiDraw,
        bool multiDrawFromDrawOnly,
        bool eraserLocked,
        bool viewTransformEnabled,
        in ToolSnapshot tool)
    {
        if (state.Position.Phase == SessionPhase.Pending)
        {
            if (eraserLocked)
            {
                return SessionPosition.Erase(SessionPhase.Active, state.Position.Source ?? EraseSource.Tool);
            }

            return ReconcilePending(
                BehaviorKind.Erase,
                count,
                d2,
                l2,
                c2,
                x2,
                palm,
                simultaneous,
                canEnterMultiDraw,
                multiDrawFromDrawOnly,
                viewTransformEnabled,
                tool);
        }

        if (state.Position.Source == EraseSource.Palm)
        {
            return touchCount == 0 ? null : SessionPosition.Erase(SessionPhase.Active, EraseSource.Palm);
        }

        return count == 0 ? null : SessionPosition.Erase(SessionPhase.Active, EraseSource.Tool);
    }

    internal static SessionPosition? ReconcileView(
        int count,
        double d2,
        double l2,
        bool palm,
        bool simultaneous,
        in ToolSnapshot tool)
    {
        if (count == 0)
        {
            return null;
        }

        if (count >= 3 && palm && simultaneous && (d2 <= l2 || tool.IsErase))
        {
            return SessionPosition.Erase(SessionPhase.Active, EraseSource.Palm);
        }

        return SessionPosition.ViewActive;
    }

    internal static SessionPosition? ReconcileSelection(
        int count,
        double d2,
        double l2,
        bool selectionMixed,
        bool selectionAllOutside,
        bool palm,
        bool simultaneous,
        bool canEnterMultiDraw,
        bool isPathGesture,
        bool viewTransformEnabled)
    {
        if (count == 0)
        {
            return null;
        }

        if (count >= 3 && selectionMixed)
        {
            return SessionPosition.SelectionActive;
        }

        if (count >= 3 && selectionAllOutside && palm && simultaneous && d2 <= l2)
        {
            return SessionPosition.Erase(SessionPhase.Active, EraseSource.Palm);
        }

        if (count >= 3 && selectionAllOutside && d2 <= l2 && simultaneous)
        {
            return viewTransformEnabled ? SessionPosition.ViewActive : SessionPosition.SelectionActive;
        }

        if (count == 2 && selectionAllOutside && d2 <= l2 && isPathGesture && simultaneous)
        {
            return viewTransformEnabled ? SessionPosition.ViewActive : SessionPosition.SelectionActive;
        }

        if (count >= 2 && selectionAllOutside && d2 > l2 && canEnterMultiDraw && simultaneous)
        {
            return SessionPosition.Primary(SessionPhase.Active);
        }

        return SessionPosition.SelectionActive;
    }
}
