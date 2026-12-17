namespace SingularitySFX.Core.Synthesis;

/// <summary>
/// Describes periodic amplitude modulation (tremolo) for an offline mono signal.
/// </summary>
/// <param name="RateHz">Modulation oscillator frequency, strictly below Nyquist.</param>
/// <param name="Depth">Attenuation depth in [0, 1]. Zero is transparent; one can reach silence.</param>
/// <param name="PhaseRadians">Initial modulation phase in radians.</param>
public sealed record TremoloRequest(
    double RateHz,
    double Depth,
    double PhaseRadians = 0.0);

/// <summary>
/// Applies deterministic unipolar sinusoidal amplitude modulation to an offline signal.
/// Per-frame gain is 1 - Depth * (1 - sin(phase + rate * time)) / 2, varying
/// from 1 - Depth to 1. This stage attenuates but never amplifies, preserves sample
/// rate and frame count, and does not mutate the input.
/// </summary>
public sealed class TremoloProcessor
{
    public RenderedSignal Apply(RenderedSignal signal, TremoloRequest request)
    {
        ArgumentNullException.ThrowIfNull(signal);
        ArgumentNullException.ThrowIfNull(request);

        if (!double.IsFinite(request.RateHz) ||
            request.RateHz <= 0.0 ||
            request.RateHz >= signal.SampleRateHz / 2.0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(request),
                request.RateHz,
                "Modulation rate must be finite, positive, and strictly below the Nyquist frequency.");
        }

        if (!double.IsFinite(request.Depth) || request.Depth < 0.0 || request.Depth > 1.0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(request),
                request.Depth,
                "Modulation depth must be finite and within the inclusive range [0, 1].");
        }

        if (!double.IsFinite(request.PhaseRadians))
        {
            throw new ArgumentOutOfRangeException(
                nameof(request),
                request.PhaseRadians,
                "Initial modulation phase must be finite.");
        }

        var input = signal.Samples.Span;
        var samples = new float[input.Length];
        var angularStep = (2.0 * Math.PI * request.RateHz) / signal.SampleRateHz;

        for (var frame = 0; frame < samples.Length; frame++)
        {
            var modulation = 0.5 * (1.0 - Math.Sin(request.PhaseRadians + (angularStep * frame)));
            var gain = 1.0 - (request.Depth * modulation);
            samples[frame] = (float)(input[frame] * gain);
        }

        return new RenderedSignal(signal.SampleRateHz, samples);
    }
}
