using SingularitySFX.Core.Synthesis;
using Xunit;

namespace SingularitySFX.Core.Tests.Synthesis;

public sealed class PluckedStringInstrumentDefinitionTests
{
    [Fact]
    public void Definition_CreatesPerformanceFromVersionedPhysicalParameters()
    {
        var definition = new PluckedStringInstrumentDefinition(
            "workshop.violin.g-string", "rev-3", 0.33, 70, 0.0005, 1.8, 0.22, 0.0015,
            0.8, InstrumentParameterProvenance.Measured, "measurement-set:lab-string-2026-04");

        var performance = definition.CreatePerformance(48_000, 0.25);

        Assert.Equal("workshop.violin.g-string", definition.InstrumentId);
        Assert.Equal("rev-3", definition.Revision);
        Assert.Equal(PluckedStringInstrumentDefinition.CurrentSchemaVersion, definition.SchemaVersion);
        Assert.Equal(0.33, performance.SpeakingLengthMeters);
        Assert.Equal(70, performance.TensionNewtons);
        Assert.Equal(0.0005, performance.LinearDensityKilogramsPerMeter);
        Assert.Equal(0.22, performance.PluckPositionFraction);
        Assert.Equal(0.0015, performance.DisplacementMeters);
        Assert.Equal(0.8, performance.Amplitude);
    }

    [Fact]
    public void Definition_OverridesOnlyRequestedPerformanceControls()
    {
        var definition = new PluckedStringInstrumentDefinition(
            "string.a", "1", 0.65, 70, 0.0005, 2, 0.25, 0.002, 0.75);

        var performance = definition.CreatePerformance(48_000, 0.1, pluckPositionFraction: 0.4);

        Assert.Equal(0.4, performance.PluckPositionFraction);
        Assert.Equal(0.002, performance.DisplacementMeters);
        Assert.Equal(0.75, performance.Amplitude);
    }

    [Fact]
    public void Constructor_RequiresValidIdentityPhysicalParametersAndProvenance()
    {
        Assert.Throws<ArgumentException>(() =>
            new PluckedStringInstrumentDefinition(" ", "1", 0.65, 70, 0.0005, 2, 0.25, 0.002));
        Assert.Throws<ArgumentException>(() =>
            new PluckedStringInstrumentDefinition("string.a", " ", 0.65, 70, 0.0005, 2, 0.25, 0.002));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new PluckedStringInstrumentDefinition("string.a", "1", 0, 70, 0.0005, 2, 0.25, 0.002));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new PluckedStringInstrumentDefinition("string.a", "1", 0.65, double.NaN, 0.0005, 2, 0.25, 0.002));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new PluckedStringInstrumentDefinition("string.a", "1", 0.65, 70, 0.0005, 2, 1, 0.002));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new PluckedStringInstrumentDefinition("string.a", "1", 0.65, 70, 0.0005, 2, 0.25, 0.002, 1.1));
        Assert.Throws<ArgumentNullException>(() =>
            new PluckedStringInstrumentDefinition("string.a", "1", 0.65, 70, 0.0005, 2, 0.25, 0.002,
                parameterProvenance: InstrumentParameterProvenance.Measured));
        Assert.Throws<ArgumentException>(() =>
            new PluckedStringInstrumentDefinition("string.a", "1", 0.65, 70, 0.0005, 2, 0.25, 0.002,
                provenanceReference: "not-allowed-for-estimated"));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new PluckedStringInstrumentDefinition("string.a", "1", 0.65, 70, 0.0005, 2, 0.25, 0.002,
                parameterProvenance: (InstrumentParameterProvenance)99));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(2)]
    public void Constructor_RejectsUnsupportedSchemaVersions(int schemaVersion)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new PluckedStringInstrumentDefinition(
                "string.a", "1", 0.65, 70, 0.0005, 2, 0.25, 0.002,
                schemaVersion: schemaVersion));
    }

    [Fact]
    public void ControlRenderer_RequiresStreamIdentityAndRevisionToMatchDefinition()
    {
        var definition = new PluckedStringInstrumentDefinition(
            "string.a", "rev-2", 0.65, 70, 0.0005, 2, 0.25, 0.002);
        var renderer = new PluckedStringControlRenderer();
        var matching = new PerformanceControlStream(1, 48_000, 4_800, "string.a", "rev-2", [
            new PerformanceControlEvent(0, 0, PluckedStringControlRenderer.TriggerControlId, 1, "1")
        ]);
        var wrongIdentity = new PerformanceControlStream(1, 48_000, 4_800, "string.b", "rev-2", []);
        var wrongRevision = new PerformanceControlStream(1, 48_000, 4_800, "string.a", "rev-1", []);

        var rendered = renderer.Render(matching, definition);

        Assert.Equal(4_800, rendered.FrameCount);
        Assert.Contains(rendered.Samples.ToArray(), sample => sample != 0);
        Assert.Throws<ArgumentException>(() => renderer.Render(wrongIdentity, definition));
        Assert.Throws<ArgumentException>(() => renderer.Render(wrongRevision, definition));
    }
}
