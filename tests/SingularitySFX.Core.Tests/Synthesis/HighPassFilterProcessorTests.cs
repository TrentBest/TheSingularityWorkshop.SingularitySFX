using SingularitySFX.Core.Synthesis;
using Xunit;

namespace SingularitySFX.Core.Tests.Synthesis;

public sealed class HighPassFilterProcessorTests
{
    private readonly SineToneRenderer _renderer = new();
    private readonly HighPassFilterProcessor _processor = new();

    [Fact]
    public void Apply_AttenuatesFrequenciesWellBelowCutoff()
    {
        const int sampleRate = 48_000;
        var input = _renderer.Render(new SineToneRequest(sampleRate, 100, 0.25, 0.8));
        var original = input.Samples.ToArray();

        var output = _processor.Apply(input, new HighPassFilterRequest(2_000));
        var inputRms = Rms(input.Samples.Span[2_000..]);
        var outputRms = Rms(output.Samples.Span[2_000..]);

        Assert.True(outputRms < inputRms * 0.03, $"Expected strong stop-band attenuation; input RMS {inputRms}, output RMS {outputRms}.");
        Assert.Equal(original, input.Samples.ToArray());
        Assert.Equal(input.FrameCount, output.FrameCount);
        Assert.Equal(input.SampleRateHz, output.SampleRateHz);
    }

    [Fact]
    public void Apply_PassesFrequenciesWellAboveCutoff()
    {
        const int sampleRate = 48_000;
        var input = _renderer.Render(new SineToneRequest(sampleRate, 8_000, 0.25, 0.8));

        var output = _processor.Apply(input, new HighPassFilterRequest(1_000));
        var inputRms = Rms(input.Samples.Span[2_000..]);
        var outputRms = Rms(output.Samples.Span[2_000..]);

        Assert.InRange(outputRms / inputRms, 0.99, 1.01);
    }

    [Fact]
    public void Apply_IsDeterministic()
    {
        var input = _renderer.Render(new SineToneRequest(44_100, 440, 0.1, 0.7));
        var request = new HighPassFilterRequest(1_200, 0.9);

        var first = _processor.Apply(input, request);
        var second = _processor.Apply(input, request);

        Assert.Equal(first.Samples.ToArray(), second.Samples.ToArray());
    }

    [Theory]
    [InlineData(0.0, 0.7071067811865476)]
    [InlineData(-1.0, 0.7071067811865476)]
    [InlineData(4_000.0, 0.7071067811865476)]
    [InlineData(double.NaN, 0.7071067811865476)]
    [InlineData(double.PositiveInfinity, 0.7071067811865476)]
    [InlineData(1_000.0, 0.0)]
    [InlineData(1_000.0, -0.1)]
    [InlineData(1_000.0, 20.1)]
    [InlineData(1_000.0, double.NaN)]
    public void Apply_RejectsInvalidCutoffOrQ(double cutoffHz, double q)
    {
        var input = _renderer.Render(new SineToneRequest(8_000, 500, 0.01));

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            _processor.Apply(input, new HighPassFilterRequest(cutoffHz, q)));
    }

    [Fact]
    public void Apply_RejectsNullArguments()
    {
        var input = _renderer.Render(new SineToneRequest(48_000, 440, 0.01));

        Assert.Throws<ArgumentNullException>(() => _processor.Apply(input, null!));
        Assert.Throws<ArgumentNullException>(() => _processor.Apply(null!, new HighPassFilterRequest(1_000)));
    }

    private static double Rms(ReadOnlySpan<float> samples)
    {
        double sum = 0.0;
        foreach (var sample in samples)
        {
            sum += sample * sample;
        }

        return Math.Sqrt(sum / samples.Length);
    }
}
