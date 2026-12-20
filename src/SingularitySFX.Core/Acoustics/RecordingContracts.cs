namespace SingularitySFX.Core.Acoustics;

/// <summary>How strongly a venue profile is supported by physical evidence.</summary>
public enum AcousticFidelity
{
    Measured,
    CalibratedModel,
    PhysicsModel,
    Illustrative
}

/// <summary>Coordinate conventions shared by source, venue, and receiver positions.</summary>
public sealed record AcousticCoordinateFrame
{
    public AcousticCoordinateFrame(string id, string lengthUnit, string upAxis, string handedness)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        if (!string.Equals(lengthUnit, "metre", StringComparison.Ordinal))
            throw new ArgumentException("Acoustic coordinates use metres.", nameof(lengthUnit));
        if (upAxis is not ("+Y" or "+Z"))
            throw new ArgumentException("Up axis must be +Y or +Z.", nameof(upAxis));
        if (handedness is not ("right" or "left"))
            throw new ArgumentException("Handedness must be right or left.", nameof(handedness));

        Id = id;
        LengthUnit = lengthUnit;
        UpAxis = upAxis;
        Handedness = handedness;
    }

    public string Id { get; }
    public string LengthUnit { get; }
    public string UpAxis { get; }
    public string Handedness { get; }
}

/// <summary>A position in metres in a declared acoustic coordinate frame.</summary>
public readonly record struct AcousticPosition(double X, double Y, double Z)
{
    public bool IsFinite => double.IsFinite(X) && double.IsFinite(Y) && double.IsFinite(Z);
}

/// <summary>Rights and attribution attached to an acoustic measurement source.</summary>
public sealed record AcousticDataProvenance
{
    public AcousticDataProvenance(
        string sourceName,
        string sourceVersion,
        string license,
        string attribution,
        bool permitsRedistribution,
        bool permitsDerivativeWorks,
        string? sourceUri = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sourceName);
        ArgumentException.ThrowIfNullOrWhiteSpace(sourceVersion);
        ArgumentException.ThrowIfNullOrWhiteSpace(license);
        ArgumentException.ThrowIfNullOrWhiteSpace(attribution);
        if (sourceUri is not null &&
            (!Uri.TryCreate(sourceUri, UriKind.Absolute, out var uri) ||
             uri.Scheme is not ("https" or "http")))
            throw new ArgumentException("Source URI must be an absolute HTTP(S) URI.", nameof(sourceUri));

        SourceName = sourceName;
        SourceVersion = sourceVersion;
        License = license;
        Attribution = attribution;
        PermitsRedistribution = permitsRedistribution;
        PermitsDerivativeWorks = permitsDerivativeWorks;
        SourceUri = sourceUri;
    }

    public string SourceName { get; }
    public string SourceVersion { get; }
    public string License { get; }
    public string Attribution { get; }
    public bool PermitsRedistribution { get; }
    public bool PermitsDerivativeWorks { get; }
    public string? SourceUri { get; }
}

/// <summary>
/// Describes a measured acoustic response collection. This is metadata only; it does
/// not claim that a renderer or convolution engine is present.
/// </summary>
public sealed record AcousticMeasurementSet
{
    public AcousticMeasurementSet(
        string id,
        AcousticDataProvenance provenance,
        int sampleRateHz,
        int channelCount,
        string channelLayout,
        string measurementMethod,
        string contentSha256,
        IReadOnlyList<AcousticPosition> receiverPositions)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        ArgumentNullException.ThrowIfNull(provenance);
        ArgumentException.ThrowIfNullOrWhiteSpace(channelLayout);
        ArgumentException.ThrowIfNullOrWhiteSpace(measurementMethod);
        ArgumentException.ThrowIfNullOrWhiteSpace(contentSha256);
        if (sampleRateHz < 8_000 || sampleRateHz > 768_000)
            throw new ArgumentOutOfRangeException(nameof(sampleRateHz));
        if (channelCount < 1 || channelCount > 256)
            throw new ArgumentOutOfRangeException(nameof(channelCount));
        if (contentSha256.Length != 64 || contentSha256.Any(c => !Uri.IsHexDigit(c)))
            throw new ArgumentException("Content digest must be a 64-character SHA-256 hex value.", nameof(contentSha256));
        ArgumentNullException.ThrowIfNull(receiverPositions);
        var positions = receiverPositions.ToArray();
        if (positions.Length == 0 || positions.Any(position => !position.IsFinite))
            throw new ArgumentException("At least one finite receiver position is required.", nameof(receiverPositions));

