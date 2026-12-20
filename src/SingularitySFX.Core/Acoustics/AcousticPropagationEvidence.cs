using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;

namespace SingularitySFX.Core.Acoustics;

/// <summary>One sparse geometric arrival reported by a propagation solver.</summary>
public sealed record AcousticPropagationTapEvidence(
    string PathId,
    double PathLengthMeters,
    double DelaySeconds,
    double PressureGain);

/// <summary>One solver response bound to a specific microphone receiver.</summary>
public sealed record AcousticPropagationChannelEvidence(
    string MicrophoneId,
    int ChannelIndex,
    string SourceId,
    string ListenerId,
    string RoomId,
    double SpeedOfSoundMetersPerSecond,
    IReadOnlyList<AcousticPropagationTapEvidence> Taps);

/// <summary>
/// Immutable evidence envelope for the exact propagation request and sparse responses
/// supplied to an audio renderer. Its digest is a reproducibility fingerprint, not a
/// cryptographic proof that the named solver or room geometry is truthful.
/// </summary>
public sealed class AcousticPropagationEvidence
{
    public AcousticPropagationEvidence(
        AcousticPropagationRequest request,
        string solverId,
        string solverRevision,
        string roomGeometryRevision,
        IEnumerable<AcousticPropagationChannelEvidence> channels)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentException.ThrowIfNullOrWhiteSpace(solverId);
        ArgumentException.ThrowIfNullOrWhiteSpace(solverRevision);
        ArgumentException.ThrowIfNullOrWhiteSpace(roomGeometryRevision);
        ArgumentNullException.ThrowIfNull(channels);

        var snapshot = channels
            .Select(channel =>
            {
                if (channel is null)
                    throw new ArgumentException("Propagation evidence channels cannot contain null entries.", nameof(channels));
                var taps = channel.Taps ??
                    throw new ArgumentException("Channel taps are required.", nameof(channels));
                if (taps.Any(tap => tap is null))
                    throw new ArgumentException("Propagation evidence taps cannot contain null entries.", nameof(channels));
                return channel with
                {
                    Taps = Array.AsReadOnly(taps
                        .OrderBy(tap => tap.DelaySeconds)
                        .ThenBy(tap => tap.PathId, StringComparer.Ordinal)
                        .ToArray())
                };
            })
            .OrderBy(channel => channel.ChannelIndex)
            .ToArray();
        var expected = request.Receivers
            .Select(receiver => (receiver.MicrophoneId, receiver.ChannelIndex))
            .ToHashSet();
        var actual = snapshot
            .Select(channel => (channel.MicrophoneId, channel.ChannelIndex))
            .ToHashSet();

        if (snapshot.Length != expected.Count || !expected.SetEquals(actual))
            throw new ArgumentException("Evidence must cover every requested microphone and channel exactly once.", nameof(channels));
        if (snapshot.Any(channel =>
                string.IsNullOrWhiteSpace(channel.MicrophoneId) ||
                !string.Equals(channel.SourceId, request.SourceId, StringComparison.Ordinal) ||
                !string.Equals(channel.ListenerId, channel.MicrophoneId, StringComparison.Ordinal) ||
                string.IsNullOrWhiteSpace(channel.RoomId) ||
                !double.IsFinite(channel.SpeedOfSoundMetersPerSecond) ||
                channel.SpeedOfSoundMetersPerSecond <= 0d ||
                channel.Taps.Count == 0 ||
                channel.Taps.Select(tap => tap.PathId).Distinct(StringComparer.Ordinal).Count() != channel.Taps.Count ||
                channel.Taps.Any(tap =>
                    tap is null ||
                    string.IsNullOrWhiteSpace(tap.PathId) ||
                    !double.IsFinite(tap.PathLengthMeters) || tap.PathLengthMeters <= 0d ||
                    !double.IsFinite(tap.DelaySeconds) || tap.DelaySeconds < 0d ||
                    !double.IsFinite(tap.PressureGain) || tap.PressureGain < 0d)))
            throw new ArgumentException("Each channel requires finite, physically bounded path evidence tied to the requested source and listener.", nameof(channels));
        if (snapshot.Select(channel => channel.RoomId).Distinct(StringComparer.Ordinal).Count() != 1 ||
            snapshot.Select(channel => channel.SpeedOfSoundMetersPerSecond).Distinct().Count() != 1)
            throw new ArgumentException("All receiver responses must share one room identity and sound-speed configuration.", nameof(channels));

