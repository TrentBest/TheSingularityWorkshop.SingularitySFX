namespace SingularitySFX.Core.Acoustics;

/// <summary>
/// A bounded, mono, discrete-time acoustic impulse response. This is a response
/// kernel, not a room geometry or propagation solver.
/// </summary>
public sealed class AcousticImpulseResponse
{
    public const int MaximumFrameCount = 1_920_000;

    private readonly float[] _samples;

    public AcousticImpulseResponse(string id, int sampleRateHz, ReadOnlyMemory<float> samples)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        if (sampleRateHz is < 8_000 or > 192_000)
            throw new ArgumentOutOfRangeException(nameof(sampleRateHz));

        var snapshot = samples.ToArray();
        if (snapshot.Length is < 1 or > MaximumFrameCount)
            throw new ArgumentOutOfRangeException(nameof(samples), "Response must contain between 1 frame and 10 seconds of samples.");
        if (snapshot.Any(sample => !float.IsFinite(sample)))
            throw new ArgumentException("Impulse-response samples must all be finite.", nameof(samples));

        Id = id;
        SampleRateHz = sampleRateHz;
        _samples = snapshot;
    }

    public string Id { get; }
    public int SampleRateHz { get; }
    public int ChannelCount => 1;
    public int FrameCount => _samples.Length;
    public ReadOnlyMemory<float> Samples => _samples;
}

/// <summary>
/// Deterministic offline mono FIR convolution. The response is applied as supplied:
/// no normalization, resampling, channel routing, or physical propagation is inferred.
/// </summary>
public sealed class OfflineConvolutionRenderer
{
    public const int MaximumOutputFrameCount = 10_000_000;

    public SingularitySFX.Core.Synthesis.RenderedSignal Render(
        SingularitySFX.Core.Synthesis.RenderedSignal source,
        AcousticImpulseResponse response)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(response);

        if (source.ChannelCount != 1 || response.ChannelCount != 1)
            throw new ArgumentException("This renderer supports mono source and response signals only.");
        if (source.SampleRateHz != response.SampleRateHz)
            throw new ArgumentException("Source and impulse response sample rates must match.", nameof(response));

        var outputFrameCount = checked(source.FrameCount + response.FrameCount - 1);
        if (outputFrameCount > MaximumOutputFrameCount)
            throw new ArgumentOutOfRangeException(nameof(source), "Convolution output exceeds the configured frame limit.");

        var input = source.Samples.Span;
        var kernel = response.Samples.Span;
        var output = new float[outputFrameCount];

        for (var outputFrame = 0; outputFrame < output.Length; outputFrame++)
        {
            double sum = 0;
            var firstInputFrame = Math.Max(0, outputFrame - (kernel.Length - 1));
            var lastInputFrame = Math.Min(outputFrame, input.Length - 1);

            for (var inputFrame = firstInputFrame; inputFrame <= lastInputFrame; inputFrame++)
            {
                var responseFrame = outputFrame - inputFrame;
                var inputSample = input[inputFrame];
                var responseSample = kernel[responseFrame];
                if (!float.IsFinite(inputSample))
                    throw new ArgumentException("Source samples must all be finite.", nameof(source));
                sum += (double)inputSample * responseSample;
            }

            var rendered = (float)sum;
            if (!float.IsFinite(rendered))
                throw new InvalidOperationException($"Convolution produced a non-finite sample at frame {outputFrame}.");
            output[outputFrame] = rendered;
        }

        return new SingularitySFX.Core.Synthesis.RenderedSignal(source.SampleRateHz, output);
    }
}
