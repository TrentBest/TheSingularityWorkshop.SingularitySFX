using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;
using SingularitySFX.Core.Synthesis;

namespace SingularitySFX.Core.Acoustics;

/// <summary>
/// Reproducibility metadata for a completed offline multichannel render. The digest
/// uses a canonical channel-major, little-endian float32 representation and includes
/// channel identity and signal dimensions. It does not attest to propagation physics.
/// </summary>
public sealed record RenderedTakeManifest
{
    public RenderedTakeManifest(
        RecordingSessionManifest session,
        AcousticPropagationRequest propagationRequest,
        RenderedSignal source,
        MultiChannelRenderedSignal rendered)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(propagationRequest);
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(rendered);

        if (session.SampleRateHz != source.SampleRateHz ||
            session.SampleRateHz != rendered.SampleRateHz)
            throw new ArgumentException("Session, source, and rendered signals must use the same sample rate.");
        if (session.Venue.Id != propagationRequest.VenueId ||
            session.Venue.Version != propagationRequest.VenueVersion ||
            session.MicrophoneRig.Id != propagationRequest.MicrophoneRigId)
            throw new ArgumentException("Propagation request must reference the session venue and microphone rig.");
        if (session.Venue.CoordinateFrame != propagationRequest.CoordinateFrame)
            throw new ArgumentException("Propagation request coordinate frame must match the session venue.");
        if (rendered.ChannelCount != propagationRequest.Receivers.Count ||
            rendered.FrameCount < source.FrameCount)
            throw new ArgumentException("Rendered output must contain every requested receiver and preserve the source timeline.");

        var expected = propagationRequest.Receivers
            .Select(receiver => (receiver.MicrophoneId, receiver.ChannelIndex))
            .ToHashSet();
        var actual = rendered.Channels
            .Select(channel => (channel.MicrophoneId, channel.ChannelIndex))
            .ToHashSet();
        if (!expected.SetEquals(actual))
            throw new ArgumentException("Rendered output receiver identities must exactly match the propagation request.");

        SessionId = session.Id;
        SessionVersion = session.Version;
        ScoreRevision = session.ScoreRevision;
        PerformanceRevision = session.PerformanceRevision;
        VenueId = session.Venue.Id;
        VenueVersion = session.Venue.Version;
        MicrophoneRigId = session.MicrophoneRig.Id;
        SourceId = propagationRequest.SourceId;
        PropagationContractVersion = propagationRequest.ContractVersion;
        SampleRateHz = rendered.SampleRateHz;
        FrameCount = rendered.FrameCount;
        ChannelCount = rendered.ChannelCount;
        SourceSignalSha256 = ComputeSignalDigest(source);
        RenderedAudioSha256 = ComputeMultichannelDigest(rendered);
    }

    /// <summary>
    /// Creates a take manifest with an attached, reproducible fingerprint of the
    /// propagation solver inputs and per-receiver sparse path responses.
    /// </summary>
    public RenderedTakeManifest(
        RecordingSessionManifest session,
        AcousticPropagationRequest propagationRequest,
        RenderedSignal source,
        MultiChannelRenderedSignal rendered,
        AcousticPropagationEvidence propagationEvidence)
        : this(session, propagationRequest, source, rendered)
    {
        ArgumentNullException.ThrowIfNull(propagationEvidence);
        if (propagationEvidence.SourceId != propagationRequest.SourceId ||
            propagationEvidence.VenueId != propagationRequest.VenueId ||
            propagationEvidence.VenueVersion != propagationRequest.VenueVersion ||
            propagationEvidence.MicrophoneRigId != propagationRequest.MicrophoneRigId ||
            propagationEvidence.CoordinateFrameId != propagationRequest.CoordinateFrame.Id ||
            propagationEvidence.Channels.Count != propagationRequest.Receivers.Count ||
            propagationEvidence.RequestSha256 != AcousticPropagationEvidence.ComputeRequestDigest(propagationRequest))
            throw new ArgumentException(
                "Propagation evidence must describe the exact source, venue, frame, rig, and receiver layout in the request.",
                nameof(propagationEvidence));

        PropagationSolverId = propagationEvidence.SolverId;
        PropagationSolverRevision = propagationEvidence.SolverRevision;
        RoomGeometryRevision = propagationEvidence.RoomGeometryRevision;
        PropagationRoomId = propagationEvidence.RoomId;
        PropagationEvidenceSha256 = propagationEvidence.EvidenceSha256;
    }

    public string SessionId { get; }
    public int SessionVersion { get; }
    public string ScoreRevision { get; }
    public string PerformanceRevision { get; }
    public string VenueId { get; }
    public int VenueVersion { get; }
    public string MicrophoneRigId { get; }
    public string SourceId { get; }
    public int PropagationContractVersion { get; }
    public int SampleRateHz { get; }
    public int FrameCount { get; }
    public int ChannelCount { get; }
    public string SourceSignalSha256 { get; }
    public string RenderedAudioSha256 { get; }
    /// <summary>Solver identity recorded by optional propagation evidence.</summary>
    public string? PropagationSolverId { get; private set; }
    /// <summary>Solver revision recorded by optional propagation evidence.</summary>
    public string? PropagationSolverRevision { get; private set; }
    /// <summary>Room geometry revision recorded by optional propagation evidence.</summary>
    public string? RoomGeometryRevision { get; private set; }
    /// <summary>Physics room identity recorded by optional propagation evidence.</summary>
    public string? PropagationRoomId { get; private set; }
    /// <summary>SHA-256 fingerprint of the request, solver metadata, and sparse response paths.</summary>
    public string? PropagationEvidenceSha256 { get; private set; }

    private static string ComputeSignalDigest(RenderedSignal signal)
    {
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        AppendInt32(hash, signal.SampleRateHz);
        AppendInt32(hash, signal.FrameCount);
        AppendSamples(hash, signal.Samples.Span);
        return Convert.ToHexString(hash.GetHashAndReset()).ToLowerInvariant();
    }

    private static string ComputeMultichannelDigest(MultiChannelRenderedSignal signal)
    {
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        AppendInt32(hash, signal.SampleRateHz);
        AppendInt32(hash, signal.FrameCount);
        AppendInt32(hash, signal.ChannelCount);
        foreach (var channel in signal.Channels.OrderBy(channel => channel.ChannelIndex))
        {
            var id = System.Text.Encoding.UTF8.GetBytes(channel.MicrophoneId);
            AppendInt32(hash, id.Length);
            hash.AppendData(id);
            AppendInt32(hash, channel.ChannelIndex);
            AppendSamples(hash, channel.Signal.Samples.Span);
        }
        return Convert.ToHexString(hash.GetHashAndReset()).ToLowerInvariant();
    }

    private static void AppendSamples(IncrementalHash hash, ReadOnlySpan<float> samples)
    {
        Span<byte> bytes = stackalloc byte[sizeof(float)];
        foreach (var sample in samples)
        {
            BinaryPrimitives.WriteInt32LittleEndian(bytes, BitConverter.SingleToInt32Bits(sample));
            hash.AppendData(bytes);
        }
    }

    private static void AppendInt32(IncrementalHash hash, int value)
    {
        Span<byte> bytes = stackalloc byte[sizeof(int)];
        BinaryPrimitives.WriteInt32LittleEndian(bytes, value);
        hash.AppendData(bytes);
    }
}
