namespace SingularitySFX.Core.Synthesis;

/// <summary>
/// Request for bounded offline mono uniform-noise synthesis. The non-zero 32-bit
/// seed identifies a repeatable xorshift32 sequence; it is not a cryptographic RNG.
/// </summary>
public sealed record SeededNoiseRequest(
    int SampleRateHz,
    double DurationSeconds,
    uint Seed,
    double Amplitude = 0.25);

/// <summary>
/// Deterministic offline uniform-noise source using the explicitly specified
/// xorshift32 recurrence. Each state transition applies XOR/shift operations by
/// 13, 17, and 5 bits; the upper 24 bits map uniformly to [-1, 1). This is a
/// reproducible utility generator, not a cryptographic or statistically certified
/// noise source. No device, scheduler, file-system, or host dependencies.
/// </summary>
public sealed class SeededNoiseRenderer
{
    public RenderedSignal Render(SeededNoiseRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (request.SampleRateHz is < SineToneRenderer.MinimumSampleRateHz or > SineToneRenderer.MaximumSampleRateHz)
            throw new ArgumentOutOfRangeException(nameof(request), request.SampleRateHz, "Unsupported sample rate.");
        if (!double.IsFinite(request.DurationSeconds) || request.DurationSeconds <= 0.0 ||
            request.DurationSeconds > SineToneRenderer.MaximumDurationSeconds)
            throw new ArgumentOutOfRangeException(nameof(request), request.DurationSeconds, "Duration is outside the supported range.");
        if (request.Seed == 0)
            throw new ArgumentOutOfRangeException(nameof(request), request.Seed, "Seed must be non-zero for xorshift32.");
        if (!double.IsFinite(request.Amplitude) || request.Amplitude < 0.0 || request.Amplitude > 1.0)
            throw new ArgumentOutOfRangeException(nameof(request), request.Amplitude, "Amplitude must be finite and within [0, 1].");

        var frameCount = checked((int)Math.Round(
            request.DurationSeconds * request.SampleRateHz,
            MidpointRounding.AwayFromZero));
        if (frameCount < 1)
            throw new ArgumentOutOfRangeException(nameof(request), request.DurationSeconds, "Duration must produce at least one frame.");

        var samples = new float[frameCount];
        var state = request.Seed;
        for (var frame = 0; frame < samples.Length; frame++)
        {
            state ^= state << 13;
            state ^= state >> 17;
            state ^= state << 5;

            // Use the high 24 bits to form a uniform value in [-1, 1).
            var unit = (state >> 8) / 16_777_216.0;
            samples[frame] = (float)((unit * 2.0 - 1.0) * request.Amplitude);
        }

        return new RenderedSignal(request.SampleRateHz, samples);
    }
}
