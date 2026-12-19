namespace SingularitySFX.Core.Synthesis;

/// <summary>
/// Immutable, revisioned physical parameters and default strike controls for a
/// first-order circular membrane. This is not a complete drum-kit definition.
/// </summary>
public sealed class StruckMembraneInstrumentDefinition
{
    public const int CurrentSchemaVersion = 1;

    public StruckMembraneInstrumentDefinition(
        string instrumentId,
        string revision,
        double radiusMeters,
        double tensionNewtonsPerMeter,
        double arealDensityKilogramsPerSquareMeter,
        double fundamentalDecaySeconds,
        double defaultRadialStrikePosition = 0.35,
        double defaultStrikeAngleRadians = 0,
        double defaultAmplitude = 0.8,
        InstrumentParameterProvenance parameterProvenance = InstrumentParameterProvenance.Estimated,
        string? provenanceReference = null,
        int schemaVersion = CurrentSchemaVersion)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(instrumentId);
        ArgumentException.ThrowIfNullOrWhiteSpace(revision);
        if (schemaVersion != CurrentSchemaVersion)
            throw new ArgumentOutOfRangeException(nameof(schemaVersion), schemaVersion,
                $"Only schema version {CurrentSchemaVersion} is supported.");
        RequirePositiveFinite(radiusMeters, nameof(radiusMeters));
        RequirePositiveFinite(tensionNewtonsPerMeter, nameof(tensionNewtonsPerMeter));
        RequirePositiveFinite(arealDensityKilogramsPerSquareMeter, nameof(arealDensityKilogramsPerSquareMeter));
        RequirePositiveFinite(fundamentalDecaySeconds, nameof(fundamentalDecaySeconds));
        if (!double.IsFinite(defaultRadialStrikePosition) || defaultRadialStrikePosition < 0 || defaultRadialStrikePosition > 1)
            throw new ArgumentOutOfRangeException(nameof(defaultRadialStrikePosition));
        if (!double.IsFinite(defaultStrikeAngleRadians))
            throw new ArgumentOutOfRangeException(nameof(defaultStrikeAngleRadians));
        if (!double.IsFinite(defaultAmplitude) || defaultAmplitude < 0 || defaultAmplitude > 1)
            throw new ArgumentOutOfRangeException(nameof(defaultAmplitude));
        if (!Enum.IsDefined(parameterProvenance))
            throw new ArgumentOutOfRangeException(nameof(parameterProvenance));
        if (parameterProvenance == InstrumentParameterProvenance.Estimated)
        {
            if (!string.IsNullOrWhiteSpace(provenanceReference))
                throw new ArgumentException("Estimated parameters cannot claim a measurement or calibration reference.", nameof(provenanceReference));
        }
        else
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(provenanceReference);
        }

        InstrumentId = instrumentId;
        Revision = revision;
        SchemaVersion = schemaVersion;
        RadiusMeters = radiusMeters;
        TensionNewtonsPerMeter = tensionNewtonsPerMeter;
        ArealDensityKilogramsPerSquareMeter = arealDensityKilogramsPerSquareMeter;
        FundamentalDecaySeconds = fundamentalDecaySeconds;
        DefaultRadialStrikePosition = defaultRadialStrikePosition;
        DefaultStrikeAngleRadians = defaultStrikeAngleRadians;
        DefaultAmplitude = defaultAmplitude;
        ParameterProvenance = parameterProvenance;
        ProvenanceReference = provenanceReference;
    }

    public string InstrumentId { get; }
    public string Revision { get; }
    public int SchemaVersion { get; }
    public double RadiusMeters { get; }
    public double TensionNewtonsPerMeter { get; }
    public double ArealDensityKilogramsPerSquareMeter { get; }
    public double FundamentalDecaySeconds { get; }
    public double DefaultRadialStrikePosition { get; }
    public double DefaultStrikeAngleRadians { get; }
    public double DefaultAmplitude { get; }
    public InstrumentParameterProvenance ParameterProvenance { get; }
    public string? ProvenanceReference { get; }

    public StruckMembranePerformance CreatePerformance(int sampleRateHz, double durationSeconds, IEnumerable<StruckMembraneHit> hits) =>
        new(sampleRateHz, durationSeconds, RadiusMeters, TensionNewtonsPerMeter,
            ArealDensityKilogramsPerSquareMeter, FundamentalDecaySeconds, hits);

    private static void RequirePositiveFinite(double value, string parameterName)
    {
        if (!double.IsFinite(value) || value <= 0)
            throw new ArgumentOutOfRangeException(parameterName, value, "Value must be positive and finite.");
    }
}
