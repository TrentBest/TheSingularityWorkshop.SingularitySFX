using SingularitySFX.Core.Synthesis;
using Xunit;

namespace SingularitySFX.Core.Tests.Synthesis;

public sealed class SignalProcessorPipelineTests
{
    private readonly SineToneRenderer _renderer = new();

    [Fact]
    public void Apply_ExecutesStagesInDeclaredOrderAndExposesStableStageIds()
    {
        var signal = _renderer.Render(new SineToneRequest(48_000, 440, 0.01, 0.5));
        var pipeline = new SignalProcessorPipeline(
        [
            new SignalProcessorStage("gain-half", input =>
                new LinearGainProcessor().Apply(input, new LinearGainRequest(0.5))),
            new SignalProcessorStage("gain-double", input =>
                new LinearGainProcessor().Apply(input, new LinearGainRequest(2.0)))
        ]);

        var output = pipeline.Apply(signal);

        Assert.Equal(new[] { "gain-half", "gain-double" }, pipeline.StageIds);
        Assert.Equal(signal.SampleRateHz, output.SampleRateHz);
        Assert.Equal(signal.FrameCount, output.FrameCount);
        Assert.Equal(signal.Samples.ToArray(), output.Samples.ToArray());
    }

    [Fact]
    public void Apply_PreservesInputAndIsRepeatable()
    {
        var signal = _renderer.Render(new SineToneRequest(48_000, 440, 0.01, 0.5));
        var original = signal.Samples.ToArray();
        var pipeline = new SignalProcessorPipeline(
        [
            new SignalProcessorStage("tremolo", input =>
                new TremoloProcessor().Apply(input, new TremoloRequest(5, 0.4)))
        ]);

        var first = pipeline.Apply(signal);
        var second = pipeline.Apply(signal);

        Assert.Equal(original, signal.Samples.ToArray());
        Assert.Equal(first.Samples.ToArray(), second.Samples.ToArray());
    }

    [Fact]
    public void Constructor_RejectsEmptyNullAndDuplicateStages()
    {
        Assert.Throws<ArgumentException>(() => new SignalProcessorPipeline([]));
        Assert.Throws<ArgumentException>(() =>
            new SignalProcessorPipeline([null!]));
        Assert.Throws<ArgumentException>(() =>
            new SignalProcessorPipeline([
                new SignalProcessorStage("same", input => input),
                new SignalProcessorStage("same", input => input)
            ]));
    }

    [Fact]
    public void Apply_ReportsTheStageThatFailed()
    {
        var pipeline = new SignalProcessorPipeline(
        [
            new SignalProcessorStage("rendered-gain", _ =>
                throw new ArgumentOutOfRangeException("gain"))
        ]);
        var signal = _renderer.Render(new SineToneRequest(48_000, 440, 0.01));

        var exception = Assert.Throws<SignalProcessorStageException>(() => pipeline.Apply(signal));

        Assert.Equal("rendered-gain", exception.StageId);
        Assert.IsType<ArgumentOutOfRangeException>(exception.InnerException);
    }

    [Fact]
    public void Apply_ReportsOuterStageWhenNestedPipelineFails()
    {
        var inner = new SignalProcessorPipeline(
        [
            new SignalProcessorStage("inner-filter", _ =>
                throw new ArgumentOutOfRangeException("cutoff"))
        ]);
        var outer = new SignalProcessorPipeline(
        [
            new SignalProcessorStage("instrument-chain", inner.Apply)
        ]);
        var signal = _renderer.Render(new SineToneRequest(48_000, 440, 0.01));

        var exception = Assert.Throws<SignalProcessorStageException>(() => outer.Apply(signal));

        Assert.Equal("instrument-chain", exception.StageId);
        var nested = Assert.IsType<SignalProcessorStageException>(exception.InnerException);
        Assert.Equal("inner-filter", nested.StageId);
        Assert.IsType<ArgumentOutOfRangeException>(nested.InnerException);
    }

    [Fact]
    public void Apply_RejectsStagesThatChangeSignalDimensions()
    {
        var signal = _renderer.Render(new SineToneRequest(48_000, 440, 0.01));
        var shorter = _renderer.Render(new SineToneRequest(48_000, 440, 0.005));
        var pipeline = new SignalProcessorPipeline(
        [
            new SignalProcessorStage("invalid-resampler", _ => shorter)
        ]);

        var exception = Assert.Throws<SignalProcessorStageException>(() => pipeline.Apply(signal));

        Assert.Equal("invalid-resampler", exception.StageId);
        Assert.Contains("frame count", exception.InnerException!.Message);
    }
}
