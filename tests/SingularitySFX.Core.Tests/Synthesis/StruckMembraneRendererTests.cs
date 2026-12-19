using SingularitySFX.Core.Synthesis;
using Xunit;

namespace SingularitySFX.Core.Tests.Synthesis;

public sealed class StruckMembraneRendererTests
{
    private static StruckMembranePerformance Create(double tension = 500, double radialPosition = 0.35, double angle = 0.4, long frame = 0) =>
        new(48_000, 0.4, 0.18, tension, 0.5, 0.7, [new StruckMembraneHit(frame, radialPosition, angle, 0.8)]);

    [Fact]
    public void IdenticalStrikesRenderDeterministically()
    {
        var renderer = new StruckMembraneRenderer();
        var first = renderer.Render(Create());
        var second = renderer.Render(Create());
        Assert.Equal(first.Samples.ToArray(), second.Samples.ToArray());
        Assert.Equal(48_000, first.SampleRateHz);
    }

    [Fact]
    public void StrikeTimingIsSampleFrameAligned()
    {
        var rendered = new StruckMembraneRenderer().Render(Create(frame: 1200));
        Assert.All(rendered.Samples.Span[..1200].ToArray(), sample => Assert.Equal(0f, sample));
        Assert.True(rendered.Samples.Span[1201..].ToArray().Any(sample => sample != 0f));
    }

    [Fact]
    public void StrikeLocationChangesModalResponse()
    {
        var renderer = new StruckMembraneRenderer();
        var center = renderer.Render(Create(radialPosition: 0));
        var offCenter = renderer.Render(Create(radialPosition: 0.55));
        Assert.False(center.Samples.Span.SequenceEqual(offCenter.Samples.Span));
    }

    [Fact]
    public void FourfoldMembraneTensionDoublesTheFundamental()
    {
        const int sampleRate = 48_000;
        const double radius = 0.18;
        const double density = 0.5;
        var baseFrequency = 2.4048255577 * Math.Sqrt(500 / density) / (2 * Math.PI * radius);
        var renderer = new StruckMembraneRenderer();
        var standard = renderer.Render(Create(tension: 500, radialPosition: 0));
        var tighter = renderer.Render(Create(tension: 2000, radialPosition: 0));
        var standardProjection = ProjectionMagnitude(standard.Samples.Span, sampleRate, baseFrequency);
        var doubledProjection = ProjectionMagnitude(tighter.Samples.Span, sampleRate, baseFrequency * 2);
        var oldFrequencyProjection = ProjectionMagnitude(tighter.Samples.Span, sampleRate, baseFrequency);
        Assert.True(standardProjection > 0);
        Assert.True(doubledProjection > oldFrequencyProjection * 5);
    }

    [Fact]
    public void MultipleHitsAccumulateInOnePerformance()
    {
        var oneHit = new StruckMembraneRenderer().Render(Create());
        var twoHits = new StruckMembraneRenderer().Render(new StruckMembranePerformance(
            48_000, 0.4, 0.18, 500, 0.5, 0.7,
            [new StruckMembraneHit(0, 0.35, 0.4, 0.8), new StruckMembraneHit(6000, 0.35, 0.4, 0.8)]));
        Assert.True(Rms(twoHits.Samples.Span[6000..]) > Rms(oneHit.Samples.Span[6000..]));
    }

    [Fact]
    public void InvalidPhysicalParametersAndHitRangesAreRejected()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new StruckMembranePerformance(48_000, 0.4, 0, 500, 0.5, 0.7, [new StruckMembraneHit(0, 0.2, 0, 1)]));
        Assert.Throws<ArgumentOutOfRangeException>(() => new StruckMembranePerformance(48_000, 0.4, 0.18, 500, 0, 0.7, [new StruckMembraneHit(0, 0.2, 0, 1)]));
        Assert.Throws<ArgumentOutOfRangeException>(() => new StruckMembranePerformance(48_000, 0.4, 0.18, 500, 0.5, 0.7, [new StruckMembraneHit(19_200, 0.2, 0, 1)]));
        Assert.Throws<ArgumentOutOfRangeException>(() => new StruckMembraneHit(0, 1.1, 0, 1));
    }

    private static double ProjectionMagnitude(ReadOnlySpan<float> samples, int sampleRate, double frequencyHz)
    {
        double real = 0;
        double imaginary = 0;
        for (var frame = 0; frame < samples.Length; frame++)
        {
            var window = 0.5 - 0.5 * Math.Cos(2 * Math.PI * frame / (samples.Length - 1));
            var phase = 2 * Math.PI * frequencyHz * frame / sampleRate;
            real += samples[frame] * window * Math.Cos(phase);
            imaginary -= samples[frame] * window * Math.Sin(phase);
        }
        return Math.Sqrt(real * real + imaginary * imaginary);
    }

    private static double Rms(ReadOnlySpan<float> samples)
    {
        double sum = 0;
        foreach (var sample in samples) sum += sample * sample;
        return Math.Sqrt(sum / samples.Length);
    }
}