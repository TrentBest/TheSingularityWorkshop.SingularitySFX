namespace SingularitySFX.Core.Synthesis;

/// <summary>
/// Describes a second-order band-pass biquad. Center frequency is in hertz and Q is dimensionless.
/// </summary>
/// <param name="CenterFrequencyHz">Center frequency, strictly between zero and Nyquist.</param>
/// <param name="Q">Dimensionless quality factor in (0, 20]. Higher values narrow the pass band.</param>
public sealed record BandPassFilterRequest(double CenterFrequencyHz, double Q = 0.7071067811865476);

/// <summary>
/// Applies a deterministic, offline, second-order band-pass biquad using the
/// Audio EQ Cookbook constant-0-dB-peak-gain form. This processor is mono,
/// preserves sample rate and frame count, does not mutate input, and does not clamp float output.
/// </summary>
public sealed class BandPassFilterProcessor
{
    public const double MaximumQ = 20.0;

    public RenderedSignal Apply(RenderedSignal signal, BandPassFilterRequest request)
    {
        ArgumentNullException.ThrowIfNull(signal);
        ArgumentNullException.ThrowIfNull(request);

        var nyquistHz = signal.SampleRateHz / 2.0;
        if (!double.IsFinite(request.CenterFrequencyHz) ||
            request.CenterFrequencyHz <= 0.0 ||
            request.CenterFrequencyHz >= nyquistHz)
        {
            throw new ArgumentOutOfRangeException(
                nameof(request),
                request.CenterFrequencyHz,
                "Center frequency must be finite, positive, and strictly below the Nyquist frequency.");
        }

        if (!double.IsFinite(request.Q) || request.Q <= 0.0 || request.Q > MaximumQ)
        {
            throw new ArgumentOutOfRangeException(
                nameof(request),
                request.Q,
                $"Q must be finite and within (0, {MaximumQ.ToString(System.Globalization.CultureInfo.InvariantCulture)}].");
        }

        var omega = 2.0 * Math.PI * request.CenterFrequencyHz / signal.SampleRateHz;
        var cosine = Math.Cos(omega);
        var alpha = Math.Sin(omega) / (2.0 * request.Q);
        var a0 = 1.0 + alpha;

        // Constant 0 dB peak gain: the response is unity at the center frequency.
        var b0 = alpha / a0;
        var b1 = 0.0;
        var b2 = -alpha / a0;
        var a1 = (-2.0 * cosine) / a0;
        var a2 = (1.0 - alpha) / a0;

        var input = signal.Samples.Span;
        var output = new float[input.Length];
        double x1 = 0.0, x2 = 0.0, y1 = 0.0, y2 = 0.0;

        for (var frame = 0; frame < input.Length; frame++)
        {
            var x0 = (double)input[frame];
            var y0 = (b0 * x0) + (b1 * x1) + (b2 * x2) - (a1 * y1) - (a2 * y2);
            var sample = (float)y0;
            if (!float.IsFinite(sample))
            {
                throw new InvalidOperationException("Band-pass filtering produced a non-finite float32 sample.");
            }

            output[frame] = sample;
            x2 = x1;
            x1 = x0;
            y2 = y1;
            y1 = y0;
        }

        return new RenderedSignal(signal.SampleRateHz, output);
    }
}