        Id = id;
        Provenance = provenance;
        SampleRateHz = sampleRateHz;
        ChannelCount = channelCount;
        ChannelLayout = channelLayout;
        MeasurementMethod = measurementMethod;
        ContentSha256 = contentSha256.ToLowerInvariant();
        ReceiverPositions = Array.AsReadOnly(positions);
    }

    public string Id { get; }
    public AcousticDataProvenance Provenance { get; }
    public int SampleRateHz { get; }
    public int ChannelCount { get; }
    public string ChannelLayout { get; }
    public string MeasurementMethod { get; }
    public string ContentSha256 { get; }
    public IReadOnlyList<AcousticPosition> ReceiverPositions { get; }
}

/// <summary>
/// Versioned venue identity and acoustic evidence. Measured profiles require explicit
/// provenance; display names never imply measured accuracy.
/// </summary>
public sealed record AcousticVenueProfile
{
    public AcousticVenueProfile(
        string id,
        int version,
        string displayName,
        AcousticFidelity fidelity,
        AcousticCoordinateFrame coordinateFrame,
        AcousticDataProvenance provenance,
        AcousticMeasurementSet? measurementSet = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        ArgumentException.ThrowIfNullOrWhiteSpace(displayName);
        ArgumentNullException.ThrowIfNull(coordinateFrame);
        ArgumentNullException.ThrowIfNull(provenance);
        if (version < 1)
            throw new ArgumentOutOfRangeException(nameof(version));
        if (!Enum.IsDefined(fidelity))
            throw new ArgumentOutOfRangeException(nameof(fidelity));
        if (fidelity == AcousticFidelity.Measured && measurementSet is null)
            throw new ArgumentException("Measured venues require a measurement set.", nameof(measurementSet));
        if (measurementSet is not null &&
            (!measurementSet.Provenance.PermitsDerivativeWorks ||
             !measurementSet.Provenance.PermitsRedistribution))
            throw new ArgumentException(
                "A measurement set must permit derivative works and redistribution before it can be embedded in a venue profile.",
                nameof(measurementSet));

        Id = id;
        Version = version;
        DisplayName = displayName;
        Fidelity = fidelity;
        CoordinateFrame = coordinateFrame;
        Provenance = provenance;
        MeasurementSet = measurementSet;
    }

    public string Id { get; }
    public int Version { get; }
    public string DisplayName { get; }
    public AcousticFidelity Fidelity { get; }
    public AcousticCoordinateFrame CoordinateFrame { get; }
    public AcousticDataProvenance Provenance { get; }
    public AcousticMeasurementSet? MeasurementSet { get; }
}

/// <summary>Microphone identity and placement for one receiver channel.</summary>
public sealed record AcousticMicrophone
{
    public AcousticMicrophone(
        string id,
        string model,
        string polarPattern,
        AcousticPosition position,
        AcousticPosition forward,
        int channelIndex,
        string? calibrationReference = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        ArgumentException.ThrowIfNullOrWhiteSpace(model);
        ArgumentException.ThrowIfNullOrWhiteSpace(polarPattern);
        if (!position.IsFinite || !forward.IsFinite ||
            (forward.X == 0 && forward.Y == 0 && forward.Z == 0))
            throw new ArgumentException("Microphone position and non-zero forward vector must be finite.");
        if (channelIndex < 0)
            throw new ArgumentOutOfRangeException(nameof(channelIndex));
        Id = id;
        Model = model;
        PolarPattern = polarPattern;
        Position = position;
        Forward = forward;
        ChannelIndex = channelIndex;
        CalibrationReference = calibrationReference;
    }

