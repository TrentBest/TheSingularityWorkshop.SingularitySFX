namespace SingularitySFX.Core.Acoustics;

/// <summary>
/// Converts sparse, frequency-independent propagation arrivals into bounded sampled
/// FIR kernels. Fractional delays use deterministic two-sample linear interpolation.
/// </summary>
/// <remarks>
/// The supplied source waveform is interpreted at the Physics solver's reference
/// distance; this factory applies only the dimensionless pressure gains and delays.
/// It does not convert dB SPL to waveform amplitude, model frequency response, or
/// synthesize diffuse reverberation.
/// </remarks>
public static class SparsePropagationKernelFactory
{
    /// <summary>
    /// Convert every evidence channel into one SFX receiver response at the requested
    /// sample rate, preserving microphone and channel identity.
    /// </summary>
    public static IReadOnlyList<AcousticReceiverResponse> CreateReceiverResponses(
        AcousticPropagationEvidence evidence,
        int sampleRateHz)
    {
        ArgumentNullException.ThrowIfNull(evidence);
        if (sampleRateHz is < 8_000 or > 192_000)
            throw new ArgumentOutOfRangeException(nameof(sampleRateHz));

        var responses = evidence.Channels
            .OrderBy(channel => channel.ChannelIndex)
            .Select(channel => new AcousticReceiverResponse(
                channel.MicrophoneId,
                channel.ChannelIndex,
                CreateKernel(channel, sampleRateHz)))
            .ToArray();
        return Array.AsReadOnly(responses);
    }

    private static AcousticImpulseResponse CreateKernel(
        AcousticPropagationChannelEvidence channel,
        int sampleRateHz)
    {
        var maximumFramesAtRate = Math.Min(
            AcousticImpulseResponse.MaximumFrameCount,
            checked(sampleRateHz * 10));
        var arrivals = channel.Taps
            .Select(tap =>
            {
                var samplePosition = tap.DelaySeconds * sampleRateHz;
                if (!double.IsFinite(samplePosition) || samplePosition < 0d ||
                    samplePosition > maximumFramesAtRate - 1)
                    throw new ArgumentOutOfRangeException(nameof(channel),
                        "Propagation delay exceeds the configured ten-second response-kernel limit.");

                var firstFrame = checked((int)Math.Floor(samplePosition));
                var fraction = samplePosition - firstFrame;
                return (Tap: tap, FirstFrame: firstFrame, Fraction: fraction);
            })
            .ToArray();

        var frameCount = arrivals.Max(arrival =>
            arrival.FirstFrame + (arrival.Fraction > 0d ? 2 : 1));
        if (frameCount > maximumFramesAtRate)
            throw new ArgumentOutOfRangeException(nameof(channel),
                "Fractional-delay interpolation exceeds the configured response-kernel limit.");

        var samples = new float[frameCount];
        foreach (var arrival in arrivals)
        {
            var first = arrival.Tap.PressureGain * (1d - arrival.Fraction);
            var second = arrival.Tap.PressureGain * arrival.Fraction;
            var accumulatedFirst = samples[arrival.FirstFrame] + first;
            if (!double.IsFinite(accumulatedFirst) || !float.IsFinite((float)accumulatedFirst))
                throw new InvalidOperationException("Propagation taps exceed the representable FIR sample range.");
            samples[arrival.FirstFrame] = (float)accumulatedFirst;

            if (arrival.Fraction > 0d)
            {
                var accumulatedSecond = samples[arrival.FirstFrame + 1] + second;
                if (!double.IsFinite(accumulatedSecond) || !float.IsFinite((float)accumulatedSecond))
                    throw new InvalidOperationException("Propagation taps exceed the representable FIR sample range.");
                samples[arrival.FirstFrame + 1] = (float)accumulatedSecond;
            }
        }

        var id = $"propagation.{channel.MicrophoneId}.ch{channel.ChannelIndex}";
        return new AcousticImpulseResponse(id, sampleRateHz, samples);
    }
}
