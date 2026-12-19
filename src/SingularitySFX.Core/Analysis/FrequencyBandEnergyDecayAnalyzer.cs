namespace SingularitySFX.Core.Analysis;

using SingularitySFX.Core.Acoustics;

/// <summary>One frequency band and its decimated backward-integrated energy curve.</summary>
public sealed class FrequencyBandEnergyDecay
{
    internal FrequencyBandEnergyDecay(
        double centerFrequencyHz,
        double lowerCutoffHz,
        double upperCutoffHz,
        double totalEnergy,
        int frameCount,
        int frameStride,
        IReadOnlyList<ImpulseResponseEnergyDecayPoint> points)
    {
        CenterFrequencyHz = centerFrequencyHz;
        LowerCutoffHz = lowerCutoffHz;
        UpperCutoffHz = upperCutoffHz;
        TotalEnergy = totalEnergy;
        FrameCount = frameCount;
        FrameStride = frameStride;
        Points = points;
    }

    public double CenterFrequencyHz { get; }
    public double LowerCutoffHz { get; }
    public double UpperCutoffHz { get; }
    public double TotalEnergy { get; }
    public int FrameCount { get; }
    public int FrameStride { get; }
    public IReadOnlyList<ImpulseResponseEnergyDecayPoint> Points { get; }
}

/// <summary>Immutable frequency-dependent decay analysis for one mono response.</summary>
public sealed class FrequencyBandEnergyDecayResult
{
    internal FrequencyBandEnergyDecayResult(
        string responseId,
        int sampleRateHz,
        double bandwidthOctaves,
        IReadOnlyList<FrequencyBandEnergyDecay> bands)
    {
        ResponseId = responseId;
        SampleRateHz = sampleRateHz;
        BandwidthOctaves = bandwidthOctaves;
        Bands = bands;
    }

    public string ResponseId { get; }
    public int SampleRateHz { get; }
    public double BandwidthOctaves { get; }
    public IReadOnlyList<FrequencyBandEnergyDecay> Bands { get; }
}

/// <summary>
/// Computes descriptive, offline frequency-band energy-decay curves by filtering a
/// mono impulse response with cascaded second-order Butterworth high/low-pass sections,
/// then backward-integrating each band's squared output. This is not an RT60 estimator,
/// a standards-certified filter bank, or a calibrated room-acoustics measurement.
/// </summary>
public static class FrequencyBandEnergyDecayAnalyzer
{
    public const int MaximumBandCount = 12;
    public const int MaximumAnalysisFrameCount = 1_048_576;
    public const int MaximumPointsPerBand = 8_192;
    private const double ButterworthQ = 0.7071067811865476;

