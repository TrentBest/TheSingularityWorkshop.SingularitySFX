using SingularitySFX.Core.Synthesis;
using Xunit;

namespace SingularitySFX.Core.Tests.Synthesis;

public sealed class LowPassFilterProcessorTests
{
    private readonly SineToneRenderer _renderer = new();
    private readonly LowPassFilterProcessor _processor = new();

    [Fact]
    public void Apply_PreservesSignalMetadataAndDoesNotMutateInput()
    {
        var input = _renderer.Render(new SineToneRequest(48_000, 440, 0.05, 0.8));
        var original = input.Samples.ToArray();

        var output = _processor.Apply(input, new LowPassFilterRequest(2_000));

        Assert.Equal(input.SampleRateHz, output.SampleRateHz);
        Assert.Equal(input.ChannelCount, output.ChannelCount);
        Assert.Equal(input.FrameCount, output.FrameCount);
        Assert.Equal(original, input.Samples.ToArray());
    }

    [Fact]
    public void Apply_AttenuatesFrequenciesWellAboveCutoff()
    {
        const int sampleRate = 48_000;
        var input = _renderer.Render(new SineToneRequest(sampleRate, 8_000, 0.25, 0.8));

        var output = _processor.Apply(input, new LowPassFilterRequest(1_000));
        var inputRms = Rms(input.Samples.Span[2_000..]);
        var outputRms = Rms(output.Samples.Span[2_000..]);

        Assert.True(outputRms < inputRms * 0.03, $"Expected strong stop-band attenuation; input RMS {inputRms}, output RMS {outputRms}.");
    }

    [Fact]
    public void Apply_PreservesSilenceWithoutGeneratingOutput()
    {
        var input = _renderer.Render(new SineToneRequest(
            SampleRateHz: 8_000,
            FrequencyHz: 1_000,
            DurationSeconds: 0.01,
            Amplitude: 0.0));
        var output = _processor.Apply(input, new LowPassFilterRequest(500));

        Assert.All(output.Samples.ToArray(), sample => Assert.Equal(0.0f, sample));
    }

    [Fact]
    public void Apply_IsDeterministic()
    {
        var input = _renderer.Render(new SineToneRequest(44_100, 440, 0.1, 0.7));
        var request = new LowPassFilterRequest(1_200, 0.9);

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
            _processor.Apply(input, new LowPassFilterRequest(cutoffHz, q)));
    }

    [Fact]
    public void Apply_RejectsNullArguments()
    {
        var input = _renderer.Render(new SineToneRequest(48_000, 440, 0.01));

        Assert.Throws<ArgumentNullException>(() => _processor.Apply(input, null!));
        Assert.Throws<ArgumentNullException>(() => _processor.Apply(null!, new LowPassFilterRequest(1_000)));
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
