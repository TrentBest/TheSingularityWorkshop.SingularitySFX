namespace SingularitySFX.Core.Synthesis;

/// <summary>
/// Describes a non-negative linear amplitude multiplier.
/// A ratio of 1 preserves amplitude, 0 produces silence, and values above 1 amplify.
/// </summary>
/// <param name="AmplitudeRatio">Finite, non-negative amplitude multiplier.</param>
public sealed record LinearGainRequest(double AmplitudeRatio);

/// <summary>
/// Applies a linear amplitude multiplier to an offline signal without mutating its input.
/// Output sample rate, channel count, and frame count are preserved. Values are not clipped;
/// downstream encoders own format-specific clipping or quantization.
/// </summary>
public sealed class LinearGainProcessor
{
    public RenderedSignal Apply(RenderedSignal signal, LinearGainRequest request)
    {
        ArgumentNullException.ThrowIfNull(signal);
        ArgumentNullException.ThrowIfNull(request);

        if (!double.IsFinite(request.AmplitudeRatio) || request.AmplitudeRatio < 0.0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(request),
                request.AmplitudeRatio,
                "Amplitude ratio must be finite and non-negative.");
        }

        var input = signal.Samples.Span;
        var samples = new float[input.Length];

        for (var frame = 0; frame < samples.Length; frame++)
        {
            var scaled = input[frame] * request.AmplitudeRatio;
            if (!double.IsFinite(scaled) || scaled > float.MaxValue || scaled < -float.MaxValue)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(request),
                    request.AmplitudeRatio,
                    "Amplitude ratio produces a sample outside the finite float32 range.");
            }

            samples[frame] = (float)scaled;
        }

        return new RenderedSignal(signal.SampleRateHz, samples);
    }
}
