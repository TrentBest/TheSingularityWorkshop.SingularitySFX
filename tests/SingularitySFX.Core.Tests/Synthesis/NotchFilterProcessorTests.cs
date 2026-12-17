using SingularitySFX.Core.Synthesis;
using Xunit;

namespace SingularitySFX.Core.Tests.Synthesis;

public sealed class NotchFilterProcessorTests
{
    private readonly SineToneRenderer _renderer = new();
    private readonly NotchFilterProcessor _processor = new();

    [Fact]
    public void Apply_RejectsCenterFrequency()
    {
        const int sampleRate = 48_000;
        var input = _renderer.Render(new SineToneRequest(sampleRate, 1_000, 0.1));

        var output = _processor.Apply(input, new NotchFilterRequest(4_000, 1.0));
        var inputRms = Rms(input.Samples.Span[2_000..]);
        var outputRms = Rms(output.Samples.Span[2_000..]);

        Assert.True(outputRms < inputRms * 0.02,
            $"Expected strong notch rejection; input RMS {inputRms}, output RMS {outputRms}.");
    }

    [Theory]
    [InlineData(500.0)]
    [InlineData(8_000.0)]
    public void Apply_PreservesFrequenciesAwayFromNotch(double frequencyHz)
    {
        const int sampleRate = 48_000;
        var input = _renderer.Render(new SineToneRequest(sampleRate, frequencyHz, 0.25, 0.8));

        var output = _processor.Apply(input, new NotchFilterRequest(4_000, 1.0));
        var inputRms = Rms(input.Samples.Span[2_000..]);
        var outputRms = Rms(output.Samples.Span[2_000..]);

        Assert.InRange(outputRms / inputRms, 0.95, 1.05);
    }

    [Fact]
    public void Apply_IsDeterministicAndDoesNotMutateInput()
    {
        var input = _renderer.Render(new SineToneRequest(44_100, 1_000, 0.1, 0.7));
        var original = input.Samples.ToArray();

        var first = _processor.Apply(input, new NotchFilterRequest(1_000, 2.0));
        var second = _processor.Apply(input, new NotchFilterRequest(1_000, 2.0));

        Assert.Equal(original, input.Samples.ToArray());
        Assert.Equal(first.Samples.ToArray(), second.Samples.ToArray());
        Assert.Equal(input.SampleRateHz, first.SampleRateHz);
        Assert.Equal(input.FrameCount, first.FrameCount);
        Assert.All(first.Samples.ToArray(), sample => Assert.True(float.IsFinite(sample)));
    }

    [Theory]
    [InlineData(0.0, 1.0)]
    [InlineData(-1.0, 1.0)]
    [InlineData(24_000.0, 1.0)]
    [InlineData(double.NaN, 1.0)]
    [InlineData(1_000.0, 0.0)]
    [InlineData(1_000.0, -1.0)]
    [InlineData(1_000.0, 20.01)]
    [InlineData(1_000.0, double.PositiveInfinity)]
    public void Apply_RejectsInvalidParameters(double centerFrequencyHz, double q)
    {
        var input = _renderer.Render(new SineToneRequest(48_000, 440, 0.01));

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            _processor.Apply(input, new NotchFilterRequest(centerFrequencyHz, q)));
    }

    [Fact]
    public void Apply_RejectsNullArguments()
    {
        var input = _renderer.Render(new SineToneRequest(48_000, 440, 0.01));

        Assert.Throws<ArgumentNullException>(() => _processor.Apply(input, null!));
        Assert.Throws<ArgumentNullException>(() => _processor.Apply(null!, new NotchFilterRequest(1_000)));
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
