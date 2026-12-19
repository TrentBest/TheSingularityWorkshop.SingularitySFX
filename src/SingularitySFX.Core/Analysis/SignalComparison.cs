using SingularitySFX.Core.Synthesis;

namespace SingularitySFX.Core.Analysis;

/// <summary>
/// Sample-aligned comparison metrics for two mono offline signals. This quantifies
/// residual difference only; it does not align, calibrate, identify, or explain causes.
/// </summary>
public sealed record SignalComparisonResult(
    int SampleRateHz,
    int FrameCount,
    double RootMeanSquareError,
    double PeakAbsoluteError,
    double MeanError,
    double ReferenceRootMeanSquare,
    double? NormalizedRootMeanSquareError);

/// <summary>
/// Computes deterministic sample-domain residual metrics between a reference and an
/// observed signal with identical timebases. Callers are responsible for prior alignment
/// and for establishing that the two signals represent comparable physical quantities.
/// </summary>
public static class SignalComparison
{
    public static SignalComparisonResult Compare(
        RenderedSignal reference,
        RenderedSignal observed)
    {
        ArgumentNullException.ThrowIfNull(reference);
        ArgumentNullException.ThrowIfNull(observed);
        if (reference.SampleRateHz != observed.SampleRateHz)
            throw new ArgumentException("Signals must have the same sample rate.", nameof(observed));
        if (reference.FrameCount != observed.FrameCount)
            throw new ArgumentException("Signals must have the same frame count and aligned duration.", nameof(observed));

        var expected = reference.Samples.Span;
        var actual = observed.Samples.Span;
        double squaredError = 0;
        double squaredReference = 0;
        double signedError = 0;
        double peakError = 0;

        for (var frame = 0; frame < expected.Length; frame++)
        {
            var referenceSample = expected[frame];
            var observedSample = actual[frame];
            if (!float.IsFinite(referenceSample) || !float.IsFinite(observedSample))
                throw new ArgumentException("Signals must contain only finite samples.");

            var error = (double)observedSample - referenceSample;
            squaredError += error * error;
            squaredReference += (double)referenceSample * referenceSample;
            signedError += error;
            peakError = Math.Max(peakError, Math.Abs(error));
        }

        var count = expected.Length;
        var rmse = Math.Sqrt(squaredError / count);
        var referenceRms = Math.Sqrt(squaredReference / count);
        return new SignalComparisonResult(
            reference.SampleRateHz,
            count,
            rmse,
            peakError,
            signedError / count,
            referenceRms,
            referenceRms > 0 ? rmse / referenceRms : null);
    }
}
