using SingularitySFX.Core.Acoustics;
using SingularitySFX.Core.Synthesis;
using Xunit;

namespace SingularitySFX.Core.Tests.Acoustics;

public sealed class OfflineConvolutionRendererTests
{
    private readonly OfflineConvolutionRenderer _renderer = new();

    private static RenderedSignal Signal(params float[] samples) =>
        new SignalFactory().Create(samples);

    [Fact]
    public void Render_UnitImpulsePreservesSourceSamples()
    {
        var source = Signal(0.25f, -0.5f, 1.0f);
        var response = new AcousticImpulseResponse("synthetic.unit", 48_000, new float[] { 1.0f });

        var result = _renderer.Render(source, response);

        Assert.Equal(source.Samples.ToArray(), result.Samples.ToArray());
        Assert.Equal(source.FrameCount, result.FrameCount);
    }

    [Fact]
    public void Render_DelayedImpulsePreservesAlignmentAndResponseTail()
    {
        var source = Signal(1.0f, 0.0f);
        var response = new AcousticImpulseResponse("synthetic.delay-tail", 48_000,
            new float[] { 0.0f, 0.5f, 0.25f });

        var result = _renderer.Render(source, response);

        Assert.Equal(new float[] { 0.0f, 0.5f, 0.25f, 0.0f }, result.Samples.ToArray());
        Assert.Equal(4, result.FrameCount);
    }

    [Fact]
    public void ImpulseResponse_SnapshotsSamples()
    {
        var samples = new float[] { 1.0f, 0.5f };
        var response = new AcousticImpulseResponse("synthetic.snapshot", 48_000, samples);
        samples[0] = 9.0f;

        Assert.Equal(new float[] { 1.0f, 0.5f }, response.Samples.ToArray());
    }

    [Fact]
    public void Render_RejectsMismatchedSampleRates()
    {
        var source = Signal(1.0f);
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
            new AcousticImpulseResponse("synthetic.invalid", 48_000, new[] { sample }));
    }

    private sealed class SignalFactory
    {
        public RenderedSignal Create(float[] samples) =>
            (RenderedSignal)Activator.CreateInstance(
                typeof(RenderedSignal),
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic,
                binder: null,
                args: new object[] { 48_000, samples },
                culture: null)!;
    }
}
