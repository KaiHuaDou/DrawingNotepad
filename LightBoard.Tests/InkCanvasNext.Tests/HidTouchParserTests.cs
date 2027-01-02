namespace InkCanvasNext.Tests;

public class HidTouchParserTests
{
    [Fact]
    public void MergeSlotSample_ReportOmitsLink_KeepsPreviousContact( )
    {
        var previous = Sample(2, 200, 300);

        var merged = HidTouchParser.MergeSlotSample(previous, readButtons: false, tip: false, sample: null);

        Assert.Equal(previous, merged);
    }

    [Fact]
    public void MergeSlotSample_TipLiftedInReport_ClearsSlot( )
    {
        var previous = Sample(2, 200, 300);

        var merged = HidTouchParser.MergeSlotSample(previous, readButtons: true, tip: false, sample: null);

        Assert.Null(merged);
    }

    [Fact]
    public void MergeSlotSample_TipDownWithoutPosition_KeepsPreviousSample( )
    {
        var previous = Sample(1, 120, 140);

        var merged = HidTouchParser.MergeSlotSample(previous, readButtons: true, tip: true, sample: null);

        Assert.Equal(previous, merged);
    }

    [Fact]
    public void MergeSlotSample_NewSampleArrived_ReplacesPosition( )
    {
        var previous = Sample(1, 120, 140);
        var current = Sample(1, 150, 180);

        var merged = HidTouchParser.MergeSlotSample(previous, readButtons: true, tip: true, sample: current);

        Assert.Equal(current, merged);
    }

    [Fact]
    public void CollectActiveContacts_DuplicateContactId_ReturnsEachContactOnce( )
    {
        RawTouchSample?[] slots =
        [
            Sample(5, 100, 100),
            Sample(5, 105, 105),
            null,
            Sample(9, 400, 300)
        ];

        var contacts = HidTouchParser.CollectActiveContacts(slots);

        Assert.Equal(2, contacts.Length);
        Assert.Equal(5, contacts[0].ContactId);
        Assert.Equal(9, contacts[1].ContactId);
    }

    [Fact]
    public void Slots_AlternatingReportIds_PreservesContactsUntilExplicitLift( )
    {
        RawTouchSample?[] slots = [null, null];
        var link0First = Sample(1, 100, 100);
        var link1First = Sample(2, 500, 500);

        slots[0] = HidTouchParser.MergeSlotSample(slots[0], readButtons: true, tip: true, sample: link0First);
        slots[1] = HidTouchParser.MergeSlotSample(slots[1], readButtons: false, tip: false, sample: null);
        Assert.Single(HidTouchParser.CollectActiveContacts(slots));

        slots[1] = HidTouchParser.MergeSlotSample(slots[1], readButtons: true, tip: true, sample: link1First);
        slots[0] = HidTouchParser.MergeSlotSample(slots[0], readButtons: false, tip: false, sample: null);
        var bothActive = HidTouchParser.CollectActiveContacts(slots);
        Assert.Equal(2, bothActive.Length);

        slots[1] = HidTouchParser.MergeSlotSample(slots[1], readButtons: true, tip: false, sample: null);
        slots[0] = HidTouchParser.MergeSlotSample(slots[0], readButtons: false, tip: false, sample: null);
        var onlyFirst = HidTouchParser.CollectActiveContacts(slots);
        var item = Assert.Single(onlyFirst);
        Assert.Equal(1, item.ContactId);
    }

    [Fact]
    public void ToSignedValue_SignedBitWidths_ExtendsNegativeValue( )
    {
        Assert.Equal(-50, HidTouchParser.ToSignedValue(0xFFCEu, 16));
        Assert.Equal(120, HidTouchParser.ToSignedValue(0x0078u, 16));
        Assert.Equal(-50, HidTouchParser.ToSignedValue(0xFFFFFFCEu, 32));
    }

    private static RawTouchSample Sample(int id, double x, double y)
    {
        return new RawTouchSample(id, x, y, 1, 1, true, true, 0);
    }
}
