using SingularitySFX.Core.Synthesis;
using Xunit;

namespace SingularitySFX.Core.Tests.Synthesis;

public sealed class PluckedStringControlRendererTests
{
    private static PluckedStringPerformance Instrument(double position = 0.2, double displacement = 0.003, double amplitude = 0.8) =>
        new(48_000, 0.25, 0.65, 70, 0.0005, position, displacement, 1.5, amplitude);

    private static PerformanceControlEvent Event(long frame, long sequence, string id, double value, string unit = "1") =>
        new(frame, sequence, id, value, unit);

    private static PerformanceControlStream Stream(params PerformanceControlEvent[] events) =>
        new(1, 48_000, 12_000, "string.instrument", "rev-1", events);

    [Fact]
    public void TriggerRendersAtTheDeclaredFrameAndLeavesLeadingSilence()
    {
        var rendered = new PluckedStringControlRenderer().Render(
            Stream(Event(2_400, 0, PluckedStringControlRenderer.TriggerControlId, 1)),
            Instrument());

        Assert.All(rendered.Samples.Span[..2_400].ToArray(), sample => Assert.Equal(0, sample));
        Assert.Contains(rendered.Samples.Span[2_400..].ToArray(), sample => sample != 0);
    }

    [Fact]
    public void ControlsAtSameFrameApplyInSequenceOrderBeforeTrigger()
    {
        var controlFirst = new PluckedStringControlRenderer().Render(Stream(
            Event(0, 0, PluckedStringControlRenderer.PositionControlId, 0.35),
            Event(0, 1, PluckedStringControlRenderer.TriggerControlId, 1)), Instrument());

        var triggerFirst = new PluckedStringControlRenderer().Render(Stream(
            Event(0, 0, PluckedStringControlRenderer.TriggerControlId, 1),
            Event(0, 1, PluckedStringControlRenderer.PositionControlId, 0.35)), Instrument());

        Assert.False(controlFirst.Samples.Span.SequenceEqual(triggerFirst.Samples.Span));
    }

    [Fact]
    public void MultipleTriggersProduceRepeatableOverlappingPlucks()
    {
        var stream = Stream(
            Event(0, 0, PluckedStringControlRenderer.TriggerControlId, 1),
            Event(3_000, 1, PluckedStringControlRenderer.DisplacementControlId, 0.006, "m"),
            Event(3_000, 2, PluckedStringControlRenderer.TriggerControlId, 1));

        var renderer = new PluckedStringControlRenderer();
        var first = renderer.Render(stream, Instrument());
        var second = renderer.Render(stream, Instrument());

        Assert.Equal(first.Samples.ToArray(), second.Samples.ToArray());
        Assert.Contains(first.Samples.Span[3_000..].ToArray(), sample => sample != 0);
    }

    [Fact]
    public void NoTriggerProducesSilence()
    {
        var rendered = new PluckedStringControlRenderer().Render(
            Stream(Event(10, 0, PluckedStringControlRenderer.PositionControlId, 0.4)),
            Instrument());

        Assert.All(rendered.Samples.ToArray(), sample => Assert.Equal(0, sample));
    }

    [Fact]
    public void StreamAndInstrumentSampleRatesMustMatch()
    {
        var instrument = new PluckedStringPerformance(44_100, 0.25, 0.65, 70, 0.0005, 0.2, 0.003, 1.5);
        Assert.Throws<ArgumentException>(() =>
            new PluckedStringControlRenderer().Render(Stream(), instrument));
    }

    [Theory]
    [InlineData("pluck.unknown", 1, "1")]
    [InlineData("pluck.position", 0, "1")]
    [InlineData("pluck.position", 1, "1")]
    [InlineData("pluck.displacement", 0, "m")]
    [InlineData("pluck.amplitude", 1.1, "1")]
    [InlineData("pluck.trigger", 0.5, "1")]
    [InlineData("pluck.position", 0.4, "m")]
    public void UnsupportedOrInvalidControlsAreRejected(string id, double value, string unit)
    {
        Assert.ThrowsAny<ArgumentException>(() =>
            new PluckedStringControlRenderer().Render(
                Stream(Event(0, 0, id, value, unit)), Instrument()));
    }
}
