namespace InkCanvasNext.Tests;

/// <summary>
/// 会话位置断言辅助：把测试断言集中映射到 InputSession 的位置
/// </summary>
internal static class SessionAssert
{
    internal static bool Idle(InkCanvasNext canvas)
    {
        return canvas.Session is null;
    }

    internal static bool Pending(InkCanvasNext canvas)
    {
        return canvas.Session is { Kind: BehaviorKind.Primary or BehaviorKind.Erase, Phase: SessionPhase.Pending };
    }

    internal static bool Draw(InkCanvasNext canvas)
    {
        return canvas.Session is { Kind: BehaviorKind.Primary, Phase: SessionPhase.Active, Primary.CustomPipeline: false }
            or { Position: { Kind: BehaviorKind.Erase, Phase: SessionPhase.Active, Source: EraseSource.Tool } };
    }

    internal static bool MultiDraw(InkCanvasNext canvas)
    {
        return canvas.Session is { Kind: BehaviorKind.Primary, Phase: SessionPhase.Active, Primary.CustomPipeline: true };
    }

    internal static bool ViewTransform(InkCanvasNext canvas)
    {
        return canvas.Session is { Kind: BehaviorKind.ViewTransform, Phase: SessionPhase.Active };
    }

    internal static bool PalmErase(InkCanvasNext canvas)
    {
        return canvas.IsPalmEraseSession;
    }

    internal static bool Selection(InkCanvasNext canvas)
    {
        return canvas.IsSelectionSession;
    }
}
