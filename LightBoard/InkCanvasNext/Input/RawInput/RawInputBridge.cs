#pragma warning disable CA2000

using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;

using InkCanvasNext.RawInput;

namespace InkCanvasNext;

/// <summary>
/// 把 Raw Input 触点与鼠标帧送入现有合成触点状态机，并屏蔽同一画布的 WPF 原生触摸
/// </summary>
internal sealed class RawInputBridge : IDisposable
{
    private const int ContactIdBase = 100000;

    private static readonly List<RawInputBridge> bridges = [];
    private static readonly Dictionary<RawContactKey, RawInputBridge?> routes = [];
    private static readonly HashSet<RawContactKey> seenKeys = [];
    private static readonly List<(RawContactKey Key, RawInputBridge? Target)> staleRoutes = [];
    private static readonly List<RawMouseDelta> mouseFrame = [];
    private static RawInputCollector? collector;
    private static int collectorRefs;
    private static bool renderingHooked;
    private static int nextContactDeviceId = ContactIdBase;
    private static bool enabled = true;

    private readonly InkCanvasNext owner;
    private readonly Dictionary<RawContactKey, SyntheticTouchDevice> devices = [];
    private readonly List<RawMouseDelta> mouseDeltas = [];
    private Point? cursorAnchor;
    private Point? pendingCursor;
    private bool collectorClosed;
    private bool disposed;

    internal static event EventHandler? EnabledChanged;

    internal static bool Enabled
    {
        get => enabled;
        set
        {
            if (enabled == value)
            {
                return;
            }

            enabled = value;
            EnabledChanged?.Invoke(null, EventArgs.Empty);
        }
    }

    internal bool TouchActive => !disposed && !collectorClosed && collector?.HasTouchScreen == true;

    private bool HasMouseDrag => cursorAnchor is not null && owner.MousePointer.IsDown;

    private RawInputBridge(InkCanvasNext owner)
    {
        this.owner = owner;
    }

    internal static RawInputBridge? TryStart(InkCanvasNext owner)
    {
        if (!Enabled)
        {
            return null;
        }

        var shared = collector ??= RawInputCollector.Start( );
        if (shared is null)
        {
            return null;
        }

        var bridge = new RawInputBridge(owner);
        collectorRefs++;
        bridges.Add(bridge);
        if (!renderingHooked)
        {
            CompositionTarget.Rendering += DrainAll;
            renderingHooked = true;
        }

        return bridge;
    }

    internal bool OwnsNativeTouch(Point positionInOwner)
    {
        if (!TouchActive || PresentationSource.FromVisual(owner) is null)
        {
            return false;
        }

        var screen = owner.PointToScreen(positionInOwner);
        return TryMapScreenPoint(screen, out _);
    }

    internal void BeginMouse(Point position)
    {
        mouseDeltas.Clear( );
        pendingCursor = null;
        cursorAnchor = position;
    }

    internal void MouseMove(Point position)
    {
        pendingCursor = position;
    }

    internal void FlushMouse(Point position)
    {
        pendingCursor = position;
        DeliverMouse( );
        cursorAnchor = position;
        mouseDeltas.Clear( );
    }

    internal void ResetMouse( )
    {
        mouseDeltas.Clear( );
        pendingCursor = null;
        cursorAnchor = null;
    }

    private static void DrainAll(object? o, EventArgs e)
    {
        if (collector is null)
        {
            return;
        }

        var touchClosed = collector.TouchFrames.Completion.IsCompleted;
        if (!touchClosed)
        {
            while (collector.TouchFrames.TryRead(out var frame))
            {
                RouteFrame(frame);
            }
        }

        mouseFrame.Clear( );
        while (collector.MouseFrames.TryRead(out var frame))
        {
            mouseFrame.AddRange(frame.Deltas);
        }

        foreach (var bridge in bridges.ToArray( ))
        {
            if (touchClosed && !bridge.collectorClosed)
            {
                bridge.collectorClosed = true;
                bridge.CloseAllContacts( );
            }

            if (bridge.HasMouseDrag && mouseFrame.Count > 0)
            {
                bridge.mouseDeltas.AddRange(mouseFrame);
            }

            if (bridge.pendingCursor is not null)
            {
                bridge.DeliverMouse( );
            }
        }
    }

