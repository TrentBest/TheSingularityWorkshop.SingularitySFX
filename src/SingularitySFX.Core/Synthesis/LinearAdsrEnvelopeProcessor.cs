namespace SingularitySFX.Core.Synthesis;

/// <summary>
/// Describes a linear amplitude envelope applied to an existing signal.
/// Stage durations are rounded to the nearest output frame.
/// </summary>
/// <param name="AttackSeconds">Time from silence to full level.</param>
/// <param name="DecaySeconds">Time from full level to the sustain level.</param>
/// <param name="SustainLevel">Linear gain held between decay and release, in [0, 1].</param>
/// <param name="ReleaseSeconds">Time from the sustain level to silence at the end of the signal.</param>
public sealed record LinearAdsrEnvelopeRequest(
    double AttackSeconds,
    double DecaySeconds,
    double SustainLevel,
    double ReleaseSeconds);

/// <summary>
/// Applies a bounded, linear attack/decay/sustain/release gain curve to an offline signal.
/// The input is not mutated and the output retains its sample rate and frame count.
/// </summary>
public sealed class LinearAdsrEnvelopeProcessor
{
    public RenderedSignal Apply(RenderedSignal signal, LinearAdsrEnvelopeRequest envelope)
    {
        ArgumentNullException.ThrowIfNull(signal);
        ArgumentNullException.ThrowIfNull(envelope);

        ValidateDuration(envelope.AttackSeconds, nameof(envelope.AttackSeconds));
        ValidateDuration(envelope.DecaySeconds, nameof(envelope.DecaySeconds));
        ValidateDuration(envelope.ReleaseSeconds, nameof(envelope.ReleaseSeconds));

        if (!double.IsFinite(envelope.SustainLevel) ||
            envelope.SustainLevel < 0.0 ||
            envelope.SustainLevel > 1.0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(envelope),
                envelope.SustainLevel,
                "Sustain level must be finite and within the inclusive range [0, 1].");
        }

        var attackFrames = ToFrameCount(envelope.AttackSeconds, signal.SampleRateHz);
        var decayFrames = ToFrameCount(envelope.DecaySeconds, signal.SampleRateHz);
        var releaseFrames = ToFrameCount(envelope.ReleaseSeconds, signal.SampleRateHz);

        if ((long)attackFrames + decayFrames + releaseFrames > signal.FrameCount)
        {
            throw new ArgumentOutOfRangeException(
                nameof(envelope),
                "Attack, decay, and release stages must fit within the input signal.");
        }

        var samples = new float[signal.FrameCount];
        var input = signal.Samples.Span;
        var sustainStart = attackFrames + decayFrames;
        var releaseStart = signal.FrameCount - releaseFrames;

        for (var frame = 0; frame < samples.Length; frame++)
        {
            double gain;

            if (frame < attackFrames)
            {
                gain = Interpolate(0.0, 1.0, frame, attackFrames);
            }
            else if (frame < sustainStart)
            {
                gain = Interpolate(1.0, envelope.SustainLevel, frame - attackFrames, decayFrames);
            }
            else if (releaseFrames > 0 && frame >= releaseStart)
            {
                gain = Interpolate(
                    envelope.SustainLevel,
                    0.0,
                    frame - releaseStart,
                    releaseFrames);
            }
            else
            {
                gain = envelope.SustainLevel;
            }

            samples[frame] = (float)(input[frame] * gain);
        }

        return new RenderedSignal(signal.SampleRateHz, samples);
    }

    private static void ValidateDuration(double seconds, string parameterName)
    {
        if (!double.IsFinite(seconds) || seconds < 0.0 || seconds > SineToneRenderer.MaximumDurationSeconds)
        {
            throw new ArgumentOutOfRangeException(
                parameterName,
                seconds,
                $"Stage duration must be finite and within [0, {SineToneRenderer.MaximumDurationSeconds}] seconds.");
        }
    }

    private static int ToFrameCount(double seconds, int sampleRateHz) =>
        checked((int)Math.Round(seconds * sampleRateHz, MidpointRounding.AwayFromZero));

    private static double Interpolate(double start, double end, int frame, int frameCount)
    {
        if (frameCount <= 1)
        {
            return end;
        }

        var progress = (double)frame / (frameCount - 1);
        return start + ((end - start) * progress);
    }
}
