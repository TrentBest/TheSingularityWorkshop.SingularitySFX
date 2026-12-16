using Xunit;
using SingularitySFX.Core.Synthesis;

namespace SingularitySFX.Core.Tests.Synthesis;

public sealed class SineToneRendererTests
{
    private readonly SineToneRenderer _renderer = new();

    [Fact]
    public void Render_ProducesRequestedMonoFrameCountAndFormat()
    {
        var result = _renderer.Render(new SineToneRequest(
            SampleRateHz: 48_000,
            FrequencyHz: 440.0,
            DurationSeconds: 0.1));

        Assert.Equal(48_000, result.SampleRateHz);
        Assert.Equal(1, result.ChannelCount);
        Assert.Equal(4_800, result.FrameCount);
        Assert.Equal(0.1, result.DurationSeconds, precision: 12);
        Assert.Equal(4_800, result.Samples.Length);
    }

    [Fact]
    public void Render_IsRepeatableForTheSameRequest()
    {
        var request = new SineToneRequest(44_100, 523.25, 0.25, 0.7, 0.3);

        var first = _renderer.Render(request);
        var second = _renderer.Render(request);

        Assert.Equal(first.Samples.ToArray(), second.Samples.ToArray());
    }

    [Fact]
    public void Render_RespectsAmplitudeBounds()
    {
        var result = _renderer.Render(new SineToneRequest(
            SampleRateHz: 48_000,
            FrequencyHz: 1_000.0,
            DurationSeconds: 0.05,
            Amplitude: 0.35));

        Assert.All(result.Samples.ToArray(), sample => Assert.InRange(sample, -0.35f, 0.35f));
    }

    [Fact]
    public void Render_ZeroAmplitudeProducesSilence()
    {
        var result = _renderer.Render(new SineToneRequest(
            SampleRateHz: 48_000,
            FrequencyHz: 440.0,
            DurationSeconds: 0.01,
            Amplitude: 0.0));

        Assert.All(result.Samples.ToArray(), sample => Assert.Equal(0.0f, sample));
    }

    [Theory]
    [InlineData(7_999)]
    [InlineData(192_001)]
    public void Render_RejectsUnsupportedSampleRates(int sampleRateHz)
    {
        var request = new SineToneRequest(sampleRateHz, 440.0, 0.01);

        Assert.Throws<ArgumentOutOfRangeException>(() => _renderer.Render(request));
    }

    [Theory]
    [InlineData(0.0)]
    [InlineData(-1.0)]
    [InlineData(24_000.0)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    public void Render_RejectsInvalidFrequency(double frequencyHz)
    {
        var request = new SineToneRequest(48_000, frequencyHz, 0.01);

        Assert.Throws<ArgumentOutOfRangeException>(() => _renderer.Render(request));
    }

    [Theory]
    [InlineData(0.0)]
    [InlineData(-0.01)]
    [InlineData(60.01)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    public void Render_RejectsInvalidDuration(double durationSeconds)
    {
        var request = new SineToneRequest(48_000, 440.0, durationSeconds);

        Assert.Throws<ArgumentOutOfRangeException>(() => _renderer.Render(request));
    }

    [Theory]
    [InlineData(-0.01)]
    [InlineData(1.01)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    public void Render_RejectsInvalidAmplitude(double amplitude)
    {
        var request = new SineToneRequest(48_000, 440.0, 0.01, amplitude);

        Assert.Throws<ArgumentOutOfRangeException>(() => _renderer.Render(request));
    }

    [Fact]
    public void Render_RejectsNonFiniteInitialPhase()
    {
        var request = new SineToneRequest(48_000, 440.0, 0.01, PhaseRadians: double.NaN);

        Assert.Throws<ArgumentOutOfRangeException>(() => _renderer.Render(request));
    }

    [Fact]
    public void Render_RejectsNullRequest()
    {
        Assert.Throws<ArgumentNullException>(() => _renderer.Render(null!));
    }
}