    private static void RouteFrame(RawTouchFrame frame)
    {
        // 先更新本帧已在屏触点的位置，再按下新触点，最后抬起未出现的触点，保证后续 Down 读取到最新位置
        seenKeys.Clear( );
        foreach (var sample in frame.Contacts)
        {
            if (!sample.Tip)
            {
                continue;
            }

            var key = new RawContactKey(frame.Device, sample.ContactId);
            seenKeys.Add(key);
            if (routes.TryGetValue(key, out var target)
                && target is not null
                && target.devices.TryGetValue(key, out var device))
            {
                device.ContactSize = ToOwnerSize(target.owner, sample.BoundsSize);
                device.Move(target.owner.PointFromScreen(sample.Position));
            }
        }

        foreach (var sample in frame.Contacts)
        {
            if (!sample.Tip)
            {
                continue;
            }

            var key = new RawContactKey(frame.Device, sample.ContactId);
            if (routes.ContainsKey(key))
            {
                continue;
            }

            var target = FindTarget(sample.Position, out var position);
            routes[key] = target;
            if (target is null)
            {
                continue;
            }

            var created = new SyntheticTouchDevice(target.owner, NextDeviceId( )) { IsTouch = true, ContactSize = ToOwnerSize(target.owner, sample.BoundsSize) };
            target.devices[key] = created;
            created.Down(position);
        }

        staleRoutes.Clear( );
        foreach (var (key, target) in routes)
        {
            if (key.Device == frame.Device && !seenKeys.Contains(key))
            {
                staleRoutes.Add((key, target));
            }
        }

        foreach (var (key, target) in staleRoutes)
        {
            routes.Remove(key);
            target?.EndContact(key);
        }
    }

    private static RawInputBridge? FindTarget(Point screen, out Point position)
    {
        foreach (var bridge in bridges)
        {
            if (bridge.TryMapScreenPoint(screen, out position))
            {
                return bridge;
            }
        }

        position = default;
        return null;
    }

    private static Size ToOwnerSize(InkCanvasNext owner, Size pixelSize)
    {
        var matrix = PresentationSource.FromVisual(owner)?.CompositionTarget?.TransformFromDevice ?? Matrix.Identity;
        return new Size(
            Math.Max(1, pixelSize.Width * matrix.M11),
            Math.Max(1, pixelSize.Height * matrix.M22));
    }

    private static int NextDeviceId( )
    {
        var id = nextContactDeviceId;
        nextContactDeviceId = id >= SyntheticTouchDevice.PenId ? ContactIdBase : id + 1;
        return id;
    }

    private bool TryMapScreenPoint(Point screen, out Point position)
    {
        position = default;
        if (!owner.IsVisible
            || owner.ActualWidth <= 0
            || owner.ActualHeight <= 0
            || PresentationSource.FromVisual(owner) is not HwndSource source)
        {
            return false;
        }

        if (!NativeMethods.IsWindowAtPoint(source.Handle, screen))
        {
            return false;
        }

        position = owner.PointFromScreen(screen);
        if (position.X < 0
            || position.Y < 0
            || position.X >= owner.ActualWidth
            || position.Y >= owner.ActualHeight
            || source.RootVisual is not UIElement root)
        {
            return false;
        }

        var rootPoint = owner.TranslatePoint(position, root);
        var current = root.InputHitTest(rootPoint) as DependencyObject;
        while (current is not null)
        {
            if (ReferenceEquals(current, owner.InkHost))
            {
                return true;
            }

            current = current is Visual visual
                ? VisualTreeHelper.GetParent(visual)
                : LogicalTreeHelper.GetParent(current);
        }

        return false;
    }

    private void EndContact(RawContactKey key)
    {
        if (devices.Remove(key, out var device))
        {
            device.Up(device.Position);
        }
    }

    private void CloseAllContacts( )
    {
        foreach (var key in new List<RawContactKey>(devices.Keys))
        {
            routes.Remove(key);
            EndContact(key);
        }
    }

    private void DeliverMouse( )
    {
        if (pendingCursor is not { } cursor)
        {
            return;
        }

        pendingCursor = null;
        var anchor = cursorAnchor ?? cursor;
        cursorAnchor = cursor;
        if (!owner.MousePointer.IsDown)
        {
            mouseDeltas.Clear( );
            return;
        }

        var points = mouseDeltas.Count > 0
            ? RawMousePath.Distribute(mouseDeltas, anchor, cursor)
            : [];
        if (points.Count == 0)
        {
            points = [cursor];
        }

        var batch = new List<(Point Position, float Pressure)>(points.Count);
        foreach (var point in points)
        {
            batch.Add((point, InkCanvasNext.DefaultPressure));
        }

        mouseDeltas.Clear( );
        owner.MousePointer.MoveBatch(batch, false);
    }

    public void Dispose( )
    {
        if (disposed)
        {
            return;
        }

        disposed = true;
        CloseAllContacts( );
        bridges.Remove(this);
        collectorRefs--;
        if (collectorRefs > 0)
        {
            return;
        }

        if (renderingHooked)
        {
            CompositionTarget.Rendering -= DrainAll;
            renderingHooked = false;
        }

        collector?.Dispose( );
        collector = null;
        collectorRefs = 0;
        routes.Clear( );
    }
}
