using SingularitySFX.Core.Arrangement;
using SingularitySFX.Core.Synthesis;
using Xunit;

namespace SingularitySFX.Core.Tests.Arrangement;

public sealed class OfflineStereoMixerTests
{
    [Fact]
    public void Render_PlacesClipsAtExactSampleOffsets()
    {
        var source = ConstantSignal(8_000, 4, 0.5f);
        var arrangement = new AudioArrangement("offset", 8_000,
            [new AudioTrackClip("late", source, 3, pan: -1)]);

        var result = new OfflineStereoMixer().Render(arrangement);

        Assert.Equal(7, result.FrameCount);
        Assert.Equal(0, result.LeftSamples.Span[2]);
        Assert.Equal(0, result.LeftSamples.Span[3], 6);
        Assert.True(result.LeftSamples.Span[3] > 0);
        Assert.Equal(0, result.RightSamples.Span[3]);
    }

    [Fact]
    public void Render_AppliesEqualPowerCenterPanAndLinearGain()
    {
        var arrangement = new AudioArrangement("center", 8_000,
            [new AudioTrackClip("voice", ConstantSignal(8_000, 2, 0.25f), 0, gain: 2)]);

        var result = new OfflineStereoMixer().Render(arrangement);

        Assert.Equal(0.25 * Math.Sqrt(0.5), result.LeftSamples.Span[0], 6);
        Assert.Equal(result.LeftSamples.Span[0], result.RightSamples.Span[0]);
    }

    [Fact]
    public void Render_SumsOverlappingClipsWithoutClippingOrNormalization()
    {
        var source = ConstantSignal(8_000, 3, 0.75f);
        var arrangement = new AudioArrangement("overlap", 8_000,
        [
            new AudioTrackClip("a", source, 0),
            new AudioTrackClip("b", source, 1)
        ]);

        var result = new OfflineStereoMixer().Render(arrangement);

        Assert.True(result.LeftSamples.Span[1] > 1);
        Assert.Equal(result.LeftSamples.Span[1], result.LeftSamples.Span[2]);
        Assert.Equal(4, result.FrameCount);
    }

    [Fact]
    public void Render_IsDeterministicAndDoesNotMutateSource()
    {
        var source = ConstantSignal(8_000, 8, 0.2f);
        var before = source.Samples.ToArray();
        var arrangement = new AudioArrangement("repeat", 8_000,
            [new AudioTrackClip("one", source, 0)]);

        var mixer = new OfflineStereoMixer();
        var first = mixer.Render(arrangement);
        var second = mixer.Render(arrangement);

        Assert.Equal(first.LeftSamples.ToArray(), second.LeftSamples.ToArray());
        Assert.Equal(first.RightSamples.ToArray(), second.RightSamples.ToArray());
        Assert.Equal(before, source.Samples.ToArray());
    }

    [Fact]
    public void Arrangement_RejectsDuplicateIdsMismatchedRatesAndInvalidClips()
    {
        var source = ConstantSignal(8_000, 4, 0.1f);
        Assert.Throws<ArgumentOutOfRangeException>(() => new AudioTrackClip("bad", source, -1));
        Assert.Throws<ArgumentOutOfRangeException>(() => new AudioTrackClip("bad", source, 0, gain: double.NaN));
        Assert.Throws<ArgumentOutOfRangeException>(() => new AudioTrackClip("bad", source, 0, pan: 1.1));
        Assert.Throws<ArgumentException>(() => new AudioArrangement("dup", 8_000,
        [
            new AudioTrackClip("same", source, 0),
            new AudioTrackClip("same", source, 4)
        ]));
        Assert.Throws<ArgumentException>(() => new AudioArrangement("rate", 44_100,
            [new AudioTrackClip("wrong-rate", source, 0)]));
        Assert.Throws<ArgumentException>(() => new AudioArrangement("empty", 8_000, []));
    }

    private static RenderedSignal ConstantSignal(int sampleRateHz, int frames, float value)
    {
        var samples = Enumerable.Repeat(value, frames).ToArray();
        return (RenderedSignal)Activator.CreateInstance(
            typeof(RenderedSignal),
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic,
            binder: null,
            args: [sampleRateHz, samples],
            culture: null)!;
    }
}
