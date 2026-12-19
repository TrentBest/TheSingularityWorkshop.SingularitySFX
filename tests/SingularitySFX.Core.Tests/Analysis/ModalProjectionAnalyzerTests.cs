using SingularitySFX.Core.Analysis;
using SingularitySFX.Core.Synthesis;
using Xunit;

namespace SingularitySFX.Core.Tests.Analysis;

public sealed class ModalProjectionAnalyzerTests
{
    private static PluckedStringInstrumentDefinition CreateDefinition() =>
        new("string.a", "rev-1", 0.65, 70, 0.0005, 2, 0.23, 0.002);

    [Fact]
    public void Analyze_FindsExpectedFundamentalProjectionInRenderedString()
    {
        var definition = CreateDefinition();
        var signal = new PluckedStringRenderer().Render(definition.CreatePerformance(48_000, 0.25));

        var result = Assert.Single(ModalProjectionAnalyzer.Analyze(signal, definition, new[] { 1 }));

        Assert.Equal(1, result.ModeNumber);
        Assert.Equal(Math.Sqrt(70.0 / 0.0005) / (2.0 * 0.65), result.ExpectedFrequencyHz, 10);
        Assert.True(result.ProjectionMagnitude > 0);
        Assert.Equal(signal.FrameCount, result.FrameCount);
        Assert.Equal(signal.SampleRateHz, result.SampleRateHz);
    }

    [Fact]
    public void Analyze_ReturnsRequestedModesInCallerOrder()
    {
        var definition = CreateDefinition();
        var signal = new PluckedStringRenderer().Render(definition.CreatePerformance(48_000, 0.25));

        var results = ModalProjectionAnalyzer.Analyze(signal, definition, new[] { 3, 1, 2 });

        Assert.Equal(new[] { 3, 1, 2 }, results.Select(result => result.ModeNumber));
        Assert.Equal(results[0].ExpectedFrequencyHz / 3, results[1].ExpectedFrequencyHz, 10);
        Assert.Equal(results[0].ExpectedFrequencyHz * 2 / 3, results[2].ExpectedFrequencyHz, 10);
    }

    [Fact]
    public void Analyze_RejectsEmptyDuplicateInvalidAndAboveNyquistModes()
    {
        var definition = CreateDefinition();
        var signal = new PluckedStringRenderer().Render(definition.CreatePerformance(8_000, 0.1));

        Assert.Throws<ArgumentException>(() => ModalProjectionAnalyzer.Analyze(signal, definition, Array.Empty<int>()));
        Assert.Throws<ArgumentException>(() => ModalProjectionAnalyzer.Analyze(signal, definition, new[] { 1, 1 }));
        Assert.Throws<ArgumentOutOfRangeException>(() => ModalProjectionAnalyzer.Analyze(signal, definition, new[] { 0 }));
        Assert.Throws<ArgumentOutOfRangeException>(() => ModalProjectionAnalyzer.Analyze(signal, definition, new[] { 128 }));
    }

    [Fact]
    public void Analyze_RejectsNullInputsAndTooShortSignals()
    {
        var definition = CreateDefinition();
        var signal = new SineToneRenderer().Render(new SineToneRequest(48_000, 440, 2.0 / 48_000));

        Assert.Throws<ArgumentNullException>(() => ModalProjectionAnalyzer.Analyze(null!, definition, new[] { 1 }));
        Assert.Throws<ArgumentNullException>(() => ModalProjectionAnalyzer.Analyze(signal, null!, new[] { 1 }));
        Assert.Throws<ArgumentException>(() => ModalProjectionAnalyzer.Analyze(signal, definition, new[] { 1 }));
    }
}
