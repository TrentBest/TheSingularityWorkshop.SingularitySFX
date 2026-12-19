using SingularitySFX.Core.Synthesis;

namespace SingularitySFX.Core.Analysis;

/// <summary>
/// A Hann-windowed single-frequency projection. Magnitude is in the same units as
/// the input samples; phase is in radians. This is not a peak-frequency estimate.
/// </summary>
public sealed record ModalProjectionResult(
    int ModeNumber,
    double ExpectedFrequencyHz,
    double ProjectionMagnitude,
    double PhaseRadians,
    int FrameCount,
    int SampleRateHz);

/// <summary>
/// Projects a rendered mono signal onto ideal-string modal frequencies derived from
/// a versioned instrument definition. The result is a targeted spectral evidence
/// primitive, not proof that a mode is physically present or an acoustic calibration.
/// </summary>
public static class ModalProjectionAnalyzer
{
    public static IReadOnlyList<ModalProjectionResult> Analyze(
        RenderedSignal signal,
        PluckedStringInstrumentDefinition instrument,
        IEnumerable<int> modeNumbers)
    {
        ArgumentNullException.ThrowIfNull(signal);
        ArgumentNullException.ThrowIfNull(instrument);
        ArgumentNullException.ThrowIfNull(modeNumbers);

        if (signal.FrameCount < 3)
            throw new ArgumentException("At least three frames are required for Hann-windowed analysis.", nameof(signal));

        var requestedModes = modeNumbers.ToArray();
        if (requestedModes.Length == 0)
            throw new ArgumentException("At least one mode number is required.", nameof(modeNumbers));
        if (requestedModes.Any(mode => mode is < 1 or > PluckedStringRenderer.MaximumModes))
            throw new ArgumentOutOfRangeException(nameof(modeNumbers), "Mode numbers must be within the supported ideal-string mode range.");
        if (requestedModes.Distinct().Count() != requestedModes.Length)
            throw new ArgumentException("Mode numbers must be unique.", nameof(modeNumbers));

        var fundamentalHz = Math.Sqrt(instrument.TensionNewtons / instrument.LinearDensityKilogramsPerMeter) /
            (2.0 * instrument.SpeakingLengthMeters);
        var samples = signal.Samples.Span;
        foreach (var sample in samples)
            if (!float.IsFinite(sample))
                throw new ArgumentException("Signal samples must be finite.", nameof(signal));

        var windowSum = 0.0;
        for (var frame = 0; frame < signal.FrameCount; frame++)
            windowSum += 0.5 - 0.5 * Math.Cos(2.0 * Math.PI * frame / (signal.FrameCount - 1));

        var results = new List<ModalProjectionResult>(requestedModes.Length);
        foreach (var mode in requestedModes)
        {
            var frequency = fundamentalHz * mode;
            if (!double.IsFinite(frequency) || frequency >= signal.SampleRateHz / 2.0)
                throw new ArgumentOutOfRangeException(nameof(modeNumbers), mode,
                    "Every requested ideal-string mode must be strictly below Nyquist.");

            var real = 0.0;
            var imaginary = 0.0;
            var angularStep = 2.0 * Math.PI * frequency / signal.SampleRateHz;
            for (var frame = 0; frame < signal.FrameCount; frame++)
            {
                var window = 0.5 - 0.5 * Math.Cos(2.0 * Math.PI * frame / (signal.FrameCount - 1));
                var weighted = samples[frame] * window;
                var angle = angularStep * frame;
                real += weighted * Math.Cos(angle);
                imaginary -= weighted * Math.Sin(angle);
            }

            results.Add(new ModalProjectionResult(
                mode,
                frequency,
                2.0 * Math.Sqrt(real * real + imaginary * imaginary) / windowSum,
                Math.Atan2(imaginary, real),
                signal.FrameCount,
                signal.SampleRateHz));
        }

        return results.AsReadOnly();
    }
}
