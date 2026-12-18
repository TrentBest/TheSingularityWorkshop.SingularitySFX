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

    private static double Rms(ReadOnlySpan<float> samples)
    {
        double sum = 0;
        foreach (var sample in samples)
            sum += sample * sample;
        return Math.Sqrt(sum / samples.Length);
    }
}
