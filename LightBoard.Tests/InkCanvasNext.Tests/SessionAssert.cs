namespace InkCanvasNext.Tests;

/// <summary>
/// 会话位置断言辅助：读取调试快照的全部会话并映射为首个会话的位置
/// </summary>
internal static class SessionAssert
{
    internal static bool Idle(InkCanvasNext canvas)
    {
        return canvas.CaptureDebugSnapshot( ).Sessions.Length == 0;
    }

    internal static bool Pending(InkCanvasNext canvas)
    {
        return First(canvas) is { Position: { Kind: BehaviorKind.Primary or BehaviorKind.Erase, Phase: SessionPhase.Pending } };
    }

    internal static bool Draw(InkCanvasNext canvas)
    {
        return First(canvas) is
        {
            Position: { Kind: BehaviorKind.Primary, Phase: SessionPhase.Active },
            Primary.CustomPipeline: false
        }
        or
        {
            Position: { Kind: BehaviorKind.Erase, Phase: SessionPhase.Active, Source: EraseSource.Tool }
        };
    }

    internal static bool MultiDraw(InkCanvasNext canvas)
    {
        return First(canvas) is
        {
            Position: { Kind: BehaviorKind.Primary, Phase: SessionPhase.Active },
            Primary.CustomPipeline: true
        };
    }

    internal static bool ViewTransform(InkCanvasNext canvas)
    {
        return First(canvas) is { Position: { Kind: BehaviorKind.ViewTransform, Phase: SessionPhase.Active } };
    }

    internal static bool PalmErase(InkCanvasNext canvas)
    {
        foreach (var session in canvas.CaptureDebugSnapshot( ).Sessions)
        {
            if (session.Position.IsPalmErase)
            {
                return true;
            }
        }

        return false;
    }

    internal static bool Selection(InkCanvasNext canvas)
    {
        return canvas.IsSelectionSession;
    }

    private static DebugSessionSnapshot? First(InkCanvasNext canvas)
    {
        var sessions = canvas.CaptureDebugSnapshot( ).Sessions;
        return sessions.Length == 0 ? null : sessions[0];
    }
}
