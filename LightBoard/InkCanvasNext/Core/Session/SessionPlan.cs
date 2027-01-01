using System.Collections.Generic;

namespace InkCanvasNext;

internal readonly record struct PlanStep(InputSession Session, EdgeId Edge, SessionState? To);

internal sealed class TransitionPlan
{
    internal List<PlanStep> Steps { get; } = [];

    internal void Add(InputSession session, EdgeId edge, SessionState? to = null)
    {
        Steps.Add(new(session, edge, to));
    }

    internal void Clear( )
    {
        Steps.Clear( );
    }
}
