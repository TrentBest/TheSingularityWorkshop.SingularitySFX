namespace SingularitySFX.Core.Analysis;

using SingularitySFX.Core.Acoustics;

/// <summary>
/// One sample of a Schroeder-style backward-integrated impulse-response energy
/// decay curve, expressed relative to the total response energy.
/// </summary>
public sealed record ImpulseResponseEnergyDecayPoint(
    int FrameIndex,
    double TimeSeconds,
    double RelativeEnergyDecibels);

/// <summary>Immutable metadata and samples from an impulse-response energy decay analysis.</summary>
public sealed class ImpulseResponseEnergyDecayResult
{
    internal ImpulseResponseEnergyDecayResult(
        string responseId,
        int sampleRateHz,
        double totalEnergy,
        IReadOnlyList<ImpulseResponseEnergyDecayPoint> points)
    {
        ResponseId = responseId;
        SampleRateHz = sampleRateHz;
        TotalEnergy = totalEnergy;
        Points = points;
    }

    public string ResponseId { get; }
    public int SampleRateHz { get; }
    public int FrameCount => Points.Count;
    public double TotalEnergy { get; }
    public IReadOnlyList<ImpulseResponseEnergyDecayPoint> Points { get; }
}

/// <summary>
/// Computes a Schroeder-style backward-integrated energy decay curve for one
/// bounded mono impulse response. This is a descriptive signal analysis primitive;
/// it does not estimate RT60/EDT, perform octave-band analysis, or validate a venue.
/// </summary>
public static class ImpulseResponseEnergyDecayAnalyzer
{
    /// <summary>Finite floor used when the remaining integrated energy reaches zero.</summary>
    public const double MinimumReportedDecibels = -120.0;

    public static ImpulseResponseEnergyDecayResult Analyze(AcousticImpulseResponse response)
    {
        ArgumentNullException.ThrowIfNull(response);

        var samples = response.Samples.Span;
        var totalEnergy = 0.0;
        for (var frame = 0; frame < samples.Length; frame++)
        {
            var sample = samples[frame];
            if (!float.IsFinite(sample))
                throw new ArgumentException("Impulse-response samples must be finite.", nameof(response));

            totalEnergy += (double)sample * sample;
        }

        if (!(totalEnergy > 0.0) || !double.IsFinite(totalEnergy))
            throw new ArgumentException("Impulse response must contain finite, non-zero energy.", nameof(response));

        var points = new ImpulseResponseEnergyDecayPoint[samples.Length];
        var remainingEnergy = 0.0;
        for (var frame = samples.Length - 1; frame >= 0; frame--)
        {
            var sample = samples[frame];
            remainingEnergy += (double)sample * sample;
            var relativeEnergy = remainingEnergy / totalEnergy;
            var decibels = relativeEnergy > 0.0
                ? Math.Max(MinimumReportedDecibels, 10.0 * Math.Log10(relativeEnergy))
                : MinimumReportedDecibels;

            points[frame] = new ImpulseResponseEnergyDecayPoint(
                frame,
                (double)frame / response.SampleRateHz,
                decibels);
        }

        return new ImpulseResponseEnergyDecayResult(
            response.Id,
            response.SampleRateHz,
            totalEnergy,
            Array.AsReadOnly(points));
    }
}
