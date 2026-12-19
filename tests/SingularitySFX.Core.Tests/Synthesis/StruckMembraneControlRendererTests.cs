using SingularitySFX.Core.Synthesis;
using Xunit;

namespace SingularitySFX.Core.Tests.Synthesis;

public sealed class StruckMembraneControlRendererTests
{
    private static StruckMembraneInstrumentDefinition Instrument(string revision = "rev-1") =>
        new("drumhead.floor-tom", revision, 0.18, 500, 0.5, 0.7);

    private static PerformanceControlEvent Event(long frame, long sequence, string id, double value, string unit = "1") =>
        new(frame, sequence, id, value, unit);

    private static PerformanceControlStream Stream(params PerformanceControlEvent[] events) =>
        new(1, 48_000, 19_200, "drumhead.floor-tom", "rev-1", events);

    [Fact]
    public void TriggerProducesAFrameAlignedMembraneStrike()
    {
        var rendered = new StruckMembraneControlRenderer().Render(
            Stream(Event(1_200, 0, StruckMembraneControlRenderer.TriggerControlId, 1)), Instrument());
        Assert.All(rendered.Samples.Span[..1_200].ToArray(), sample => Assert.Equal(0f, sample));
        Assert.Contains(rendered.Samples.Span[1_200..].ToArray(), sample => sample != 0f);
    }

    [Fact]
    public void SameFrameControlsAreAppliedInSequenceOrder()
    {
        var renderer = new StruckMembraneControlRenderer();
        var before = renderer.Render(Stream(
            Event(0, 0, StruckMembraneControlRenderer.PositionControlId, 0.7),
            Event(0, 1, StruckMembraneControlRenderer.TriggerControlId, 1)), Instrument());
        var after = renderer.Render(Stream(
            Event(0, 0, StruckMembraneControlRenderer.TriggerControlId, 1),
            Event(0, 1, StruckMembraneControlRenderer.PositionControlId, 0.7)), Instrument());
        Assert.False(before.Samples.Span.SequenceEqual(after.Samples.Span));
    }

    [Fact]
    public void RepeatedTriggersAccumulateDeterministically()
    {
        var stream = Stream(
            Event(0, 0, StruckMembraneControlRenderer.TriggerControlId, 1),
            Event(6_000, 1, StruckMembraneControlRenderer.AmplitudeControlId, 0.4),
            Event(6_000, 2, StruckMembraneControlRenderer.TriggerControlId, 1));
        var renderer = new StruckMembraneControlRenderer();
        Assert.Equal(renderer.Render(stream, Instrument()).Samples.ToArray(),
            renderer.Render(stream, Instrument()).Samples.ToArray());
    }

    [Fact]
    public void NoTriggerReturnsSilence()
    {
        var rendered = new StruckMembraneControlRenderer().Render(
            Stream(Event(0, 0, StruckMembraneControlRenderer.PositionControlId, 0.6)), Instrument());
        Assert.All(rendered.Samples.ToArray(), sample => Assert.Equal(0f, sample));
    }

    [Fact]
    public void InstrumentIdentityAndRevisionMustMatch()
    {
        Assert.Throws<ArgumentException>(() => new StruckMembraneControlRenderer().Render(Stream(), Instrument("rev-2")));
    }

    [Fact]
    public void MeasuredAndCalibratedDefinitionsRequireEvidenceReferences()
    {
        Assert.Throws<ArgumentNullException>(() => new StruckMembraneInstrumentDefinition(
            "drumhead.floor-tom", "rev-1", 0.18, 500, 0.5, 0.7,
            parameterProvenance: InstrumentParameterProvenance.Measured));
        Assert.Throws<ArgumentException>(() => new StruckMembraneInstrumentDefinition(
            "drumhead.floor-tom", "rev-1", 0.18, 500, 0.5, 0.7,
            parameterProvenance: InstrumentParameterProvenance.Estimated,
            provenanceReference: "should-not-be-claimed"));
        var measured = new StruckMembraneInstrumentDefinition(
            "drumhead.floor-tom", "rev-1", 0.18, 500, 0.5, 0.7,
            parameterProvenance: InstrumentParameterProvenance.Measured,
            provenanceReference: "measurement-set:lab-2026-01");
        Assert.Equal(InstrumentParameterProvenance.Measured, measured.ParameterProvenance);
    }

    [Theory]
    [InlineData("membrane.unknown", 1, "1")]
    [InlineData("membrane.strike.position", -0.1, "1")]
    [InlineData("membrane.strike.position", 1.1, "1")]
    [InlineData("membrane.strike.amplitude", 1.1, "1")]
    [InlineData("membrane.strike.trigger", 0.5, "1")]
    [InlineData("membrane.strike.angle", 0.2, "1")]
    public void InvalidControlsAreRejected(string id, double value, string unit)
    {
        Assert.ThrowsAny<ArgumentException>(() =>
            new StruckMembraneControlRenderer().Render(Stream(Event(0, 0, id, value, unit)), Instrument()));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(2)]
    public void UnknownInstrumentSchemaVersionsAreRejected(int schemaVersion)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new StruckMembraneInstrumentDefinition("drumhead.floor-tom", "rev-1", 0.18, 500, 0.5, 0.7,
                schemaVersion: schemaVersion));
    }
}
