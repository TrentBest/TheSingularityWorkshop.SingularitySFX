namespace SingularitySFX.Core.Synthesis;

/// <summary>
/// Describes a bounded, offline mono sine-tone render.
/// </summary>
/// <param name="SampleRateHz">Output sample rate, in samples per second.</param>
/// <param name="FrequencyHz">Oscillator frequency, strictly below Nyquist.</param>
/// <param name="DurationSeconds">Requested duration, rounded to the nearest output frame.</param>
/// <param name="Amplitude">Peak linear amplitude in the inclusive range [0, 1].</param>
/// <param name="PhaseRadians">Initial oscillator phase in radians.</param>
public sealed record SineToneRequest(
    int SampleRateHz,
    double FrequencyHz,
    double DurationSeconds,
    double Amplitude = 0.5,
    double PhaseRadians = 0.0);

/// <summary>
/// A mono, interleaved IEEE-754 float32 signal produced by an offline renderer.
/// The sample memory is exposed read-only to consumers.
/// </summary>
public sealed class RenderedSignal
{
    private readonly float[] _samples;

    internal RenderedSignal(int sampleRateHz, float[] samples)
    {
        SampleRateHz = sampleRateHz;
        _samples = samples;
    }

    public int SampleRateHz { get; }

    public int ChannelCount => 1;

    public int FrameCount => _samples.Length;

    public double DurationSeconds => (double)FrameCount / SampleRateHz;

    public ReadOnlyMemory<float> Samples => _samples;

    /// <summary>
    /// Imports an already-decoded mono float32 signal from a host-owned capture pipeline.
    /// The supplied samples are copied. This method does not decode native PCM, resample,
    /// downmix, normalize, or infer source channels; callers must declare and apply those
    /// policies before invoking the factory.
    /// </summary>
    /// <param name="sampleRateHz">Explicit sample rate for the supplied mono frames.</param>
    /// <param name="samples">Already-decoded mono IEEE-754 float32 samples.</param>
    /// <returns>A validated, immutable-by-copy mono signal.</returns>
    public static RenderedSignal FromSamples(int sampleRateHz, ReadOnlyMemory<float> samples)
    {
        if (sampleRateHz is < SineToneRenderer.MinimumSampleRateHz or > SineToneRenderer.MaximumSampleRateHz)
        {
            throw new ArgumentOutOfRangeException(
                nameof(sampleRateHz),
                sampleRateHz,
                $"Sample rate must be between {SineToneRenderer.MinimumSampleRateHz} and {SineToneRenderer.MaximumSampleRateHz} Hz.");
        }

        if (samples.IsEmpty)
            throw new ArgumentException("Imported signals must contain at least one sample frame.", nameof(samples));

        var maximumFrameCount = checked(sampleRateHz * (int)SineToneRenderer.MaximumDurationSeconds);
        if (samples.Length > maximumFrameCount)
        {
            throw new ArgumentOutOfRangeException(
                nameof(samples),
                samples.Length,
                $"Imported signals cannot exceed {SineToneRenderer.MaximumDurationSeconds} seconds.");
        }

        var snapshot = samples.ToArray();
        if (snapshot.Any(sample => !float.IsFinite(sample)))
            throw new ArgumentException("Imported signal samples must all be finite.", nameof(samples));

        return new RenderedSignal(sampleRateHz, snapshot);
    }
}

/// <summary>
/// Small deterministic offline synthesis primitive. It has no device, scheduler,
/// file-system, or host dependencies.
/// </summary>
public sealed class SineToneRenderer
{
    public const int MinimumSampleRateHz = 8_000;
    public const int MaximumSampleRateHz = 192_000;
    public const double MaximumDurationSeconds = 60.0;

    public RenderedSignal Render(SineToneRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (request.SampleRateHz is < MinimumSampleRateHz or > MaximumSampleRateHz)
        {
            throw new ArgumentOutOfRangeException(
                nameof(request),
                request.SampleRateHz,
                $"Sample rate must be between {MinimumSampleRateHz} and {MaximumSampleRateHz} Hz.");
        }

        if (!double.IsFinite(request.FrequencyHz) ||
            request.FrequencyHz <= 0.0 ||
            request.FrequencyHz >= request.SampleRateHz / 2.0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(request),
                request.FrequencyHz,
                "Frequency must be finite, positive, and strictly below the Nyquist frequency.");
        }

        if (!double.IsFinite(request.DurationSeconds) ||
            request.DurationSeconds <= 0.0 ||
            request.DurationSeconds > MaximumDurationSeconds)
        {
            throw new ArgumentOutOfRangeException(
                nameof(request),
                request.DurationSeconds,
                $"Duration must be finite, positive, and no greater than {MaximumDurationSeconds} seconds.");
        }

        if (!double.IsFinite(request.Amplitude) ||
            request.Amplitude < 0.0 ||
            request.Amplitude > 1.0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(request),
                request.Amplitude,
                "Amplitude must be finite and within the inclusive range [0, 1].");
        }

        if (!double.IsFinite(request.PhaseRadians))
        {
            throw new ArgumentOutOfRangeException(
                nameof(request),
                request.PhaseRadians,
                "Initial phase must be finite.");
        }

        var frameCount = checked((int)Math.Round(
            request.DurationSeconds * request.SampleRateHz,
            MidpointRounding.AwayFromZero));

        if (frameCount < 1)
        {
            throw new ArgumentOutOfRangeException(
                nameof(request),
                request.DurationSeconds,
                "Duration must produce at least one output frame.");
        }

        var samples = new float[frameCount];
        var angularStep = (2.0 * Math.PI * request.FrequencyHz) / request.SampleRateHz;

        for (var frame = 0; frame < samples.Length; frame++)
        {
            var value = request.Amplitude * Math.Sin(request.PhaseRadians + angularStep * frame);
            samples[frame] = (float)value;
        }

        return new RenderedSignal(request.SampleRateHz, samples);
    }
}