    public string Id { get; }
    public string Model { get; }
    public string PolarPattern { get; }
    public AcousticPosition Position { get; }
    public AcousticPosition Forward { get; }
    public int ChannelIndex { get; }
    public string? CalibrationReference { get; }
}

/// <summary>An immutable microphone rig with unique microphones and output channels.</summary>
public sealed record AcousticMicrophoneRig
{
    public AcousticMicrophoneRig(string id, IEnumerable<AcousticMicrophone> microphones)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        ArgumentNullException.ThrowIfNull(microphones);
        var snapshot = microphones.ToArray();
        if (snapshot.Length == 0 || snapshot.Any(microphone => microphone is null))
            throw new ArgumentException("A microphone rig requires non-null microphones.", nameof(microphones));
        if (snapshot.Select(microphone => microphone.Id).Distinct(StringComparer.Ordinal).Count() != snapshot.Length)
            throw new ArgumentException("Microphone IDs must be unique.", nameof(microphones));
        if (snapshot.Select(microphone => microphone.ChannelIndex).Distinct().Count() != snapshot.Length)
            throw new ArgumentException("Microphone output channels must be unique.", nameof(microphones));
        Id = id;
        Microphones = Array.AsReadOnly(snapshot);
    }

    public string Id { get; }
    public IReadOnlyList<AcousticMicrophone> Microphones { get; }
}

/// <summary>
/// Reproducibility manifest for a planned offline take. Performance and source model
/// identifiers are references owned by their respective domains, not SFX-owned objects.
/// </summary>
public sealed record RecordingSessionManifest
{
    public RecordingSessionManifest(
        string id,
        int version,
        string scoreRevision,
        string performanceRevision,
        IReadOnlyDictionary<string, string> sourceModelRevisions,
        AcousticVenueProfile venue,
        AcousticMicrophoneRig microphoneRig,
        int sampleRateHz,
        string channelLayout,
        int deterministicSeed)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        ArgumentException.ThrowIfNullOrWhiteSpace(scoreRevision);
        ArgumentException.ThrowIfNullOrWhiteSpace(performanceRevision);
        ArgumentNullException.ThrowIfNull(sourceModelRevisions);
        ArgumentNullException.ThrowIfNull(venue);
        ArgumentNullException.ThrowIfNull(microphoneRig);
        ArgumentException.ThrowIfNullOrWhiteSpace(channelLayout);
        if (version < 1)
            throw new ArgumentOutOfRangeException(nameof(version));
        if (sampleRateHz < 8_000 || sampleRateHz > 768_000)
            throw new ArgumentOutOfRangeException(nameof(sampleRateHz));
        var revisions = sourceModelRevisions.ToDictionary(pair => pair.Key, pair => pair.Value, StringComparer.Ordinal);
        if (revisions.Count == 0 || revisions.Any(pair =>
                string.IsNullOrWhiteSpace(pair.Key) || string.IsNullOrWhiteSpace(pair.Value)))
            throw new ArgumentException("At least one named source model revision is required.", nameof(sourceModelRevisions));

        Id = id;
        Version = version;
        ScoreRevision = scoreRevision;
        PerformanceRevision = performanceRevision;
        SourceModelRevisions = new System.Collections.ObjectModel.ReadOnlyDictionary<string, string>(revisions);
        Venue = venue;
        MicrophoneRig = microphoneRig;
        SampleRateHz = sampleRateHz;
        ChannelLayout = channelLayout;
        DeterministicSeed = deterministicSeed;
    }

    public string Id { get; }
    public int Version { get; }
    public string ScoreRevision { get; }
    public string PerformanceRevision { get; }
    public IReadOnlyDictionary<string, string> SourceModelRevisions { get; }
    public AcousticVenueProfile Venue { get; }
    public AcousticMicrophoneRig MicrophoneRig { get; }
    public int SampleRateHz { get; }
    public string ChannelLayout { get; }
    public int DeterministicSeed { get; }
}


