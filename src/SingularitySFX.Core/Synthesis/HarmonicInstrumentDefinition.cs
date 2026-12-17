namespace SingularitySFX.Core.Synthesis;

/// <summary>
/// Reusable, pitch-independent harmonic instrument definition. It owns a validated
/// immutable spectrum; individual notes supply pitch, duration, and render settings.
/// </summary>
public sealed class HarmonicInstrumentDefinition
{
    public HarmonicInstrumentDefinition(string name, IReadOnlyList<HarmonicPartial> partials)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentNullException.ThrowIfNull(partials);

        Name = name;
        var snapshot = partials.ToArray();
        if (snapshot.Length == 0)
            throw new ArgumentException("An instrument must define at least one partial.", nameof(partials));

        var harmonics = new HashSet<int>();
        double amplitudeSum = 0.0;
        foreach (var partial in snapshot)
        {
            if (partial is null)
                throw new ArgumentException("Instrument partials cannot contain null entries.", nameof(partials));
            if (partial.HarmonicNumber < 1)
                throw new ArgumentOutOfRangeException(nameof(partials), partial.HarmonicNumber, "Harmonic numbers must be positive.");
            if (!harmonics.Add(partial.HarmonicNumber))
                throw new ArgumentException("Instrument harmonic numbers must be unique.", nameof(partials));
            if (!double.IsFinite(partial.Amplitude) || partial.Amplitude < 0.0 || partial.Amplitude > 1.0)
                throw new ArgumentOutOfRangeException(nameof(partials), partial.Amplitude, "Partial amplitude must be finite and within [0, 1].");
            if (!double.IsFinite(partial.PhaseRadians))
                throw new ArgumentOutOfRangeException(nameof(partials), partial.PhaseRadians, "Partial phase must be finite.");
            amplitudeSum += partial.Amplitude;
        }

        if (amplitudeSum > 1.0)
            throw new ArgumentOutOfRangeException(nameof(partials), amplitudeSum, "Partial amplitudes must sum to no more than 1.0.");

        Partials = Array.AsReadOnly(snapshot);
    }

    /// <summary>A human-readable instrument/preset identity; not a global registry key.</summary>
    public string Name { get; }

    /// <summary>The immutable, pitch-independent harmonic spectrum.</summary>
    public IReadOnlyList<HarmonicPartial> Partials { get; }

    /// <summary>Creates an independent note request using this instrument's spectrum.</summary>
    public HarmonicToneRequest CreateRenderRequest(
        int sampleRateHz,
        double fundamentalFrequencyHz,
        double durationSeconds,
        double amplitude = 0.5) =>
        new(sampleRateHz, fundamentalFrequencyHz, durationSeconds, Partials, amplitude);
}
