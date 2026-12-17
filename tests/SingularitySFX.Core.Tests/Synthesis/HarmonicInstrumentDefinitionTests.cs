using SingularitySFX.Core.Synthesis;
using Xunit;

namespace SingularitySFX.Core.Tests.Synthesis;

public sealed class HarmonicInstrumentDefinitionTests
{
    [Fact]
    public void Constructor_SnapshotsAndExposesReadOnlySpectrum()
    {
        var source = new List<HarmonicPartial> { new(1, 0.6), new(2, 0.2) };
        var instrument = new HarmonicInstrumentDefinition("Warm brass", source);

        source.Clear();

        Assert.Equal(2, instrument.Partials.Count);
        Assert.Equal(1, instrument.Partials[0].HarmonicNumber);
        Assert.Throws<NotSupportedException>(() =>
            ((IList<HarmonicPartial>)instrument.Partials).Add(new(3, 0.1)));
    }

    [Fact]
    public void CreateRenderRequest_ReusesSpectrumAcrossDifferentPitches()
    {
        var instrument = new HarmonicInstrumentDefinition(
            "Bright reed", [new(1, 0.5), new(2, 0.25), new(3, 0.1)]);
        var renderer = new HarmonicToneRenderer();

        var low = renderer.Render(instrument.CreateRenderRequest(48_000, 220, 0.02));
        var high = renderer.Render(instrument.CreateRenderRequest(48_000, 440, 0.02));

        Assert.Equal(960, low.FrameCount);
        Assert.Equal(960, high.FrameCount);
        Assert.NotEqual(low.Samples.ToArray(), high.Samples.ToArray());
        Assert.Equal(3, instrument.Partials.Count);
    }

    [Fact]
    public void Constructor_RejectsInvalidInstrumentDefinitions()
    {
        Assert.Throws<ArgumentException>(() => new HarmonicInstrumentDefinition(" ", [new(1, 0.5)]));
        Assert.Throws<ArgumentException>(() => new HarmonicInstrumentDefinition("Empty", []));
        Assert.Throws<ArgumentException>(() => new HarmonicInstrumentDefinition("Null", [null!]));
        Assert.Throws<ArgumentException>(() =>
            new HarmonicInstrumentDefinition("Duplicate", [new(1, 0.2), new(1, 0.2)]));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new HarmonicInstrumentDefinition("Invalid amplitude", [new(1, 1.1)]));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new HarmonicInstrumentDefinition("Excessive spectrum", [new(1, 0.7), new(2, 0.4)]));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new HarmonicInstrumentDefinition("Invalid phase", [new(1, 0.5, double.NaN)]));
    }
}
