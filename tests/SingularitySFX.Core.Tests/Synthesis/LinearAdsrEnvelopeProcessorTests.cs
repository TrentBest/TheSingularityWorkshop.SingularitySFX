using SingularitySFX.Core.Synthesis;
using Xunit;

namespace SingularitySFX.Core.Tests.Synthesis;

public sealed class LinearAdsrEnvelopeProcessorTests
{
    private readonly SineToneRenderer _renderer = new();
    private readonly LinearAdsrEnvelopeProcessor _processor = new();

    [Fact]
    public void Apply_UsesLinearStagesAndPreservesSignalMetadata()
    {
        var input = _renderer.Render(new SineToneRequest(
            SampleRateHz: 8_000,
            FrequencyHz: 2_000,
            DurationSeconds: 8.0 / 8_000,
            Amplitude: 1.0,
            PhaseRadians: Math.PI / 2.0));

        var output = _processor.Apply(input, new LinearAdsrEnvelopeRequest(
            AttackSeconds: 2.0 / 8_000,
            DecaySeconds: 2.0 / 8_000,
            SustainLevel: 0.5,
            ReleaseSeconds: 2.0 / 8_000));

        Assert.Equal(input.SampleRateHz, output.SampleRateHz);
        Assert.Equal(input.ChannelCount, output.ChannelCount);
        Assert.Equal(input.FrameCount, output.FrameCount);
        Assert.Equal(0.0f, output.Samples.Span[0]);
        Assert.Equal(-1.0f, output.Samples.Span[2], precision: 5);
        Assert.Equal(0.5f, output.Samples.Span[4], precision: 5);
        Assert.Equal(-0.5f, output.Samples.Span[6], precision: 5);
        Assert.Equal(0.0f, output.Samples.Span[7]);
    }

    [Fact]
    public void Apply_DoesNotMutateInput()
    {
        var input = _renderer.Render(new SineToneRequest(48_000, 440, 0.01));
        var original = input.Samples.ToArray();

        _processor.Apply(input, new LinearAdsrEnvelopeRequest(0.001, 0.001, 0.4, 0.001));

        Assert.Equal(original, input.Samples.ToArray());
    }

    [Fact]
    public void Apply_ZeroLengthStagesProduceConstantSustain()
    {
        var input = _renderer.Render(new SineToneRequest(
            SampleRateHz: 8_000,
            FrequencyHz: 2_000,
            DurationSeconds: 4.0 / 8_000,
            Amplitude: 1.0,
            PhaseRadians: Math.PI / 2.0));

        var output = _processor.Apply(input, new LinearAdsrEnvelopeRequest(0, 0, 0.25, 0));

        Assert.Equal(0.25f, output.Samples.Span[0], precision: 5);
        Assert.Equal(-0.25f, output.Samples.Span[2], precision: 5);
    }

    [Theory]
    [InlineData(-0.001, 0.0, 0.5, 0.0)]
    [InlineData(0.0, double.NaN, 0.5, 0.0)]
    [InlineData(0.0, 0.0, -0.1, 0.0)]
    [InlineData(0.0, 0.0, 1.1, 0.0)]
    [InlineData(0.0, 0.0, 0.5, double.PositiveInfinity)]
    public void Apply_RejectsInvalidEnvelopeParameters(
        double attack,
        double decay,
        double sustain,
        double release)
    {
        var input = _renderer.Render(new SineToneRequest(48_000, 440, 0.01));

        Assert.Throws<ArgumentOutOfRangeException>(() => _processor.Apply(
            input,
            new LinearAdsrEnvelopeRequest(attack, decay, sustain, release)));
    }

    [Fact]
    public void Apply_RejectsStagesLongerThanTheInputSignal()
    {
        var input = _renderer.Render(new SineToneRequest(8_000, 440, 0.01));

        Assert.Throws<ArgumentOutOfRangeException>(() => _processor.Apply(
            input,
            new LinearAdsrEnvelopeRequest(0.01, 0.01, 0.5, 0.01)));
    }

    [Fact]
    public void Apply_RejectsNullArguments()
    {
        var input = _renderer.Render(new SineToneRequest(48_000, 440, 0.01));

        Assert.Throws<ArgumentNullException>(() => _processor.Apply(input, null!));
        Assert.Throws<ArgumentNullException>(() => _processor.Apply(null!, new LinearAdsrEnvelopeRequest(0, 0, 1, 0)));
    }
}
