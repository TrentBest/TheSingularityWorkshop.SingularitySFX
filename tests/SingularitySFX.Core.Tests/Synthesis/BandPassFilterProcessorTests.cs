using SingularitySFX.Core.Synthesis;
using Xunit;

namespace SingularitySFX.Core.Tests.Synthesis;

public sealed class BandPassFilterProcessorTests
{
    private readonly SineToneRenderer _renderer = new();
    private readonly BandPassFilterProcessor _processor = new();

    [Fact]
    public void Apply_PassesCenterFrequency()
    {
        const int sampleRate = 48_000;
        var input = _renderer.Render(new SineToneRequest(sampleRate, 4_000, 0.25, 0.8));

        var output = _processor.Apply(input, new BandPassFilterRequest(4_000, 1.0));
        var inputRms = Rms(input.Samples.Span[2_000..]);
        var outputRms = Rms(output.Samples.Span[2_000..]);

        Assert.InRange(outputRms / inputRms, 0.99, 1.01);
    }

    [Theory]
    [InlineData(200.0)]
    [InlineData(10_000.0)]
    public void Apply_AttenuatesFrequenciesAwayFromCenter(double frequencyHz)
    {
        const int sampleRate = 48_000;
        var input = _renderer.Render(new SineToneRequest(sampleRate, frequencyHz, 0.25, 0.8));

        var output = _processor.Apply(input, new BandPassFilterRequest(4_000, 1.0));
        var inputRms = Rms(input.Samples.Span[2_000..]);
        var outputRms = Rms(output.Samples.Span[2_000..]);

        Assert.True(outputRms < inputRms * 0.2,
            $"Expected stop-band attenuation at {frequencyHz} Hz; input RMS {inputRms}, output RMS {outputRms}.");
    }

    [Fact]
    public void Apply_IsDeterministicAndDoesNotMutateInput()
    {
        var input = _renderer.Render(new SineToneRequest(44_100, 1_000, 0.1, 0.7));
        var original = input.Samples.ToArray();
        var request = new BandPassFilterRequest(1_000, 0.9);

        var first = _processor.Apply(input, request);
        var second = _processor.Apply(input, request);

        Assert.Equal(first.Samples.ToArray(), second.Samples.ToArray());
        Assert.Equal(original, input.Samples.ToArray());
        Assert.Equal(input.SampleRateHz, first.SampleRateHz);
        Assert.Equal(input.FrameCount, first.FrameCount);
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
    public void Apply_RejectsInvalidCenterFrequencyOrQ(double centerFrequencyHz, double q)
    {
        var input = _renderer.Render(new SineToneRequest(8_000, 500, 0.01));

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            _processor.Apply(input, new BandPassFilterRequest(centerFrequencyHz, q)));
    }

    [Fact]
    public void Apply_RejectsNullArguments()
    {
        var input = _renderer.Render(new SineToneRequest(48_000, 440, 0.01));

        Assert.Throws<ArgumentNullException>(() => _processor.Apply(input, null!));
        Assert.Throws<ArgumentNullException>(() => _processor.Apply(null!, new BandPassFilterRequest(1_000)));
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
