using SingularitySFX.Core.Acoustics;
using SingularitySFX.Core.Synthesis;
using Xunit;

namespace SingularitySFX.Core.Tests.Acoustics;

public sealed class OfflineConvolutionRendererTests
{
    private readonly OfflineConvolutionRenderer _renderer = new();

    private static RenderedSignal Source() =>
        new SineToneRenderer().Render(new SineToneRequest(
            SampleRateHz: 32_000,
            FrequencyHz: 8_000,
            DurationSeconds: 4.0 / 32_000,
            Amplitude: 1.0,
            PhaseRadians: Math.PI / 2.0));

    [Fact]
    public void Render_UnitImpulsePreservesSourceSamples()
    {
        var source = Source();
        var response = new AcousticImpulseResponse("synthetic.unit", 32_000, new float[] { 1.0f });

        var result = _renderer.Render(source, response);

        Assert.Equal(source.Samples.ToArray(), result.Samples.ToArray());
        Assert.Equal(source.FrameCount, result.FrameCount);
    }

    [Fact]
    public void Render_DelayedImpulsePreservesAlignmentAndResponseTail()
    {
        var source = Source();
        var response = new AcousticImpulseResponse("synthetic.delay-tail", 32_000,
            new float[] { 0.0f, 0.5f, 0.25f });

        var result = _renderer.Render(source, response);

        var samples = result.Samples.ToArray();
        Assert.Equal(0.0f, samples[0]);
        Assert.InRange(samples[1], 0.49f, 0.51f);
        Assert.InRange(samples[2], 0.24f, 0.26f);
        Assert.InRange(samples[3], -0.51f, -0.49f);
        Assert.InRange(samples[4], -0.26f, -0.24f);
        Assert.InRange(samples[5], -0.0001f, 0.0001f);
        Assert.Equal(source.FrameCount + response.FrameCount - 1, result.FrameCount);
    }

    [Fact]
    public void ImpulseResponse_SnapshotsSamples()
    {
        var samples = new float[] { 1.0f, 0.5f };
        var response = new AcousticImpulseResponse("synthetic.snapshot", 32_000, samples);
        samples[0] = 9.0f;

        Assert.Equal(new float[] { 1.0f, 0.5f }, response.Samples.ToArray());
    }

    [Fact]
    public void Render_RejectsMismatchedSampleRates()
    {
        var source = Source();
        var response = new AcousticImpulseResponse("synthetic.rate", 44_100, new float[] { 1.0f });

        Assert.Throws<ArgumentException>(() => _renderer.Render(source, response));
    }

    [Theory]
    [InlineData(float.NaN)]
    [InlineData(float.PositiveInfinity)]
    [InlineData(float.NegativeInfinity)]
    public void ImpulseResponse_RejectsNonFiniteSamples(float sample)
    {
        Assert.Throws<ArgumentException>(() =>
            new AcousticImpulseResponse("synthetic.invalid", 32_000, new[] { sample }));
    }
}
