using SingularitySFX.Core.Analysis;
using SingularitySFX.Core.Synthesis;
using Xunit;

namespace SingularitySFX.Core.Tests.Analysis;

public sealed class SignalComparisonTests
{
    [Fact]
    public void Compare_IdenticalSignalsHasZeroResidual()
    {
        var signal = new SineToneRenderer().Render(new SineToneRequest(48_000, 440, 0.02, 0.5));

        var result = SignalComparison.Compare(signal, signal);

        Assert.Equal(0, result.RootMeanSquareError);
        Assert.Equal(0, result.PeakAbsoluteError);
        Assert.Equal(0, result.MeanError);
        Assert.Equal(0, result.NormalizedRootMeanSquareError);
        Assert.Equal(signal.FrameCount, result.FrameCount);
    }

    [Fact]
    public void Compare_ReportsResidualMetricsForDifferentAmplitude()
    {
        var renderer = new SineToneRenderer();
        var reference = renderer.Render(new SineToneRequest(48_000, 440, 0.02, 0.25));
        var observed = renderer.Render(new SineToneRequest(48_000, 440, 0.02, 0.35));

        var result = SignalComparison.Compare(reference, observed);
        var expectedRmse = Math.Sqrt(reference.Samples.Span.ToArray()
            .Zip(observed.Samples.Span.ToArray(), (a, b) => Math.Pow(b - a, 2))
            .Average());

        Assert.Equal(expectedRmse, result.RootMeanSquareError, 12);
        Assert.True(result.PeakAbsoluteError > 0);
        Assert.NotEqual(0, result.MeanError);
        Assert.NotNull(result.NormalizedRootMeanSquareError);
    }

    [Fact]
    public void Compare_ZeroReferenceLeavesNormalizedErrorUndefined()
    {
        var renderer = new SineToneRenderer();
        var reference = renderer.Render(new SineToneRequest(48_000, 440, 0.02, 0));
        var observed = renderer.Render(new SineToneRequest(48_000, 440, 0.02, 0));

        Assert.Null(SignalComparison.Compare(reference, observed).NormalizedRootMeanSquareError);
    }

    [Fact]
    public void Compare_RejectsDifferentSampleRatesAndFrameCounts()
    {
        var renderer = new SineToneRenderer();
        var reference = renderer.Render(new SineToneRequest(48_000, 440, 0.02));
        var differentRate = renderer.Render(new SineToneRequest(44_100, 440, 0.02));
        var differentLength = renderer.Render(new SineToneRequest(48_000, 440, 0.03));

        Assert.Throws<ArgumentException>(() => SignalComparison.Compare(reference, differentRate));
        Assert.Throws<ArgumentException>(() => SignalComparison.Compare(reference, differentLength));
    }
}
