namespace SingularitySFX.Core.Synthesis;

/// <summary>A single sample-frame-timed strike on a circular membrane.</summary>
public sealed class StruckMembraneHit
{
    public StruckMembraneHit(long frameOffset, double radialPositionFraction, double angleRadians, double amplitude)
    {
        if (frameOffset < 0) throw new ArgumentOutOfRangeException(nameof(frameOffset));
        if (!double.IsFinite(radialPositionFraction) || radialPositionFraction < 0 || radialPositionFraction > 1)
            throw new ArgumentOutOfRangeException(nameof(radialPositionFraction));
        if (!double.IsFinite(angleRadians)) throw new ArgumentOutOfRangeException(nameof(angleRadians));
        if (!double.IsFinite(amplitude) || amplitude < 0 || amplitude > 1)
            throw new ArgumentOutOfRangeException(nameof(amplitude));
        FrameOffset = frameOffset;
        RadialPositionFraction = radialPositionFraction;
        AngleRadians = angleRadians;
        Amplitude = amplitude;
    }

    public long FrameOffset { get; }
    public double RadialPositionFraction { get; }
    public double AngleRadians { get; }
    public double Amplitude { get; }
}

/// <summary>
/// Offline performance of a circular membrane with a fixed boundary. Tension is
/// force per unit length (N/m), areal density is kg/m², and strike positions are
/// normalized radius/angle coordinates.
/// </summary>
public sealed class StruckMembranePerformance
{
    private readonly IReadOnlyList<StruckMembraneHit> _hits;

    public StruckMembranePerformance(int sampleRateHz, double durationSeconds, double radiusMeters,
        double tensionNewtonsPerMeter, double arealDensityKilogramsPerSquareMeter,
        double fundamentalDecaySeconds, IEnumerable<StruckMembraneHit> hits)
    {
        if (sampleRateHz is < SineToneRenderer.MinimumSampleRateHz or > SineToneRenderer.MaximumSampleRateHz)
            throw new ArgumentOutOfRangeException(nameof(sampleRateHz));
        if (!double.IsFinite(durationSeconds) || durationSeconds <= 0 || durationSeconds > SineToneRenderer.MaximumDurationSeconds)
            throw new ArgumentOutOfRangeException(nameof(durationSeconds));
        if (!double.IsFinite(radiusMeters) || radiusMeters <= 0) throw new ArgumentOutOfRangeException(nameof(radiusMeters));
        if (!double.IsFinite(tensionNewtonsPerMeter) || tensionNewtonsPerMeter <= 0)
            throw new ArgumentOutOfRangeException(nameof(tensionNewtonsPerMeter));
        if (!double.IsFinite(arealDensityKilogramsPerSquareMeter) || arealDensityKilogramsPerSquareMeter <= 0)
            throw new ArgumentOutOfRangeException(nameof(arealDensityKilogramsPerSquareMeter));
        if (!double.IsFinite(fundamentalDecaySeconds) || fundamentalDecaySeconds <= 0)
            throw new ArgumentOutOfRangeException(nameof(fundamentalDecaySeconds));
        ArgumentNullException.ThrowIfNull(hits);
        var snapshot = hits.ToArray();
        if (snapshot.Length == 0) throw new ArgumentException("At least one membrane strike is required.", nameof(hits));
        long previousFrame = -1;
        foreach (var hit in snapshot)
        {
            ArgumentNullException.ThrowIfNull(hit);
            if (hit.FrameOffset < previousFrame) throw new ArgumentException("Strikes must be ordered by nondecreasing frame offset.", nameof(hits));
            previousFrame = hit.FrameOffset;
        }
        var frameCount = checked((long)Math.Round(durationSeconds * sampleRateHz, MidpointRounding.AwayFromZero));
        if (snapshot.Any(hit => hit.FrameOffset >= frameCount))
            throw new ArgumentOutOfRangeException(nameof(hits), "Every strike must fall inside the performance frame range.");
        SampleRateHz = sampleRateHz;
        DurationSeconds = durationSeconds;
        RadiusMeters = radiusMeters;
        TensionNewtonsPerMeter = tensionNewtonsPerMeter;
        ArealDensityKilogramsPerSquareMeter = arealDensityKilogramsPerSquareMeter;
        FundamentalDecaySeconds = fundamentalDecaySeconds;
        _hits = Array.AsReadOnly(snapshot);
    }

