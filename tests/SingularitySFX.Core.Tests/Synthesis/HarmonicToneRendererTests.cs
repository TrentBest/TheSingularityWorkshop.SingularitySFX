using SingularitySFX.Core.Synthesis;
using Xunit;

namespace SingularitySFX.Core.Tests.Synthesis;

public sealed class HarmonicToneRendererTests
{
    private readonly HarmonicToneRenderer _renderer = new();

    [Fact]
    public void Render_CombinesPartialsDeterministicallyWithinPeakBound()
    {
        var request = new HarmonicToneRequest(48_000, 440.0, 0.01,
            [new(1, 0.5), new(2, 0.25, Math.PI / 2.0)], 0.8);
        var first = _renderer.Render(request);
        var second = _renderer.Render(request);
        Assert.Equal(480, first.FrameCount);
        Assert.Equal(48_000, first.SampleRateHz);
        Assert.Equal(first.Samples.ToArray(), second.Samples.ToArray());
        Assert.All(first.Samples.ToArray(), sample => Assert.InRange(sample, -0.6f, 0.6f));
    }

    [Fact]
    public void Render_SnapshotsPartialCollection()
    {
        var partials = new List<HarmonicPartial> { new(1, 0.4) };
        var request = new HarmonicToneRequest(48_000, 440, 0.01, partials);
        var first = _renderer.Render(request);
        partials.Add(new(2, 0.4));
        Assert.Equal(first.Samples.ToArray(), _renderer.Render(request).Samples.ToArray());
    }

    [Fact]
    public void Render_RejectsHarmonicAtNyquist() =>
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            _renderer.Render(new(48_000, 12_000, 0.01, [new(2, 0.5)])));

    [Fact]
    public void Render_RejectsDuplicateHarmonics() =>
        Assert.Throws<ArgumentException>(() =>
            _renderer.Render(new(48_000, 440, 0.01, [new(1, 0.2), new(1, 0.2)])));

    [Fact]
    public void Render_RejectsPartialAmplitudeSumAboveOne() =>
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            _renderer.Render(new(48_000, 440, 0.01, [new(1, 0.7), new(2, 0.4)])));

    [Fact]
    public void Render_RejectsEmptyOrNullPartials()
    {
        Assert.Throws<ArgumentException>(() => _renderer.Render(new(48_000, 440, 0.01, [])));
        Assert.Throws<ArgumentException>(() => _renderer.Render(new(48_000, 440, 0.01, [null!])));
    }

    [Fact]
    public void Render_RejectsNonFinitePartialPhase() =>
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            _renderer.Render(new(48_000, 440, 0.01, [new(1, 0.5, double.NaN)])));
}
