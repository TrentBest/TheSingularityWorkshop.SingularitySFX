namespace SingularitySFX.Core.Synthesis;

/// <summary>
/// A bounded, performer-driven pluck of an ideal flexible string.
/// All physical inputs use SI units; output samples are dimensionless relative displacement,
/// not calibrated acoustic pressure. This modal approximation excludes bridge/body coupling,
/// nonlinear stiffness, dispersion, sympathetic vibration, and measured radiation.
/// </summary>
public sealed class PluckedStringPerformance
{
    public PluckedStringPerformance(
        int sampleRateHz,
        double durationSeconds,
        double speakingLengthMeters,
        double tensionNewtons,
        double linearDensityKilogramsPerMeter,
        double pluckPositionFraction,
        double displacementMeters,
        double fundamentalDecaySeconds,
        double amplitude = 1.0)
    {
        SampleRateHz = sampleRateHz;
        DurationSeconds = durationSeconds;
        SpeakingLengthMeters = speakingLengthMeters;
        TensionNewtons = tensionNewtons;
        LinearDensityKilogramsPerMeter = linearDensityKilogramsPerMeter;
        PluckPositionFraction = pluckPositionFraction;
        DisplacementMeters = displacementMeters;
        FundamentalDecaySeconds = fundamentalDecaySeconds;
        Amplitude = amplitude;
    }

    public int SampleRateHz { get; }
    public double DurationSeconds { get; }
    public double SpeakingLengthMeters { get; }
    public double TensionNewtons { get; }
    public double LinearDensityKilogramsPerMeter { get; }
    public double PluckPositionFraction { get; }
    public double DisplacementMeters { get; }
    public double FundamentalDecaySeconds { get; }
    public double Amplitude { get; }
}

/// <summary>
/// Deterministic ideal-string modal renderer. Pluck position controls modal excitation;
/// tension, speaking length, and linear density determine the fundamental frequency.
/// This is a first physical source model, not a calibrated instrument or room renderer.
/// </summary>
public sealed class PluckedStringRenderer
{
    public const int MaximumModes = 128;

    public RenderedSignal Render(PluckedStringPerformance performance)
    {
        ArgumentNullException.ThrowIfNull(performance);
        if (performance.SampleRateHz is < SineToneRenderer.MinimumSampleRateHz or > SineToneRenderer.MaximumSampleRateHz)
            throw new ArgumentOutOfRangeException(nameof(performance), performance.SampleRateHz, "Unsupported sample rate.");
        if (!double.IsFinite(performance.DurationSeconds) || performance.DurationSeconds <= 0 ||
            performance.DurationSeconds > SineToneRenderer.MaximumDurationSeconds)
            throw new ArgumentOutOfRangeException(nameof(performance), performance.DurationSeconds, "Duration is outside the supported range.");
        if (!double.IsFinite(performance.SpeakingLengthMeters) || performance.SpeakingLengthMeters <= 0)
            throw new ArgumentOutOfRangeException(nameof(performance), performance.SpeakingLengthMeters, "Speaking length must be positive and finite.");
        if (!double.IsFinite(performance.TensionNewtons) || performance.TensionNewtons <= 0)
            throw new ArgumentOutOfRangeException(nameof(performance), performance.TensionNewtons, "Tension must be positive and finite.");
        if (!double.IsFinite(performance.LinearDensityKilogramsPerMeter) || performance.LinearDensityKilogramsPerMeter <= 0)
            throw new ArgumentOutOfRangeException(nameof(performance), performance.LinearDensityKilogramsPerMeter, "Linear density must be positive and finite.");
        if (!double.IsFinite(performance.PluckPositionFraction) || performance.PluckPositionFraction <= 0 || performance.PluckPositionFraction >= 1)
            throw new ArgumentOutOfRangeException(nameof(performance), performance.PluckPositionFraction, "Pluck position must be strictly inside the speaking length.");
        if (!double.IsFinite(performance.DisplacementMeters) || performance.DisplacementMeters <= 0)
            throw new ArgumentOutOfRangeException(nameof(performance), performance.DisplacementMeters, "Pluck displacement must be positive and finite.");
        if (!double.IsFinite(performance.FundamentalDecaySeconds) || performance.FundamentalDecaySeconds <= 0)
            throw new ArgumentOutOfRangeException(nameof(performance), performance.FundamentalDecaySeconds, "Decay time must be positive and finite.");
        if (!double.IsFinite(performance.Amplitude) || performance.Amplitude < 0 || performance.Amplitude > 1)
            throw new ArgumentOutOfRangeException(nameof(performance), performance.Amplitude, "Amplitude must be within [0, 1].");

        var fundamentalHz = (1.0 / (2.0 * performance.SpeakingLengthMeters)) *
            Math.Sqrt(performance.TensionNewtons / performance.LinearDensityKilogramsPerMeter);
        if (!double.IsFinite(fundamentalHz) || fundamentalHz <= 0 || fundamentalHz >= performance.SampleRateHz / 2.0)
            throw new ArgumentOutOfRangeException(nameof(performance), fundamentalHz, "The string fundamental must be below Nyquist.");

        var frameCount = checked((int)Math.Round(performance.DurationSeconds * performance.SampleRateHz, MidpointRounding.AwayFromZero));
        if (frameCount < 1)
            throw new ArgumentOutOfRangeException(nameof(performance), performance.DurationSeconds, "Duration must produce at least one frame.");

        var modes = new List<(int Number, double Weight)>();
        double weightSum = 0;
        for (var mode = 1; mode <= MaximumModes; mode++)
        {
            var frequency = fundamentalHz * mode;
            if (frequency >= performance.SampleRateHz / 2.0)
                break;
            var weight = Math.Sin(Math.PI * mode * performance.PluckPositionFraction) / (mode * (double)mode);
            if (Math.Abs(weight) < 1e-14)
                continue;
            modes.Add((mode, weight));
            weightSum += Math.Abs(weight);
        }

        if (modes.Count == 0 || weightSum == 0)
            throw new ArgumentOutOfRangeException(nameof(performance), "The selected pluck position excites no resolvable modes.");

        var samples = new float[frameCount];
        var scale = performance.Amplitude * Math.Min(1.0, performance.DisplacementMeters / 0.01);
        foreach (var mode in modes)
        {
            var modeAmplitude = scale * mode.Weight / weightSum;
            var angularStep = 2.0 * Math.PI * fundamentalHz * mode.Number / performance.SampleRateHz;
            var decayRate = mode.Number / performance.FundamentalDecaySeconds;
            for (var frame = 0; frame < frameCount; frame++)
            {
                var time = frame / (double)performance.SampleRateHz;
                samples[frame] += (float)(modeAmplitude * Math.Exp(-decayRate * time) *
                    Math.Sin(angularStep * frame));
            }
        }

        return new RenderedSignal(performance.SampleRateHz, samples);
    }
}