    public int SampleRateHz { get; }
    public double DurationSeconds { get; }
    public double RadiusMeters { get; }
    public double TensionNewtonsPerMeter { get; }
    public double ArealDensityKilogramsPerSquareMeter { get; }
    public double FundamentalDecaySeconds { get; }
    public IReadOnlyList<StruckMembraneHit> Hits => _hits;
}

/// <summary>
/// Deterministic first-order modal response for a circular membrane with a fixed rim.
/// Frequencies use tabulated zeros of Bessel functions; excitation uses the corresponding
/// Bessel mode shape at each strike. Output is dimensionless relative displacement, not
/// calibrated sound pressure. This is a membrane source model, not a complete drum kit.
/// </summary>
public sealed class StruckMembraneRenderer
{
    private const int MaximumModes = 10;
    private static readonly (int AngularOrder, double Root)[] ModeRoots =
    [
        (0, 2.4048255577), (1, 3.8317059702), (2, 5.1356223018),
        (0, 5.5200781103), (1, 7.0155866698), (2, 8.4172441404),
        (0, 8.6537279129), (1, 10.1734681351), (2, 11.6198411721),
        (0, 11.7915344391)
    ];

    public RenderedSignal Render(StruckMembranePerformance performance)
    {
        ArgumentNullException.ThrowIfNull(performance);
        var frameCount = checked((int)Math.Round(performance.DurationSeconds * performance.SampleRateHz, MidpointRounding.AwayFromZero));
        var wave = new double[frameCount];
        var waveSpeed = Math.Sqrt(performance.TensionNewtonsPerMeter / performance.ArealDensityKilogramsPerSquareMeter);
        var modes = new List<(double FrequencyHz, double DecaySeconds, double[] Weights)>();
        foreach (var mode in ModeRoots.Take(MaximumModes))
        {
            var frequency = mode.Root * waveSpeed / (2 * Math.PI * performance.RadiusMeters);
            if (frequency >= performance.SampleRateHz / 2.0) continue;
            var weights = new double[performance.Hits.Count];
            for (var i = 0; i < performance.Hits.Count; i++)
            {
                var hit = performance.Hits[i];
                var radial = BesselJ(mode.AngularOrder, mode.Root * hit.RadialPositionFraction);
                var angular = mode.AngularOrder == 0 ? 1.0 : Math.Cos(mode.AngularOrder * hit.AngleRadians);
                weights[i] = hit.Amplitude * radial * angular / (mode.Root * mode.Root);
            }
            var decay = performance.FundamentalDecaySeconds * Math.Sqrt(ModeRoots[0].Root / mode.Root);
            modes.Add((frequency, decay, weights));
        }
        if (modes.Count == 0) throw new ArgumentOutOfRangeException(nameof(performance), "No membrane modes fall below Nyquist.");

        for (var modeIndex = 0; modeIndex < modes.Count; modeIndex++)
        {
            var mode = modes[modeIndex];
            var angularStep = 2 * Math.PI * mode.FrequencyHz / performance.SampleRateHz;
            for (var hitIndex = 0; hitIndex < performance.Hits.Count; hitIndex++)
            {
                var hit = performance.Hits[hitIndex];
                var weight = mode.Weights[hitIndex];
                if (Math.Abs(weight) < 1e-15) continue;
                var start = checked((int)hit.FrameOffset);
                for (var frame = start; frame < frameCount; frame++)
                {
                    var elapsed = (frame - start) / (double)performance.SampleRateHz;
                    var envelope = Math.Exp(-elapsed / mode.DecaySeconds);
                    wave[frame] += weight * envelope * Math.Sin(angularStep * (frame - start));
                }
            }
        }

        var samples = new float[frameCount];
        for (var i = 0; i < frameCount; i++)
        {
            samples[i] = (float)wave[i];
            if (!float.IsFinite(samples[i])) throw new InvalidOperationException($"Membrane rendering produced a non-finite sample at frame {i}.");
        }
        return new RenderedSignal(performance.SampleRateHz, samples);
    }

    private static double BesselJ(int order, double x)
    {
        double term = Math.Pow(x / 2.0, order) / Factorial(order);
        double sum = term;
        for (var k = 1; k <= 24; k++)
        {
            term *= -(x * x / 4.0) / (k * (k + order));
            sum += term;
            if (Math.Abs(term) < 1e-16) break;
        }
        return sum;
    }

    private static double Factorial(int value) => value switch { 0 => 1, 1 => 1, 2 => 2, _ => throw new ArgumentOutOfRangeException(nameof(value)) };
}