using SingularitySFX.Core.Synthesis;

namespace SingularitySFX.Core.Analysis;

/// <summary>One positive-frequency bin from a one-sided, window-corrected magnitude spectrum.</summary>
/// <param name="BinIndex">Zero-based FFT bin index.</param>
/// <param name="FrequencyHz">Bin-center frequency in hertz.</param>
/// <param name="PeakAmplitude">Estimated sinusoidal peak amplitude in the input sample units.</param>
public sealed record SpectrumBin(int BinIndex, double FrequencyHz, double PeakAmplitude);

/// <summary>Immutable metadata and bins from a one-sided magnitude spectrum.</summary>
public sealed class SpectrumAnalysisResult
{
    internal SpectrumAnalysisResult(
        int sampleRateHz,
        int frameCount,
        int transformSize,
        double windowSum,
        IReadOnlyList<SpectrumBin> bins)
    {
        SampleRateHz = sampleRateHz;
        FrameCount = frameCount;
        TransformSize = transformSize;
        FrequencyResolutionHz = (double)sampleRateHz / transformSize;
        WindowSum = windowSum;
        Bins = bins;
    }

    /// <summary>Gets the source sample rate.</summary>
    public int SampleRateHz { get; }

    /// <summary>Gets the number of source frames analyzed before zero padding.</summary>
    public int FrameCount { get; }

    /// <summary>Gets the radix-2 FFT size, which may exceed the source frame count.</summary>
    public int TransformSize { get; }

    /// <summary>Gets the spacing between adjacent FFT bin centers in hertz.</summary>
    public double FrequencyResolutionHz { get; }

    /// <summary>Gets the sum of Hann window coefficients used for amplitude correction.</summary>
    public double WindowSum { get; }

    /// <summary>Gets bins from DC through Nyquist, inclusive.</summary>
    public IReadOnlyList<SpectrumBin> Bins { get; }
}

/// <summary>
/// Computes a deterministic one-sided magnitude spectrum using a Hann window and a
/// radix-2 Cooley-Tukey FFT. This is offline signal analysis, not a calibrated
/// measurement instrument or a time-varying spectrogram.
/// </summary>
public static class SpectrumAnalyzer
{
    /// <summary>Maximum supported FFT size, bounding memory and execution cost.</summary>
    public const int MaximumTransformSize = 1_048_576;

    /// <summary>
    /// Analyzes a mono signal. A zero transform size selects the smallest supported
    /// power of two that contains every source frame; larger transforms zero-pad.
    /// </summary>
    public static SpectrumAnalysisResult Analyze(RenderedSignal signal, int transformSize = 0)
    {
        ArgumentNullException.ThrowIfNull(signal);
        if (signal.FrameCount < 3)
            throw new ArgumentException("At least three frames are required for Hann-windowed analysis.", nameof(signal));

        if (transformSize == 0)
            transformSize = GetDefaultTransformSize(signal.FrameCount);

        if (transformSize < signal.FrameCount ||
            transformSize > MaximumTransformSize ||
            (transformSize & (transformSize - 1)) != 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(transformSize),
                transformSize,
                $"Transform size must be a power of two, at least the frame count, and no greater than {MaximumTransformSize}.");
        }

        var real = new double[transformSize];
        var imaginary = new double[transformSize];
        var samples = signal.Samples.Span;
        var windowSum = 0.0;

        for (var frame = 0; frame < signal.FrameCount; frame++)
        {
            var sample = samples[frame];
            if (!float.IsFinite(sample))
                throw new ArgumentException("Signal samples must be finite.", nameof(signal));

            var window = 0.5 - 0.5 * Math.Cos(2.0 * Math.PI * frame / (signal.FrameCount - 1));
            windowSum += window;
            real[frame] = sample * window;
        }

        Transform(real, imaginary);

        var bins = new SpectrumBin[(transformSize / 2) + 1];
        for (var index = 0; index < bins.Length; index++)
        {
            var magnitude = Math.Sqrt(
                (real[index] * real[index]) +
                (imaginary[index] * imaginary[index]));

            var isDcOrNyquist = index == 0 || index == transformSize / 2;
            var peakAmplitude = magnitude * (isDcOrNyquist ? 1.0 : 2.0) / windowSum;
            bins[index] = new SpectrumBin(
                index,
                (double)index * signal.SampleRateHz / transformSize,
                peakAmplitude);
        }

        return new SpectrumAnalysisResult(
            signal.SampleRateHz,
            signal.FrameCount,
            transformSize,
            windowSum,
            Array.AsReadOnly(bins));
    }

    private static int GetDefaultTransformSize(int frameCount)
    {
        var size = 1;
        while (size < frameCount && size < MaximumTransformSize)
            size <<= 1;

        if (size < frameCount)
            throw new ArgumentOutOfRangeException(
                nameof(frameCount),
                frameCount,
                $"Signals requiring more than {MaximumTransformSize} FFT samples are not supported.");

        return size;
    }

    private static void Transform(double[] real, double[] imaginary)
    {
        var size = real.Length;

        for (var index = 1, reversed = 0; index < size; index++)
        {
            var bit = size >> 1;
            for (; (reversed & bit) != 0; bit >>= 1)
                reversed ^= bit;
            reversed ^= bit;

            if (index < reversed)
            {
                (real[index], real[reversed]) = (real[reversed], real[index]);
                (imaginary[index], imaginary[reversed]) = (imaginary[reversed], imaginary[index]);
            }
        }

        for (var length = 2; length <= size; length <<= 1)
        {
            var angle = -2.0 * Math.PI / length;
            var stepReal = Math.Cos(angle);
            var stepImaginary = Math.Sin(angle);
            var halfLength = length >> 1;

            for (var start = 0; start < size; start += length)
            {
                var twiddleReal = 1.0;
                var twiddleImaginary = 0.0;

                for (var offset = 0; offset < halfLength; offset++)
                {
                    var even = start + offset;
                    var odd = even + halfLength;
                    var oddReal = (real[odd] * twiddleReal) - (imaginary[odd] * twiddleImaginary);
                    var oddImaginary = (real[odd] * twiddleImaginary) + (imaginary[odd] * twiddleReal);

                    real[odd] = real[even] - oddReal;
                    imaginary[odd] = imaginary[even] - oddImaginary;
                    real[even] += oddReal;
                    imaginary[even] += oddImaginary;

                    var nextTwiddleReal = (twiddleReal * stepReal) - (twiddleImaginary * stepImaginary);
                    twiddleImaginary = (twiddleReal * stepImaginary) + (twiddleImaginary * stepReal);
                    twiddleReal = nextTwiddleReal;
                }
            }

            if (length == size)
                break;
        }
    }
}
