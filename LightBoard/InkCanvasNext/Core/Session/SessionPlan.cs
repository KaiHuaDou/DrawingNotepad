using System.Collections.Generic;

namespace InkCanvasNext;

internal readonly record struct PlanStep(InputSession Session, EdgeId Edge, SessionState? To, InputSession? Target);

internal sealed class TransitionPlan
{
    internal List<PlanStep> Steps { get; } = [];

    internal void Add(InputSession session, EdgeId edge, SessionState? to = null, InputSession? target = null)
    {
        Steps.Add(new(session, edge, to, target));
    }

    internal void Clear( )
    {
        Steps.Clear( );
    }
}
