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
internal sealed partial class RawInputBridge : IDisposable
{
    private const int ContactIdBase = 100000;

    private static readonly List<RawInputBridge> bridges = [];
    private static readonly Dictionary<RawContactKey, RawInputBridge?> routes = [];
    private static readonly HashSet<RawContactKey> seenKeys = [];
    private static readonly List<(RawContactKey Key, RawInputBridge? Target)> staleRoutes = [];
    private static RawInputCollector? collector;
    private static int collectorRefs;
    private static bool renderingHooked;
    private static int nextContactDeviceId = ContactIdBase;
    private readonly InkCanvasNext owner;
    private readonly Dictionary<RawContactKey, SyntheticTouchDevice> devices = [];
    private readonly Dictionary<RawContactKey, List<(Point Position, float Pressure)>> pending = [];
    private readonly List<KeyValuePair<RawContactKey, List<(Point Position, float Pressure)>>> flushList = [];
    private bool collectorClosed;
    private bool disposed;

    internal static event EventHandler? EnabledChanged;

    internal static bool Enabled
    {
        get;
        set
        {
            if (field == value)
            {
                return;
            }

            field = value;
            EnabledChanged?.Invoke(null, EventArgs.Empty);
        }
    } = true;

    internal bool TouchActive => !disposed && !collectorClosed && collector?.HasTouchScreen == true;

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

        DrainMouse( );

        foreach (var bridge in bridges.ToArray( ))
        {
            if (touchClosed && !bridge.collectorClosed)
            {
                bridge.collectorClosed = true;
                bridge.CloseAllContacts( );
            }

            bridge.FlushPending( );
        }
    }

    private static void RouteFrame(RawTouchFrame frame)
    {
        // 先攒本帧在屏触点的移动，遇到按下或抬起前先结清待投递移动，再按下新触点、抬起未出现的触点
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
                target.PendingPoints(key).Add((target.owner.PointFromScreen(sample.Position), InkCanvasNext.DefaultPressure));
            }
        }

        staleRoutes.Clear( );
        foreach (var (key, target) in routes)
        {
            if (key.Device == frame.Device && !seenKeys.Contains(key))
            {
                staleRoutes.Add((key, target));
            }
        }

        var hasNewContact = false;
        foreach (var sample in frame.Contacts)
        {
            if (sample.Tip && !routes.ContainsKey(new RawContactKey(frame.Device, sample.ContactId)))
            {
                hasNewContact = true;
                break;
            }
        }

        if (hasNewContact || staleRoutes.Count > 0)
        {
            foreach (var bridge in bridges)
            {
                bridge.FlushPending( );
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

        foreach (var (key, target) in staleRoutes)
        {
            routes.Remove(key);
            target?.EndContact(key);
        }
    }

    private List<(Point Position, float Pressure)> PendingPoints(RawContactKey key)
    {
        if (!pending.TryGetValue(key, out var points))
        {
            points = [];
            pending[key] = points;
        }

        return points;
    }

    private void FlushPending( )
    {
        if (pending.Count == 0)
        {
            return;
        }

        flushList.Clear( );
        flushList.AddRange(pending);

        pending.Clear( );
        foreach (var entry in flushList)
        {
            if (entry.Value.Count > 0 && devices.TryGetValue(entry.Key, out var device) && device.IsDown)
            {
                device.MoveBatch(entry.Value, false);
            }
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
        pending.Clear( );
        foreach (var key in new List<RawContactKey>(devices.Keys))
        {
            routes.Remove(key);
            EndContact(key);
        }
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