    public static FrequencyBandEnergyDecayResult Analyze(
        AcousticImpulseResponse response,
        IEnumerable<double> centerFrequenciesHz,
        double bandwidthOctaves = 1.0)
    {
        ArgumentNullException.ThrowIfNull(response);
        ArgumentNullException.ThrowIfNull(centerFrequenciesHz);

        if (!double.IsFinite(bandwidthOctaves) || bandwidthOctaves <= 0.0 || bandwidthOctaves > 2.0)
            throw new ArgumentOutOfRangeException(nameof(bandwidthOctaves));

        var centers = centerFrequenciesHz.ToArray();
        if (centers.Length is < 1 or > MaximumBandCount)
            throw new ArgumentOutOfRangeException(nameof(centerFrequenciesHz),
                $"Provide between 1 and {MaximumBandCount} band center frequencies.");
        if (centers.Any(center => !double.IsFinite(center) || center <= 0.0) ||
            centers.Distinct().Count() != centers.Length)
            throw new ArgumentException("Band center frequencies must be finite, positive, and unique.", nameof(centerFrequenciesHz));

        if (response.FrameCount > MaximumAnalysisFrameCount)
            throw new ArgumentOutOfRangeException(nameof(response),
                $"Frequency-band analysis is limited to {MaximumAnalysisFrameCount} response frames.");

        var nyquist = response.SampleRateHz / 2.0;
        var halfBandFactor = Math.Pow(2.0, bandwidthOctaves / 2.0);
        var samples = response.Samples.Span;
        var bands = new List<FrequencyBandEnergyDecay>(centers.Length);

        foreach (var center in centers)
        {
            var lower = center / halfBandFactor;
            var upper = center * halfBandFactor;
            if (lower <= 0.0 || upper >= nyquist)
                throw new ArgumentOutOfRangeException(nameof(centerFrequenciesHz), center,
                    "Every band's lower and upper cutoff must lie strictly between zero and Nyquist.");

            var highPass = CreateHighPass(lower, response.SampleRateHz);
            var lowPass = CreateLowPass(upper, response.SampleRateHz);
            var energies = new double[samples.Length];
            var highPassState = new FilterState();
            var lowPassState = new FilterState();
            var totalEnergy = 0.0;

            for (var frame = 0; frame < samples.Length; frame++)
            {
                var filtered = highPass.Process(samples[frame], ref highPassState);
                filtered = lowPass.Process(filtered, ref lowPassState);
                var energy = filtered * filtered;
                energies[frame] = energy;
                totalEnergy += energy;
            }

            if (!(totalEnergy > 0.0) || !double.IsFinite(totalEnergy))
                throw new ArgumentException($"The {center:R} Hz band contains no finite measurable energy.", nameof(response));

            var stride = samples.Length <= MaximumPointsPerBand
                ? 1
                : Math.Max(1, (int)Math.Ceiling((double)(samples.Length - 1) / (MaximumPointsPerBand - 1)));
            var points = new List<ImpulseResponseEnergyDecayPoint>(
                Math.Min(MaximumPointsPerBand, samples.Length));
            var remainingEnergy = 0.0;

            for (var frame = samples.Length - 1; frame >= 0; frame--)
            {
                remainingEnergy += energies[frame];
                if (frame % stride != 0 && frame != samples.Length - 1)
                    continue;

                var relativeEnergy = remainingEnergy / totalEnergy;
                var decibels = Math.Max(
                    ImpulseResponseEnergyDecayAnalyzer.MinimumReportedDecibels,
                    10.0 * Math.Log10(relativeEnergy));

                points.Add(new ImpulseResponseEnergyDecayPoint(
                    frame,
                    (double)frame / response.SampleRateHz,
                    decibels));
            }

            points.Reverse();
            bands.Add(new FrequencyBandEnergyDecay(
                center, lower, upper, totalEnergy, samples.Length, stride,
                Array.AsReadOnly(points.ToArray())));
        }

        return new FrequencyBandEnergyDecayResult(
            response.Id,
            response.SampleRateHz,
            bandwidthOctaves,
            Array.AsReadOnly(bands.ToArray()));
    }

    private static Biquad CreateLowPass(double cutoffHz, int sampleRateHz)
    {
        var omega = 2.0 * Math.PI * cutoffHz / sampleRateHz;
        var cosine = Math.Cos(omega);
        var alpha = Math.Sin(omega) / (2.0 * ButterworthQ);
        var a0 = 1.0 + alpha;
        return new Biquad(
            (1.0 - cosine) / (2.0 * a0),
            (1.0 - cosine) / a0,
            (1.0 - cosine) / (2.0 * a0),
            -2.0 * cosine / a0,
            (1.0 - alpha) / a0);
    }

    private static Biquad CreateHighPass(double cutoffHz, int sampleRateHz)
    {
        var omega = 2.0 * Math.PI * cutoffHz / sampleRateHz;
        var cosine = Math.Cos(omega);
        var alpha = Math.Sin(omega) / (2.0 * ButterworthQ);
        var a0 = 1.0 + alpha;
        return new Biquad(
            (1.0 + cosine) / (2.0 * a0),
            -(1.0 + cosine) / a0,
            (1.0 + cosine) / (2.0 * a0),
            -2.0 * cosine / a0,
            (1.0 - alpha) / a0);
    }

    private struct FilterState
    {
        public double Input1;
        public double Input2;
        public double Output1;
        public double Output2;
    }

    private readonly record struct Biquad(
        double B0, double B1, double B2, double A1, double A2)
    {
        public double Process(double input, ref FilterState state)
        {
            var output = (B0 * input) +
                (B1 * state.Input1) +
                (B2 * state.Input2) -
                (A1 * state.Output1) -
                (A2 * state.Output2);

            state.Input2 = state.Input1;
            state.Input1 = input;
            state.Output2 = state.Output1;
            state.Output1 = output;
            return output;
        }
    }
}
