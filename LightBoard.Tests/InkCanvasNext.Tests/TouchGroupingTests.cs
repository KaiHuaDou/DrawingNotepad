using System.Diagnostics;
using System.Windows;

namespace InkCanvasNext.Tests;

/// <summary>落指批次的位置分组纯函数</summary>
public class TouchGroupingTests
{
    private static readonly Point Origin = new(100, 100);

    [Fact]
    public void CollectBatch_UnmovedNonPalmWithinWindow_ReturnsLandingOrder( )
    {
        var contacts = new OrderedDictionary<int, TouchContact>
        {
            [1] = Contact(Origin, 0),
            [2] = Contact(new Point(Origin.X + 10, Origin.Y), 50),
            [3] = Contact(new Point(Origin.X + 20, Origin.Y), 80),
            [4] = Contact(Origin, 60, TouchKind.Palm),
            [5] = Contact(Origin, 70, maxMove2: 1000)
        };

        var batch = TouchGrouping.CollectBatch(contacts, 3, 100, 144);

        Assert.Equal([1, 2, 3], batch);
    }

    [Fact]
    public void CollectBatch_OutsideWindow_ExcludesOlderContacts( )
    {
        var contacts = new OrderedDictionary<int, TouchContact>
        {
            [1] = Contact(Origin, 0),
            [2] = Contact(Origin, 150)
        };

        var batch = TouchGrouping.CollectBatch(contacts, 2, 100, 144);

        Assert.Equal([2], batch);
    }

    [Fact]
    public void CollectBatch_WindowDisabled_ReturnsEmpty( )
    {
        var contacts = new OrderedDictionary<int, TouchContact>
        {
            [1] = Contact(Origin, 0),
            [2] = Contact(Origin, 10)
        };

        var batch = TouchGrouping.CollectBatch(contacts, 2, 0, 144);

        Assert.Empty(batch);
    }

    [Fact]
    public void ResolveTarget_FirstFingersIgnorePosition_JoinsFirstGroup( )
    {
        var contacts = CreateContacts(1, 2, 3);
        var batch = new List<int> { 1, 2, 3 };

        Assert.Equal(1, TouchGrouping.ResolveTarget(contacts, batch, 2, 100, 3));
        Assert.Equal(1, TouchGrouping.ResolveTarget(contacts, batch, 3, 100, 3));
    }

    [Fact]
    public void ResolveTarget_FirstFinger_ReturnsNewGroup( )
    {
        var contacts = CreateContacts(1, 2);
        var batch = new List<int> { 1, 2 };

        Assert.Equal(-1, TouchGrouping.ResolveTarget(contacts, batch, 1, 100, 3));
    }

    [Fact]
    public void ResolveTarget_AfterIgnoreLimit_JoinsNearestWithinDistance( )
    {
        var contacts = new OrderedDictionary<int, TouchContact>
        {
            [1] = Contact(Origin, 0),
            [2] = Contact(new Point(Origin.X + 500, Origin.Y), 10),
            [3] = Contact(new Point(Origin.X + 490, Origin.Y), 20)
        };
        var batch = new List<int> { 1, 2, 3 };

        Assert.Equal(2, TouchGrouping.ResolveTarget(contacts, batch, 3, 100, 2));
    }

    [Fact]
    public void ResolveTarget_BeyondDistance_ReturnsNewGroup( )
    {
        var contacts = new OrderedDictionary<int, TouchContact>
        {
            [1] = Contact(Origin, 0),
            [2] = Contact(new Point(Origin.X + 20, Origin.Y), 10)
        };
        var batch = new List<int> { 1, 2 };

        Assert.Equal(-1, TouchGrouping.ResolveTarget(contacts, batch, 2, 100, 1));
    }

    [Fact]
    public void ResolveTarget_ThresholdEqualDistance_JoinsGroup( )
    {
        var contacts = new OrderedDictionary<int, TouchContact>
        {
            [1] = Contact(Origin, 0),
            [2] = Contact(new Point(Origin.X + 10, Origin.Y), 10)
        };
        var batch = new List<int> { 1, 2 };

        Assert.Equal(1, TouchGrouping.ResolveTarget(contacts, batch, 2, 100, 1));
    }

    [Fact]
    public void ResolveTarget_EqualDistance_TakesEarlierContact( )
    {
        var contacts = new OrderedDictionary<int, TouchContact>
        {
            [1] = Contact(new Point(Origin.X - 5, Origin.Y), 0),
            [2] = Contact(new Point(Origin.X + 5, Origin.Y), 10),
            [3] = Contact(Origin, 20)
        };
        var batch = new List<int> { 1, 2, 3 };

        Assert.Equal(1, TouchGrouping.ResolveTarget(contacts, batch, 3, 100, 1));
    }

    private static OrderedDictionary<int, TouchContact> CreateContacts(params int[] ids)
    {
        var contacts = new OrderedDictionary<int, TouchContact>( );
        for (var i = 0; i < ids.Length; i++)
        {
            contacts[ids[i]] = Contact(new Point(Origin.X + i * 1000, Origin.Y), i * 10);
        }

        return contacts;
    }

    private static TouchContact Contact(Point position, double offsetMs, TouchKind kind = TouchKind.Finger, double maxMove2 = 0)
    {
        return new TouchContact(null!, position, default, kind, position, (long) (offsetMs * Stopwatch.Frequency / 1000), maxMove2);
    }
}
