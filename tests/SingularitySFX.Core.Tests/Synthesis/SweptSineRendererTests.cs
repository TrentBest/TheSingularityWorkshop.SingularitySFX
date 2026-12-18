using SingularitySFX.Core.Synthesis;
using Xunit;

namespace SingularitySFX.Core.Tests.Synthesis;

public sealed class SweptSineRendererTests
{
    private readonly SweptSineRenderer _renderer = new();

    [Fact]
    public void Render_ProducesRequestedMonoFrameCountAndAmplitudeBounds()
    {
        var result = _renderer.Render(new SweptSineRequest(48_000, 100.0, 8_000.0, 0.1, 0.4));

        Assert.Equal(48_000, result.SampleRateHz);
        Assert.Equal(1, result.ChannelCount);
        Assert.Equal(4_800, result.FrameCount);
        Assert.All(result.Samples.ToArray(), sample => Assert.InRange(sample, -0.4f, 0.4f));
    }

    [Fact]
    public void Render_IsRepeatableForTheSameRequest()
    {
        var request = new SweptSineRequest(44_100, 80.0, 12_000.0, 0.25, 0.6, 0.3);

        Assert.Equal(
            _renderer.Render(request).Samples.ToArray(),
            _renderer.Render(request).Samples.ToArray());
    }

    [Fact]
    public void Render_DescendingSweepProducesSignal()
    {
        var result = _renderer.Render(new SweptSineRequest(48_000, 10_000.0, 100.0, 0.1));

        Assert.Equal(4_800, result.FrameCount);
        Assert.Contains(result.Samples.ToArray(), sample => Math.Abs(sample) > 0.01f);
    }

    [Fact]
    public void Render_ZeroAmplitudeProducesSilence()
    {
        var result = _renderer.Render(new SweptSineRequest(48_000, 100.0, 8_000.0, 0.01, 0.0));

        Assert.All(result.Samples.ToArray(), sample => Assert.Equal(0.0f, sample));
    }

    [Theory]
    [InlineData(0.0, 1000.0)]
    [InlineData(-1.0, 1000.0)]
    [InlineData(24_000.0, 1000.0)]
    [InlineData(double.NaN, 1000.0)]
    [InlineData(100.0, 0.0)]
    [InlineData(100.0, -1.0)]
    [InlineData(100.0, 24_000.0)]
    [InlineData(100.0, double.PositiveInfinity)]
    public void Render_RejectsInvalidSweepEndpoints(double startHz, double endHz)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            _renderer.Render(new SweptSineRequest(48_000, startHz, endHz, 0.1)));
    }

    [Theory]
    [InlineData(7_999)]
    [InlineData(192_001)]
    public void Render_RejectsUnsupportedSampleRate(int sampleRateHz)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            _renderer.Render(new SweptSineRequest(sampleRateHz, 100.0, 1_000.0, 0.1)));
    }

    [Theory]
    [InlineData(0.0)]
    [InlineData(-0.01)]
    [InlineData(60.01)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    public void Render_RejectsInvalidDuration(double durationSeconds)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            _renderer.Render(new SweptSineRequest(48_000, 100.0, 1_000.0, durationSeconds)));
    }

    [Theory]
    [InlineData(-0.01)]
    [InlineData(1.01)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    public void Render_RejectsInvalidAmplitude(double amplitude)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            _renderer.Render(new SweptSineRequest(48_000, 100.0, 1_000.0, 0.1, amplitude)));
    }

    [Fact]
    public void Render_RejectsNonFiniteInitialPhase()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            _renderer.Render(new SweptSineRequest(48_000, 100.0, 1_000.0, 0.1, PhaseRadians: double.NaN)));
    }

    [Fact]
    public void Render_RejectsNullRequest()
    {
        Assert.Throws<ArgumentNullException>(() => _renderer.Render(null!));
    }
}
