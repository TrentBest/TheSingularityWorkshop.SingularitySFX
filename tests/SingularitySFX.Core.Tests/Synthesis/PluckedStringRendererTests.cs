using SingularitySFX.Core.Synthesis;
using Xunit;

namespace SingularitySFX.Core.Tests.Synthesis;

public sealed class PluckedStringRendererTests
{
    private static PluckedStringPerformance Create(
        double length = 0.65,
        double tension = 70,
        double density = 0.0005,
        double pluck = 0.2,
        double displacement = 0.003,
        double decay = 1.5,
        double amplitude = 0.8) =>
        new(48_000, 0.25, length, tension, density, pluck, displacement, decay, amplitude);

    [Fact]
    public void IdenticalPerformanceIsDeterministic()
    {
        var renderer = new PluckedStringRenderer();
        var first = renderer.Render(Create());
        var second = renderer.Render(Create());

        Assert.Equal(first.Samples.ToArray(), second.Samples.ToArray());
        Assert.Equal(48_000, first.SampleRateHz);
    }

    [Fact]
    public void StringTensionChangesTheFundamental()
    {
        var renderer = new PluckedStringRenderer();
        var low = renderer.Render(Create(tension: 70));
        var high = renderer.Render(Create(tension: 280));

        Assert.False(low.Samples.Span.SequenceEqual(high.Samples.Span));
        Assert.True(Rms(high.Samples.Span) > 0);
    }

    [Fact]
    public void PluckPositionChangesTheModalSpectrum()
    {
        var renderer = new PluckedStringRenderer();
        var nearEnd = renderer.Render(Create(pluck: 0.1));
        var center = renderer.Render(Create(pluck: 0.5));

        Assert.False(nearEnd.Samples.Span.SequenceEqual(center.Samples.Span));
    }

    [Fact]
    public void DisplacementScalesTheRenderedResponse()
    {
        var renderer = new PluckedStringRenderer();
        var soft = renderer.Render(Create(displacement: 0.001));
        var strong = renderer.Render(Create(displacement: 0.004));

        Assert.True(Rms(strong.Samples.Span) > Rms(soft.Samples.Span));
    }

    [Fact]
    public void LongerDecayRetainsMoreEnergyAtTheEnd()
    {
        var renderer = new PluckedStringRenderer();
        var shortDecay = renderer.Render(Create(decay: 0.1));
        var longDecay = renderer.Render(Create(decay: 2.0));

        Assert.True(Rms(longDecay.Samples.Span[^2_000..]) > Rms(shortDecay.Samples.Span[^2_000..]));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(double.NaN)]
    public void PluckPositionMustBeInsideTheString(double position)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new PluckedStringRenderer().Render(Create(pluck: position)));
    }

    [Fact]
    public void InvalidPhysicalParametersAreRejected()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new PluckedStringRenderer().Render(Create(tension: 0)));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new PluckedStringRenderer().Render(Create(density: double.PositiveInfinity)));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new PluckedStringRenderer().Render(Create(length: 0)));
    }

    [Fact]
    public void CenterPluckSuppressesEvenStringModes()
    {
        const int sampleRate = 48_000;
        const double fundamentalHz = (1.0 / (2.0 * 0.65)) * Math.Sqrt(70.0 / 0.0005);
        var renderer = new PluckedStringRenderer();
        var centerPluck = renderer.Render(Create(pluck: 0.5));
        var offCenterPluck = renderer.Render(Create(pluck: 0.2));

        var centerSecondMode = ProjectionMagnitude(centerPluck.Samples.Span, sampleRate, fundamentalHz * 2);
        var offCenterSecondMode = ProjectionMagnitude(offCenterPluck.Samples.Span, sampleRate, fundamentalHz * 2);

        Assert.True(offCenterSecondMode > 0);
        Assert.True(centerSecondMode < offCenterSecondMode * 0.05);
    }

    [Fact]
    public void FourfoldTensionMovesTheRenderedFundamentalToTwiceTheFrequency()
    {
        const int sampleRate = 48_000;
        const double fundamentalHz = Math.Sqrt(70.0 / 0.0005) / (2 * 0.65);
        var renderer = new PluckedStringRenderer();
        var standard = renderer.Render(Create(tension: 70, pluck: 0.23));
        var higherTension = renderer.Render(Create(tension: 280, pluck: 0.23));

        var standardAtFundamental = ProjectionMagnitude(standard.Samples.Span, sampleRate, fundamentalHz);
        var higherAtExpectedFundamental = ProjectionMagnitude(higherTension.Samples.Span, sampleRate, fundamentalHz * 2);
        var higherAtOldFundamental = ProjectionMagnitude(higherTension.Samples.Span, sampleRate, fundamentalHz);

        Assert.True(standardAtFundamental > 0);
        Assert.True(higherAtExpectedFundamental > higherAtOldFundamental * 20);
    }

    private static double ProjectionMagnitude(ReadOnlySpan<float> samples, int sampleRate, double frequencyHz)
    {
        double real = 0;
        double imaginary = 0;
        for (var frame = 0; frame < samples.Length; frame++)
        {
            var phase = 2 * Math.PI * frequencyHz * frame / sampleRate;
            real += samples[frame] * Math.Cos(phase);
            imaginary -= samples[frame] * Math.Sin(phase);
        }

        return Math.Sqrt(real * real + imaginary * imaginary) / samples.Length;
    }

    private static double Rms(ReadOnlySpan<float> samples)
    {
        double sum = 0;
        foreach (var sample in samples)
            sum += sample * sample;
        return Math.Sqrt(sum / samples.Length);
    }
}
