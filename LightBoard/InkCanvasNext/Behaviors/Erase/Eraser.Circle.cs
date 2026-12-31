using System;
using System.Collections.Generic;
using System.Windows;

namespace InkCanvasNext;

internal readonly record struct EraserCircle(Point Center, double Radius)
{
    internal bool Within(Point point, double threshold)
    {
        var limit = Radius + threshold;
        return Geometry2D.Distance2(point, Center) < limit * limit;
    }

    internal double DistanceTo(Point point)
    {
        return Math.Max(0, Geometry2D.Distance(Center, point) - Radius);
    }
}

// 橡皮圆几何：面积擦的圆心、半径与加入目标查询
public partial class InkCanvasNext
{
    private double MaxEraserDiameter => Math.Max(EraserParameters.DiameterMin, ViewportSize.Height / 2);

    private EraserCircle ResolveEraserCircle(InputSession session)
    {
        return ResolveEraserCircle(session.Contacts, session.Erase);
    }

    private EraserCircle ResolveEraserCircle(OrderedDictionary<int, TouchContact> contacts, EraseState? erase)
    {
        var (fingers, palms) = contacts.CountTouches( );
        if (palms > 0)
        {
            var geometry = GetPalmGeometry(erase ?? new EraseState( ), contacts);
            var palmDiameter = erase is { AreaEraseCycle: true, FrozenPalmDiameter: > 0 }
                ? erase.FrozenPalmDiameter
                : geometry.RawDiameter;
            return new(geometry.Center, palmDiameter / 2);
        }

        if (fingers == 0)
        {
            return default;
        }

        var (center, envelopeRadius) = contacts.GetEnvelopeCircle( );
        var diameter = fingers == 1
            ? Math.Min(EraserDiameter, MaxEraserDiameter)
            : Math.Clamp(
                Math.Max(EraserDiameter, envelopeRadius * 2 + options.Eraser.PalmExtra),
                EraserParameters.DiameterMin,
                MaxEraserDiameter);
        return new(center, diameter / 2);
    }

    private EraserCircle ResolveCandidateCircle(int id, TouchContact contact)
    {
        var contacts = new OrderedDictionary<int, TouchContact>
        {
            [id] = contact
        };
        return ResolveEraserCircle(contacts, null);
    }

    private bool IsAreaEraserSession(InputSession session)
    {
        if (session.Position.Kind != BehaviorKind.Erase || session.Contacts.Count == 0)
        {
            return false;
        }

        if (session.Position.IsPalmErase)
        {
            return true;
        }

        return session.Position.IsToolErase
            && Snapshot.Mode == InkCanvasNextMode.EraseArea
            && session.Erase is not { ToolMismatch: true };
    }

    private InputSession? FindAreaEraserTarget(int id, TouchContact contact)
    {
        var candidate = ResolveCandidateCircle(id, contact);
        var threshold = Math.Max(options.EraserJoinDistance, candidate.Radius);
        var bestDistance = double.MaxValue;
        InputSession? best = null;

        foreach (var session in sessions.All)
        {
            if (!IsAreaEraserSession(session))
            {
                continue;
            }

            var circle = ResolveEraserCircle(session);
            if (!circle.Within(contact.Position, threshold))
            {
                continue;
            }

            var distance = circle.DistanceTo(contact.Position);
            if (distance < bestDistance)
            {
                bestDistance = distance;
                best = session;
            }
        }

        return best;
    }
}
