using SingularitySFX.Core.Synthesis;
using Xunit;

namespace SingularitySFX.Core.Tests.Synthesis;

public sealed class SeededNoiseRendererTests
{
    private readonly SeededNoiseRenderer _renderer = new();

    [Fact]
    public void Render_IsRepeatableForSameSeedAndRequest()
    {
        var request = new SeededNoiseRequest(48_000, 0.01, 0x1234ABCD, 0.4);
        var first = _renderer.Render(request);
        var second = _renderer.Render(request);

        Assert.Equal(480, first.FrameCount);
        Assert.Equal(48_000, first.SampleRateHz);
        Assert.Equal(first.Samples.ToArray(), second.Samples.ToArray());
        Assert.All(first.Samples.ToArray(), sample => Assert.InRange(sample, -0.4f, 0.4f));
    }

    [Fact]
    public void Render_ChangesSequenceWhenSeedChanges()
    {
        var first = _renderer.Render(new(48_000, 0.01, 1234));
        var second = _renderer.Render(new(48_000, 0.01, 5678));

        Assert.NotEqual(first.Samples.ToArray(), second.Samples.ToArray());
    }

    [Fact]
    public void Render_ZeroAmplitudeProducesSilence()
    {
        var signal = _renderer.Render(new(48_000, 0.01, 1, 0.0));
        Assert.All(signal.Samples.ToArray(), sample => Assert.Equal(0.0f, sample));
    }

    [Fact]
    public void Render_RejectsInvalidRequests()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => _renderer.Render(new(7_999, 0.01, 1)));
        Assert.Throws<ArgumentOutOfRangeException>(() => _renderer.Render(new(48_000, 0.0, 1)));
        Assert.Throws<ArgumentOutOfRangeException>(() => _renderer.Render(new(48_000, 0.01, 0)));
        Assert.Throws<ArgumentOutOfRangeException>(() => _renderer.Render(new(48_000, 0.01, 1, double.NaN)));
    }
}
