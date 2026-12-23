namespace SingularitySFX.Core.Acoustics;

/// <summary>
/// Associates one receiver identity/channel with the response measured or modeled
/// at that receiver. The response remains position-specific; this is not interpolation.
/// </summary>
public sealed record AcousticReceiverResponse
{
    public AcousticReceiverResponse(string microphoneId, int channelIndex, AcousticImpulseResponse response)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(microphoneId);
        if (channelIndex < 0)
            throw new ArgumentOutOfRangeException(nameof(channelIndex));
        ArgumentNullException.ThrowIfNull(response);
        MicrophoneId = microphoneId;
        ChannelIndex = channelIndex;
        Response = response;
    }

    public string MicrophoneId { get; }
    public int ChannelIndex { get; }
    public AcousticImpulseResponse Response { get; }
}

/// <summary>An immutable, channel-indexed offline render from one source signal.</summary>
public sealed class MultiChannelRenderedSignal
{
    private readonly IReadOnlyList<RenderedChannel> _channels;

    /// <summary>Imports already-rendered channels without modifying their samples.</summary>
    public static MultiChannelRenderedSignal FromChannels(
        int sampleRateHz,
        IEnumerable<RenderedChannel> channels)
    {
        ArgumentNullException.ThrowIfNull(channels);
        if (sampleRateHz is < 8_000 or > 192_000)
            throw new ArgumentOutOfRangeException(nameof(sampleRateHz));

        var snapshot = channels.ToArray();
        if (snapshot.Length == 0 || snapshot.Any(channel => channel is null))
            throw new ArgumentException("At least one non-null rendered channel is required.", nameof(channels));
        if (snapshot.Any(channel =>
                string.IsNullOrWhiteSpace(channel.MicrophoneId) ||
                channel.ChannelIndex < 0 ||
                channel.Signal is null))
            throw new ArgumentException(
                "Rendered channels require a microphone ID, non-negative channel index, and signal.",
                nameof(channels));
        if (snapshot.Any(channel => channel.Signal.SampleRateHz != sampleRateHz))
            throw new ArgumentException("All rendered channels must use the declared sample rate.", nameof(channels));
        if (snapshot.Select(channel => channel.ChannelIndex).Distinct().Count() != snapshot.Length ||
            snapshot.Select(channel => channel.MicrophoneId).Distinct(StringComparer.Ordinal).Count() != snapshot.Length)
            throw new ArgumentException("Rendered microphone IDs and channel indices must be unique.", nameof(channels));
        if (snapshot.Any(channel => channel.Signal.FrameCount != snapshot[0].Signal.FrameCount))
            throw new ArgumentException("All rendered channels must have identical frame alignment.", nameof(channels));

        return new MultiChannelRenderedSignal(sampleRateHz, snapshot);
    }

    internal MultiChannelRenderedSignal(int sampleRateHz, IEnumerable<RenderedChannel> channels)
    {
        ArgumentNullException.ThrowIfNull(channels);
        if (sampleRateHz is < 8_000 or > 192_000)
            throw new ArgumentOutOfRangeException(nameof(sampleRateHz));
        SampleRateHz = sampleRateHz;
        var snapshot = channels.ToArray();
        if (snapshot.Length == 0 || snapshot.Any(channel => channel is null))
            throw new ArgumentException("At least one non-null rendered channel is required.", nameof(channels));
        if (snapshot.Any(channel =>
                string.IsNullOrWhiteSpace(channel.MicrophoneId) ||
                channel.ChannelIndex < 0 ||
                channel.Signal is null))
            throw new ArgumentException(
                "Rendered channels require a microphone ID, non-negative channel index, and signal.",
                nameof(channels));
        snapshot = snapshot.OrderBy(channel => channel.ChannelIndex).ToArray();
        if (snapshot.Any(channel => channel.Signal.SampleRateHz != sampleRateHz))
            throw new ArgumentException("All rendered channels must use the declared sample rate.", nameof(channels));
        if (snapshot.Select(channel => channel.ChannelIndex).Distinct().Count() != snapshot.Length ||
            snapshot.Select(channel => channel.MicrophoneId).Distinct(StringComparer.Ordinal).Count() != snapshot.Length)
            throw new ArgumentException("Rendered microphone IDs and channel indices must be unique.", nameof(channels));
        if (snapshot.Any(channel => channel.Signal.FrameCount != snapshot[0].Signal.FrameCount))
            throw new ArgumentException("All rendered channels must have identical frame alignment.", nameof(channels));
        _channels = Array.AsReadOnly(snapshot);
    }

    public int SampleRateHz { get; }
    public int ChannelCount => _channels.Count;
    public int FrameCount => _channels[0].Signal.FrameCount;
    public IReadOnlyList<RenderedChannel> Channels => _channels;
}