/// <summary>
/// A host-neutral receiver layout for a Physics-owned propagation calculation.
/// Positions and forward vectors use the venue's declared coordinate frame.
/// </summary>
public sealed record AcousticPropagationReceiver
{
    public AcousticPropagationReceiver(string microphoneId, AcousticPosition position, AcousticPosition forward, int channelIndex)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(microphoneId);
        if (!position.IsFinite || !forward.IsFinite ||
            (forward.X == 0d && forward.Y == 0d && forward.Z == 0d))
            throw new ArgumentException("Receiver position and non-zero forward vector must be finite.");
        if (channelIndex < 0)
            throw new ArgumentOutOfRangeException(nameof(channelIndex));
        MicrophoneId = microphoneId;
        Position = position;
        Forward = forward;
        ChannelIndex = channelIndex;
    }

    public string MicrophoneId { get; }
    public AcousticPosition Position { get; }
    /// <summary>Preserved for directional microphone models; the current Physics baseline is omnidirectional.</summary>
    public AcousticPosition Forward { get; }
    public int ChannelIndex { get; }
}

/// <summary>
/// Versioned, host-neutral input for Physics-owned source-to-receiver propagation.
/// This describes placement and source reference conditions; it does not calculate propagation.
/// </summary>
public sealed record AcousticPropagationRequest
{
    public const int CurrentContractVersion = 1;

    public AcousticPropagationRequest(
        string sourceId,
        AcousticPosition sourcePosition,
        double sourceReferenceLevelDbSpl,
        double sourceReferenceDistanceMeters,
        AcousticVenueProfile venue,
        AcousticMicrophoneRig microphoneRig,
        double speedOfSoundMetersPerSecond = 343d)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sourceId);
        ArgumentNullException.ThrowIfNull(venue);
        ArgumentNullException.ThrowIfNull(microphoneRig);
        if (!sourcePosition.IsFinite)
            throw new ArgumentException("Source position must be finite.", nameof(sourcePosition));
        if (!double.IsFinite(sourceReferenceLevelDbSpl))
            throw new ArgumentOutOfRangeException(nameof(sourceReferenceLevelDbSpl));
        if (!double.IsFinite(sourceReferenceDistanceMeters) || sourceReferenceDistanceMeters <= 0d)
            throw new ArgumentOutOfRangeException(nameof(sourceReferenceDistanceMeters));
        if (!double.IsFinite(speedOfSoundMetersPerSecond) || speedOfSoundMetersPerSecond <= 0d)
            throw new ArgumentOutOfRangeException(nameof(speedOfSoundMetersPerSecond));

        SourceId = sourceId;
        SourcePosition = sourcePosition;
        SourceReferenceLevelDbSpl = sourceReferenceLevelDbSpl;
        SourceReferenceDistanceMeters = sourceReferenceDistanceMeters;
        VenueId = venue.Id;
        VenueVersion = venue.Version;
        CoordinateFrame = venue.CoordinateFrame;
        VenueFidelity = venue.Fidelity;
        MicrophoneRigId = microphoneRig.Id;
        SpeedOfSoundMetersPerSecond = speedOfSoundMetersPerSecond;
        Receivers = Array.AsReadOnly(microphoneRig.Microphones
            .OrderBy(microphone => microphone.ChannelIndex)
            .Select(microphone => new AcousticPropagationReceiver(
                microphone.Id, microphone.Position, microphone.Forward, microphone.ChannelIndex))
            .ToArray());
    }

    public int ContractVersion => CurrentContractVersion;
    public string SourceId { get; }
    public AcousticPosition SourcePosition { get; }
    public double SourceReferenceLevelDbSpl { get; }
    public double SourceReferenceDistanceMeters { get; }
    public string VenueId { get; }
    public int VenueVersion { get; }
    public AcousticCoordinateFrame CoordinateFrame { get; }
    public AcousticFidelity VenueFidelity { get; }
    public string MicrophoneRigId { get; }
    public double SpeedOfSoundMetersPerSecond { get; }
    public IReadOnlyList<AcousticPropagationReceiver> Receivers { get; }
}
