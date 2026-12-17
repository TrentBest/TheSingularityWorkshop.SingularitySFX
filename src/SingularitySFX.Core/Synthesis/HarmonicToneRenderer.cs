namespace SingularitySFX.Core.Synthesis;

/// <summary>A sinusoidal partial whose frequency is an integer multiple of the fundamental.</summary>
public sealed record HarmonicPartial(int HarmonicNumber, double Amplitude, double PhaseRadians = 0.0);

/// <summary>Bounded additive mono synthesis request. Partial amplitudes sum to at most one.</summary>
public sealed class HarmonicToneRequest
{
    public HarmonicToneRequest(
        int SampleRateHz,
        double FundamentalFrequencyHz,
        double DurationSeconds,
        IReadOnlyList<HarmonicPartial> Partials,
        double Amplitude = 0.5)
    {
        ArgumentNullException.ThrowIfNull(Partials);
        this.SampleRateHz = SampleRateHz;
        this.FundamentalFrequencyHz = FundamentalFrequencyHz;
        this.DurationSeconds = DurationSeconds;
        this.Partials = Array.AsReadOnly(Partials.ToArray());
        this.Amplitude = Amplitude;
    }

    public int SampleRateHz { get; }
    public double FundamentalFrequencyHz { get; }
    public double DurationSeconds { get; }
    public IReadOnlyList<HarmonicPartial> Partials { get; }
    public double Amplitude { get; }
}

/// <summary>
/// Deterministic offline additive harmonic renderer. It performs no normalization,
/// clipping, device access, or real-time scheduling.
/// </summary>
public sealed class HarmonicToneRenderer
{
    public RenderedSignal Render(HarmonicToneRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (request.SampleRateHz is < SineToneRenderer.MinimumSampleRateHz or > SineToneRenderer.MaximumSampleRateHz)
            throw new ArgumentOutOfRangeException(nameof(request), request.SampleRateHz, "Unsupported sample rate.");
        if (!double.IsFinite(request.FundamentalFrequencyHz) || request.FundamentalFrequencyHz <= 0.0 ||
            request.FundamentalFrequencyHz >= request.SampleRateHz / 2.0)
            throw new ArgumentOutOfRangeException(nameof(request), request.FundamentalFrequencyHz, "Fundamental must be finite, positive, and below Nyquist.");
        if (!double.IsFinite(request.DurationSeconds) || request.DurationSeconds <= 0.0 ||
            request.DurationSeconds > SineToneRenderer.MaximumDurationSeconds)
            throw new ArgumentOutOfRangeException(nameof(request), request.DurationSeconds, "Duration is outside the supported range.");
        if (!double.IsFinite(request.Amplitude) || request.Amplitude < 0.0 || request.Amplitude > 1.0)
            throw new ArgumentOutOfRangeException(nameof(request), request.Amplitude, "Master amplitude must be within [0, 1].");

        ArgumentNullException.ThrowIfNull(request.Partials);
        var partials = request.Partials.ToArray();
        if (partials.Length == 0)
            throw new ArgumentException("At least one partial is required.", nameof(request));

        var harmonics = new HashSet<int>();
        double amplitudeSum = 0.0;
        foreach (var partial in partials)
        {
            if (partial is null)
                throw new ArgumentException("Partials cannot contain null entries.", nameof(request));
            if (partial.HarmonicNumber < 1 ||
                request.FundamentalFrequencyHz * partial.HarmonicNumber >= request.SampleRateHz / 2.0)
                throw new ArgumentOutOfRangeException(nameof(request), partial.HarmonicNumber, "Harmonic frequency must be below Nyquist.");
            if (!harmonics.Add(partial.HarmonicNumber))
                throw new ArgumentException("Harmonic numbers must be unique.", nameof(request));
            if (!double.IsFinite(partial.Amplitude) || partial.Amplitude < 0.0 || partial.Amplitude > 1.0)
                throw new ArgumentOutOfRangeException(nameof(request), partial.Amplitude, "Partial amplitude must be within [0, 1].");
            if (!double.IsFinite(partial.PhaseRadians))
                throw new ArgumentOutOfRangeException(nameof(request), partial.PhaseRadians, "Partial phase must be finite.");
            amplitudeSum += partial.Amplitude;
        }

        if (amplitudeSum > 1.0)
            throw new ArgumentOutOfRangeException(nameof(request), amplitudeSum, "Partial amplitudes must sum to no more than 1.0.");

        var frameCount = checked((int)Math.Round(request.DurationSeconds * request.SampleRateHz, MidpointRounding.AwayFromZero));
        if (frameCount < 1)
            throw new ArgumentOutOfRangeException(nameof(request), request.DurationSeconds, "Duration must produce at least one frame.");

        var samples = new float[frameCount];
        foreach (var partial in partials)
        {
            var step = (2.0 * Math.PI * request.FundamentalFrequencyHz * partial.HarmonicNumber) / request.SampleRateHz;
            var amplitude = request.Amplitude * partial.Amplitude;
            for (var frame = 0; frame < frameCount; frame++)
                samples[frame] += (float)(amplitude * Math.Sin(partial.PhaseRadians + (step * frame)));
        }

        return new RenderedSignal(request.SampleRateHz, samples);
    }
}
