using SingularitySFX.Core.Synthesis;
using Xunit;

namespace SingularitySFX.Core.Tests.Synthesis;

public sealed class LinearGainProcessorTests
{
    private readonly SineToneRenderer _renderer = new();
    private readonly LinearGainProcessor _processor = new();

    [Fact]
    public void Apply_ScalesSamplesAndPreservesSignalMetadata()
    {
        var input = _renderer.Render(new SineToneRequest(
            SampleRateHz: 8_000,
            FrequencyHz: 2_000,
            DurationSeconds: 4.0 / 8_000,
            Amplitude: 1.0,
            PhaseRadians: Math.PI / 2.0));

        var output = _processor.Apply(input, new LinearGainRequest(0.5));

        Assert.Equal(input.SampleRateHz, output.SampleRateHz);
        Assert.Equal(input.ChannelCount, output.ChannelCount);
        Assert.Equal(input.FrameCount, output.FrameCount);
        Assert.Equal(0.5f, output.Samples.Span[0], precision: 5);
        Assert.Equal(0.0f, output.Samples.Span[1], precision: 5);
        Assert.Equal(-0.5f, output.Samples.Span[2], precision: 5);
    }

    [Fact]
    public void Apply_AllowsAmplificationWithoutClippingTheFloatSignal()
    {
        var input = _renderer.Render(new SineToneRequest(
            SampleRateHz: 8_000,
            FrequencyHz: 2_000,
            DurationSeconds: 4.0 / 8_000,
            Amplitude: 0.5,
            PhaseRadians: Math.PI / 2.0));

        var output = _processor.Apply(input, new LinearGainRequest(2.0));

        Assert.Equal(1.0f, output.Samples.Span[0], precision: 5);
        Assert.Equal(-1.0f, output.Samples.Span[2], precision: 5);
    }

    [Fact]
    public void Apply_ZeroGainProducesSilence()
    {
        var input = _renderer.Render(new SineToneRequest(48_000, 440, 0.01));

        var output = _processor.Apply(input, new LinearGainRequest(0.0));

        Assert.All(output.Samples.ToArray(), sample => Assert.Equal(0.0f, sample));
    }

    [Fact]
    public void Apply_DoesNotMutateInput()
    {
        var input = _renderer.Render(new SineToneRequest(48_000, 440, 0.01));
        var original = input.Samples.ToArray();

        _processor.Apply(input, new LinearGainRequest(1.75));

        Assert.Equal(original, input.Samples.ToArray());
    }

    [Theory]
    [InlineData(-0.001)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    public void Apply_RejectsInvalidAmplitudeRatios(double amplitudeRatio)
    {
        var input = _renderer.Render(new SineToneRequest(48_000, 440, 0.01));

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            _processor.Apply(input, new LinearGainRequest(amplitudeRatio)));
    }

    [Fact]
    public void Apply_RejectsRatiosOutsideFiniteFloatOutputRange()
    {
        var input = _renderer.Render(new SineToneRequest(48_000, 440, 0.01));

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            _processor.Apply(input, new LinearGainRequest(double.MaxValue)));
    }

    [Fact]
    public void Apply_RejectsNullArguments()
    {
        var input = _renderer.Render(new SineToneRequest(48_000, 440, 0.01));

        Assert.Throws<ArgumentNullException>(() => _processor.Apply(input, null!));
        Assert.Throws<ArgumentNullException>(() => _processor.Apply(null!, new LinearGainRequest(1.0)));
    }
}
