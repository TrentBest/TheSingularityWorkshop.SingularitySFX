using SingularitySFX.Core.Synthesis;
using Xunit;

namespace SingularitySFX.Core.Tests.Synthesis;

public sealed class TremoloProcessorTests
{
    private readonly SineToneRenderer _renderer = new();
    private readonly TremoloProcessor _processor = new();

    [Fact]
    public void Apply_DepthZeroPreservesSamplesAndSignalMetadata()
    {
        var input = _renderer.Render(new SineToneRequest(8_000, 500, 0.01, 0.7, Math.PI / 2.0));

        var output = _processor.Apply(input, new TremoloRequest(1_000, 0.0));

        Assert.Equal(input.SampleRateHz, output.SampleRateHz);
        Assert.Equal(input.ChannelCount, output.ChannelCount);
        Assert.Equal(input.FrameCount, output.FrameCount);
        Assert.Equal(input.Samples.ToArray(), output.Samples.ToArray());
    }

    [Fact]
    public void Apply_UsesSinusoidalAttenuationWithoutAmplifying()
    {
        var input = _renderer.Render(new SineToneRequest(8_000, 500, 8.0 / 8_000, 1.0, Math.PI / 2.0));

        var output = _processor.Apply(input, new TremoloRequest(
            RateHz: 1_000,
            Depth: 1.0,
            PhaseRadians: -Math.PI / 2.0));

        Assert.Equal(0.0f, output.Samples.Span[0], precision: 5);
        Assert.Equal(0.353553f, output.Samples.Span[2], precision: 4);
        Assert.Equal(0.0f, output.Samples.Span[4], precision: 5);
        Assert.Equal(-0.353553f, output.Samples.Span[6], precision: 4);

        for (var frame = 0; frame < output.FrameCount; frame++)
        {
            Assert.InRange(
                Math.Abs(output.Samples.Span[frame]),
                0.0f,
                Math.Abs(input.Samples.Span[frame]) + 0.000001f);
        }
    }

    [Fact]
    public void Apply_IsDeterministicAndDoesNotMutateInput()
    {
        var input = _renderer.Render(new SineToneRequest(48_000, 440, 0.02, 0.8));
        var original = input.Samples.ToArray();
        var request = new TremoloRequest(5.5, 0.65, 0.25);

        var first = _processor.Apply(input, request);
        var second = _processor.Apply(input, request);

        Assert.Equal(first.Samples.ToArray(), second.Samples.ToArray());
        Assert.Equal(original, input.Samples.ToArray());
        Assert.Equal(input.FrameCount, first.FrameCount);
    }

    [Theory]
    [InlineData(0.0, 0.5, 0.0)]
    [InlineData(-1.0, 0.5, 0.0)]
    [InlineData(4_000.0, 0.5, 0.0)]
    [InlineData(double.NaN, 0.5, 0.0)]
    [InlineData(1_000.0, -0.1, 0.0)]
    [InlineData(1_000.0, 1.1, 0.0)]
    [InlineData(1_000.0, 0.5, double.PositiveInfinity)]
    public void Apply_RejectsInvalidParameters(double rate, double depth, double phase)
    {
        var input = _renderer.Render(new SineToneRequest(8_000, 500, 0.01));

        Assert.Throws<ArgumentOutOfRangeException>(() => _processor.Apply(
            input,
            new TremoloRequest(rate, depth, phase)));
    }

    [Fact]
    public void Apply_RejectsNullArguments()
    {
        var input = _renderer.Render(new SineToneRequest(48_000, 440, 0.01));

        Assert.Throws<ArgumentNullException>(() => _processor.Apply(input, null!));
        Assert.Throws<ArgumentNullException>(() => _processor.Apply(null!, new TremoloRequest(5.0, 0.5)));
    }
}
