using SingularitySFX.Core.Synthesis;
using Xunit;

namespace SingularitySFX.Core.Tests.Synthesis;

public sealed class RenderedSignalImportTests
{
    [Fact]
    public void FromSamples_CopiesInputAndPreservesExplicitMonoMetadata()
    {
        var input = new[] { 0.25f, -0.5f, 0.75f };

        var signal = RenderedSignal.FromSamples(48_000, input);

        input[0] = 1f;
        Assert.Equal(48_000, signal.SampleRateHz);
        Assert.Equal(1, signal.ChannelCount);
        Assert.Equal(3, signal.FrameCount);
        Assert.Equal(3d / 48_000d, signal.DurationSeconds, precision: 12);
        Assert.Equal(new[] { 0.25f, -0.5f, 0.75f }, signal.Samples.ToArray());
    }

    [Theory]
    [InlineData(7_999)]
    [InlineData(192_001)]
    public void FromSamples_RejectsUnsupportedSampleRates(int sampleRateHz)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            RenderedSignal.FromSamples(sampleRateHz, new float[] { 0.1f }));
    }

    [Fact]
    public void FromSamples_RejectsEmptyInput()
    {
        Assert.Throws<ArgumentException>(() =>
            RenderedSignal.FromSamples(48_000, ReadOnlyMemory<float>.Empty));
    }

    [Fact]
    public void FromSamples_RejectsSignalsLongerThanTheRendererDurationBound()
    {
        var samples = new float[480_001];

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            RenderedSignal.FromSamples(8_000, samples));
    }

    [Fact]
    public void FromSamples_RejectsNonFiniteSamples()
    {
        Assert.Throws<ArgumentException>(() =>
            RenderedSignal.FromSamples(48_000, new[] { 0.1f, float.NaN }));
        Assert.Throws<ArgumentException>(() =>
            RenderedSignal.FromSamples(48_000, new[] { 0.1f, float.PositiveInfinity }));
    }
}