        SolverId = solverId;
        SolverRevision = solverRevision;
        RoomGeometryRevision = roomGeometryRevision;
        SourceId = request.SourceId;
        VenueId = request.VenueId;
        VenueVersion = request.VenueVersion;
        MicrophoneRigId = request.MicrophoneRigId;
        CoordinateFrameId = request.CoordinateFrame.Id;
        RoomId = snapshot[0].RoomId;
        SpeedOfSoundMetersPerSecond = snapshot[0].SpeedOfSoundMetersPerSecond;
        Channels = Array.AsReadOnly(snapshot);
        RequestSha256 = ComputeRequestDigest(request);
        EvidenceSha256 = ComputeDigest(request, this);
    }

    public string SolverId { get; }
    public string SolverRevision { get; }
    public string RoomGeometryRevision { get; }
    public string SourceId { get; }
    public string VenueId { get; }
    public int VenueVersion { get; }
    public string MicrophoneRigId { get; }
    public string CoordinateFrameId { get; }
    public string RoomId { get; }
    public double SpeedOfSoundMetersPerSecond { get; }
    public IReadOnlyList<AcousticPropagationChannelEvidence> Channels { get; }
    public string RequestSha256 { get; }
    public string EvidenceSha256 { get; }

    internal static string ComputeRequestDigest(AcousticPropagationRequest request)
    {
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        AppendString(hash, request.SourceId);
        AppendDouble(hash, request.SourcePosition.X);
        AppendDouble(hash, request.SourcePosition.Y);
        AppendDouble(hash, request.SourcePosition.Z);
        AppendDouble(hash, request.SourceReferenceLevelDbSpl);
        AppendDouble(hash, request.SourceReferenceDistanceMeters);
        AppendString(hash, request.VenueId);
        AppendInt32(hash, request.VenueVersion);
        AppendInt32(hash, request.ContractVersion);
        AppendString(hash, request.CoordinateFrame.Id);
        AppendString(hash, request.CoordinateFrame.LengthUnit);
        AppendString(hash, request.CoordinateFrame.UpAxis);
        AppendString(hash, request.CoordinateFrame.Handedness);
        AppendString(hash, request.MicrophoneRigId);
        AppendInt32(hash, (int)request.VenueFidelity);
        AppendDouble(hash, request.SpeedOfSoundMetersPerSecond);
        foreach (var receiver in request.Receivers.OrderBy(item => item.ChannelIndex))
        {
            AppendString(hash, receiver.MicrophoneId);
            AppendInt32(hash, receiver.ChannelIndex);
            AppendDouble(hash, receiver.Position.X);
            AppendDouble(hash, receiver.Position.Y);
            AppendDouble(hash, receiver.Position.Z);
            AppendDouble(hash, receiver.Forward.X);
            AppendDouble(hash, receiver.Forward.Y);
            AppendDouble(hash, receiver.Forward.Z);
        }
        return Convert.ToHexString(hash.GetHashAndReset()).ToLowerInvariant();
    }

    private static string ComputeDigest(AcousticPropagationRequest request, AcousticPropagationEvidence evidence)
    {
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        AppendString(hash, ComputeRequestDigest(request));
        AppendString(hash, evidence.SolverId);
        AppendString(hash, evidence.SolverRevision);
        AppendString(hash, evidence.RoomGeometryRevision);
        AppendString(hash, request.SourceId);
        AppendDouble(hash, request.SourcePosition.X);
        AppendDouble(hash, request.SourcePosition.Y);
        AppendDouble(hash, request.SourcePosition.Z);
        AppendDouble(hash, request.SourceReferenceLevelDbSpl);
        AppendDouble(hash, request.SourceReferenceDistanceMeters);
        AppendString(hash, request.VenueId);
        AppendInt32(hash, request.VenueVersion);
        AppendString(hash, request.CoordinateFrame.Id);
        AppendString(hash, request.CoordinateFrame.LengthUnit);
        AppendString(hash, request.CoordinateFrame.UpAxis);
        AppendString(hash, request.CoordinateFrame.Handedness);
        AppendString(hash, request.MicrophoneRigId);
        AppendInt32(hash, (int)request.VenueFidelity);
        AppendDouble(hash, evidence.SpeedOfSoundMetersPerSecond);
        AppendInt32(hash, evidence.Channels.Count);

        foreach (var receiver in request.Receivers.OrderBy(item => item.ChannelIndex))
        {
            AppendString(hash, receiver.MicrophoneId);
            AppendInt32(hash, receiver.ChannelIndex);
            AppendDouble(hash, receiver.Position.X);
            AppendDouble(hash, receiver.Position.Y);
            AppendDouble(hash, receiver.Position.Z);
            AppendDouble(hash, receiver.Forward.X);
            AppendDouble(hash, receiver.Forward.Y);
            AppendDouble(hash, receiver.Forward.Z);
        }

        foreach (var channel in evidence.Channels)
        {
            AppendInt32(hash, channel.Taps.Count);
            AppendString(hash, channel.MicrophoneId);
            AppendInt32(hash, channel.ChannelIndex);
            AppendString(hash, channel.SourceId);
            AppendString(hash, channel.ListenerId);
            AppendString(hash, channel.RoomId);
            foreach (var tap in channel.Taps)
            {
                AppendString(hash, tap.PathId);
                AppendDouble(hash, tap.PathLengthMeters);
                AppendDouble(hash, tap.DelaySeconds);
                AppendDouble(hash, tap.PressureGain);
            }
        }

        return Convert.ToHexString(hash.GetHashAndReset()).ToLowerInvariant();
    }

    private static void AppendString(IncrementalHash hash, string value)
    {
        var bytes = System.Text.Encoding.UTF8.GetBytes(value);
        AppendInt32(hash, bytes.Length);
        hash.AppendData(bytes);
    }

    private static void AppendInt32(IncrementalHash hash, int value)
    {
        Span<byte> bytes = stackalloc byte[sizeof(int)];
        BinaryPrimitives.WriteInt32LittleEndian(bytes, value);
        hash.AppendData(bytes);
    }

    private static void AppendDouble(IncrementalHash hash, double value)
    {
        Span<byte> bytes = stackalloc byte[sizeof(long)];
        BinaryPrimitives.WriteInt64LittleEndian(bytes, BitConverter.DoubleToInt64Bits(value));
        hash.AppendData(bytes);
    }
}
