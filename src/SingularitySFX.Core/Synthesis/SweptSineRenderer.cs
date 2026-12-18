namespace SingularitySFX.Core.Synthesis;

/// <summary>
/// Describes a bounded offline mono linear-frequency-sweep (chirp) render.
/// Frequency changes linearly from <see cref="StartFrequencyHz"/> at the start
/// of the requested interval to <see cref="EndFrequencyHz"/> at its end.
/// </summary>
/// <param name="SampleRateHz">Output sample rate, in samples per second.</param>
/// <param name="StartFrequencyHz">Instantaneous frequency at time zero, strictly below Nyquist.</param>
/// <param name="EndFrequencyHz">Instantaneous frequency at the requested interval end, strictly below Nyquist.</param>
/// <param name="DurationSeconds">Requested duration, rounded to the nearest output frame.</param>
/// <param name="Amplitude">Peak linear amplitude in the inclusive range [0, 1].</param>
/// <param name="PhaseRadians">Initial oscillator phase in radians.</param>
public sealed record SweptSineRequest(
    int SampleRateHz,
    double StartFrequencyHz,
    double EndFrequencyHz,
    double DurationSeconds,
    double Amplitude = 0.5,
    double PhaseRadians = 0.0);

/// <summary>
/// Renders a deterministic, bounded offline linear-frequency-sweep source.
/// This is a mono source stimulus useful for excitation and response
/// characterization; it does not measure a system or infer acoustic properties.
/// </summary>
public sealed class SweptSineRenderer
{
    public RenderedSignal Render(SweptSineRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (request.SampleRateHz is < SineToneRenderer.MinimumSampleRateHz or > SineToneRenderer.MaximumSampleRateHz)
            throw new ArgumentOutOfRangeException(nameof(request), request.SampleRateHz, "Unsupported sample rate.");

        var nyquistHz = request.SampleRateHz / 2.0;
        if (!double.IsFinite(request.StartFrequencyHz) ||
            request.StartFrequencyHz <= 0.0 ||
            request.StartFrequencyHz >= nyquistHz)
            throw new ArgumentOutOfRangeException(nameof(request), request.StartFrequencyHz,
                "Start frequency must be finite, positive, and strictly below Nyquist.");

        if (!double.IsFinite(request.EndFrequencyHz) ||
            request.EndFrequencyHz <= 0.0 ||
            request.EndFrequencyHz >= nyquistHz)
            throw new ArgumentOutOfRangeException(nameof(request), request.EndFrequencyHz,
                "End frequency must be finite, positive, and strictly below Nyquist.");

        if (!double.IsFinite(request.DurationSeconds) ||
            request.DurationSeconds <= 0.0 ||
            request.DurationSeconds > SineToneRenderer.MaximumDurationSeconds)
            throw new ArgumentOutOfRangeException(nameof(request), request.DurationSeconds,
                $"Duration must be finite, positive, and no greater than {SineToneRenderer.MaximumDurationSeconds} seconds.");

        if (!double.IsFinite(request.Amplitude) || request.Amplitude < 0.0 || request.Amplitude > 1.0)
            throw new ArgumentOutOfRangeException(nameof(request), request.Amplitude,
                "Amplitude must be finite and within the inclusive range [0, 1].");

        if (!double.IsFinite(request.PhaseRadians))
            throw new ArgumentOutOfRangeException(nameof(request), request.PhaseRadians, "Initial phase must be finite.");

        var frameCount = checked((int)Math.Round(
            request.DurationSeconds * request.SampleRateHz,
            MidpointRounding.AwayFromZero));
        if (frameCount < 1)
            throw new ArgumentOutOfRangeException(nameof(request), request.DurationSeconds,
                "Duration must produce at least one output frame.");

        // Integrate f(t) = f0 + k*t to obtain phase(t) = phase0 + 2π(f0*t + k*t²/2).
        // The sweep reaches EndFrequencyHz at the requested interval boundary.
        var sweepRateHzPerSecond = (request.EndFrequencyHz - request.StartFrequencyHz) / request.DurationSeconds;
        var samples = new float[frameCount];
        for (var frame = 0; frame < samples.Length; frame++)
        {
            var timeSeconds = (double)frame / request.SampleRateHz;
            var cycles = request.StartFrequencyHz * timeSeconds +
                         0.5 * sweepRateHzPerSecond * timeSeconds * timeSeconds;
            var phase = request.PhaseRadians + (2.0 * Math.PI * cycles);
            samples[frame] = (float)(request.Amplitude * Math.Sin(phase));
        }

        return new RenderedSignal(request.SampleRateHz, samples);
    }
}
