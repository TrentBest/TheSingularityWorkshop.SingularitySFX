using SingularitySFX.Core.Synthesis;
using Xunit;

namespace SingularitySFX.Core.Tests.Synthesis;

public sealed class PerformanceControlStreamTests
{
    private static PerformanceControlEvent Event(long frame, long sequence, string control = "pluck.displacement", double value = 0.01, string unit = "m") =>
        new(frame, sequence, control, value, unit);

    [Fact]
    public void StreamSnapshotsOrderedEventsAndRetainsInstrumentRevision()
    {
        var events = new List<PerformanceControlEvent> { Event(0, 0), Event(120, 1, "pluck.position", 0.25, "1") };
        var stream = new PerformanceControlStream(1, 48_000, 48_000, "string.instrument", "rev-7", events);

        events.Clear();

        Assert.Equal("string.instrument", stream.InstrumentId);
        Assert.Equal("rev-7", stream.InstrumentRevision);
        Assert.Equal(48_000, stream.FrameCount);
        Assert.Equal(2, stream.Events.Count);
        Assert.Equal(120, stream.Events[1].FrameOffset);
    }

    [Fact]
    public void MultipleControlsAtOneFrameHaveExplicitSequenceOrder()
    {
        var stream = new PerformanceControlStream(1, 48_000, 1_000, "one-person-band.horn", "rev-1",
        [
            Event(12, 4, "horn.valve", 1, "state"),
            Event(12, 5, "horn.breath", 0.7, "1")
        ]);

        Assert.Equal(new long[] { 4, 5 }, stream.Events.Select(item => item.Sequence));
    }

    [Fact]
    public void EventsMustBeMonotonicAndSequenceNumbersMustIncrease()
    {
        Assert.Throws<ArgumentException>(() => new PerformanceControlStream(1, 48_000, 1_000, "instrument", "rev",
            [Event(20, 0), Event(10, 1)]));
        Assert.Throws<ArgumentException>(() => new PerformanceControlStream(1, 48_000, 1_000, "instrument", "rev",
            [Event(10, 2), Event(10, 2)]));
    }

    [Fact]
    public void EventsOutsideStreamAreRejected()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new PerformanceControlStream(1, 48_000, 100, "instrument", "rev",
            [Event(100, 0)]));
    }

    [Fact]
    public void InvalidIdentityTimebaseAndNonFiniteValuesAreRejected()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new PerformanceControlStream(0, 48_000, 100, "instrument", "rev", []));
        Assert.Throws<ArgumentException>(() => new PerformanceControlStream(1, 48_000, 100, "", "rev", []));
        Assert.Throws<ArgumentException>(() => new PerformanceControlStream(1, 48_000, 100, "instrument", "", []));
        Assert.Throws<ArgumentOutOfRangeException>(() => Event(0, 0, value: double.NaN));
        Assert.Throws<ArgumentException>(() => Event(0, 0, unit: ""));
    }
}