/// <summary>One receiver's rendered signal and stable microphone/channel identity.</summary>
public sealed record RenderedChannel(string MicrophoneId, int ChannelIndex, SingularitySFX.Core.Synthesis.RenderedSignal Signal);

/// <summary>
/// Applies one independently supplied mono response per receiver to a shared mono
/// source. This performs response application only: no propagation, interpolation,
/// channel mixing, normalization, or sample-rate conversion is inferred.
/// </summary>
public sealed class MultiReceiverConvolutionRenderer
{
    private readonly OfflineConvolutionRenderer _monoRenderer = new();

    /// <summary>
    /// Applies Physics responses only when they form an exact identity/channel match
    /// for the requested receiver layout. The request is a placement contract, not
    /// evidence that the supplied responses were physically computed from it.
    /// </summary>
    /// <summary>
    /// Converts sparse propagation evidence to sampled FIR kernels, then renders every
    /// requested receiver. Evidence must fingerprint this exact placement request.
    /// </summary>
    public MultiChannelRenderedSignal Render(
        AcousticPropagationRequest request,
        SingularitySFX.Core.Synthesis.RenderedSignal source,
        AcousticPropagationEvidence propagationEvidence)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(propagationEvidence);
        if (!string.Equals(
                propagationEvidence.RequestSha256,
                AcousticPropagationEvidence.ComputeRequestDigest(request),
                StringComparison.Ordinal))
            throw new ArgumentException(
                "Propagation evidence was produced for a different source, venue, frame, or receiver placement.",
                nameof(propagationEvidence));

        var responses = SparsePropagationKernelFactory.CreateReceiverResponses(
            propagationEvidence, source.SampleRateHz);
        return Render(request, source, responses);
    }

    public MultiChannelRenderedSignal Render(
        AcousticPropagationRequest request,
        SingularitySFX.Core.Synthesis.RenderedSignal source,
        IEnumerable<AcousticReceiverResponse> receiverResponses)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(receiverResponses);

        var expected = request.Receivers
            .Select(receiver => (receiver.MicrophoneId, receiver.ChannelIndex))
            .ToHashSet();
        var supplied = receiverResponses.ToArray();
        if (supplied.Length != expected.Count ||
            supplied.Any(receiver => receiver is null) ||
            supplied.Select(receiver => (receiver.MicrophoneId, receiver.ChannelIndex)).ToHashSet().SetEquals(expected) is false)
            throw new ArgumentException(
                "Responses must contain exactly one entry for every requested microphone ID and channel index.",
                nameof(receiverResponses));

        return Render(source, supplied);
    }

    public MultiChannelRenderedSignal Render(
        SingularitySFX.Core.Synthesis.RenderedSignal source,
        IEnumerable<AcousticReceiverResponse> receiverResponses)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(receiverResponses);
        var receivers = receiverResponses.ToArray();
        if (receivers.Length == 0 || receivers.Any(receiver => receiver is null))
            throw new ArgumentException("At least one non-null receiver response is required.", nameof(receiverResponses));
        if (receivers.Select(receiver => receiver.MicrophoneId).Distinct(StringComparer.Ordinal).Count() != receivers.Length)
            throw new ArgumentException("Each microphone ID must appear exactly once.", nameof(receiverResponses));
        if (receivers.Select(receiver => receiver.ChannelIndex).Distinct().Count() != receivers.Length)
            throw new ArgumentException("Each output channel index must appear exactly once.", nameof(receiverResponses));
        if (receivers.Any(receiver => receiver.Response.SampleRateHz != source.SampleRateHz))
            throw new ArgumentException("Every receiver response must match the source sample rate.", nameof(receiverResponses));

        var independentlyRendered = receivers
            .OrderBy(receiver => receiver.ChannelIndex)
            .Select(receiver => new RenderedChannel(
                receiver.MicrophoneId,
                receiver.ChannelIndex,
                _monoRenderer.Render(source, receiver.Response)))
            .ToArray();

        // Different receiver responses can have different durations. Preserve every
        // convolution tail, then zero-pad shorter outputs so all channels share one
        // frame-aligned multichannel timeline.
        var alignedFrameCount = independentlyRendered.Max(channel => channel.Signal.FrameCount);
        var rendered = independentlyRendered
            .Select(channel =>
            {
                if (channel.Signal.FrameCount == alignedFrameCount)
                    return channel;

                var alignedSamples = new float[alignedFrameCount];
                channel.Signal.Samples.Span.CopyTo(alignedSamples);
                return channel with
                {
                    Signal = new SingularitySFX.Core.Synthesis.RenderedSignal(
                        source.SampleRateHz,
                        alignedSamples)
                };
            })
            .ToArray();

        return new MultiChannelRenderedSignal(source.SampleRateHz, rendered);
    }
}
