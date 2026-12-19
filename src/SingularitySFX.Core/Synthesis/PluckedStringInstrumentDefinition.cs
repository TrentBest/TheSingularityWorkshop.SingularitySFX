namespace SingularitySFX.Core.Synthesis;

/// <summary>Describes the evidence supporting a physical parameter set.</summary>
public enum InstrumentParameterProvenance
{
    /// <summary>Parameters are illustrative or model estimates, not instrument measurements.</summary>
    Estimated = 0,
    /// <summary>Parameters were obtained from measurements but have not been calibrated as a model.</summary>
    Measured = 1,
    /// <summary>Parameters were fitted or calibrated against a declared reference.</summary>
    Calibrated = 2
}

/// <summary>
/// Immutable, versioned physical definition for one ideal plucked-string instrument.
/// Physical values use SI units. Provenance describes the parameter set, not the
/// acoustic accuracy of the current ideal-string solver.
/// </summary>
public sealed class PluckedStringInstrumentDefinition
{
    public const int CurrentSchemaVersion = 1;

    public PluckedStringInstrumentDefinition(
        string instrumentId,
        string revision,
        double speakingLengthMeters,
        double tensionNewtons,
        double linearDensityKilogramsPerMeter,
        double fundamentalDecaySeconds,
        double defaultPluckPositionFraction,
        double defaultDisplacementMeters,
        double defaultAmplitude = 1.0,
        InstrumentParameterProvenance parameterProvenance = InstrumentParameterProvenance.Estimated,
        string? provenanceReference = null,
        int schemaVersion = CurrentSchemaVersion,
        InstrumentMeasurementContext? measurementContext = null,
        InstrumentParameterUncertainty? parameterUncertainty = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(instrumentId);
        ArgumentException.ThrowIfNullOrWhiteSpace(revision);
        if (schemaVersion != CurrentSchemaVersion)
            throw new ArgumentOutOfRangeException(nameof(schemaVersion), schemaVersion,
                $"Only schema version {CurrentSchemaVersion} is supported.");
        RequirePositiveFinite(speakingLengthMeters, nameof(speakingLengthMeters));
        RequirePositiveFinite(tensionNewtons, nameof(tensionNewtons));
        RequirePositiveFinite(linearDensityKilogramsPerMeter, nameof(linearDensityKilogramsPerMeter));
        RequirePositiveFinite(fundamentalDecaySeconds, nameof(fundamentalDecaySeconds));
        if (!double.IsFinite(defaultPluckPositionFraction) ||
            defaultPluckPositionFraction <= 0 || defaultPluckPositionFraction >= 1)
            throw new ArgumentOutOfRangeException(nameof(defaultPluckPositionFraction));
        RequirePositiveFinite(defaultDisplacementMeters, nameof(defaultDisplacementMeters));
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
        SpeakingLengthMeters = speakingLengthMeters;
        TensionNewtons = tensionNewtons;
        LinearDensityKilogramsPerMeter = linearDensityKilogramsPerMeter;
        FundamentalDecaySeconds = fundamentalDecaySeconds;
        DefaultPluckPositionFraction = defaultPluckPositionFraction;
        DefaultDisplacementMeters = defaultDisplacementMeters;
        DefaultAmplitude = defaultAmplitude;
        ParameterProvenance = parameterProvenance;
        ProvenanceReference = provenanceReference;
        MeasurementContext = measurementContext;
        ParameterUncertainty = parameterUncertainty;
    }

    public string InstrumentId { get; }
    public string Revision { get; }
    public int SchemaVersion { get; }
    public double SpeakingLengthMeters { get; }
    public double TensionNewtons { get; }
    public double LinearDensityKilogramsPerMeter { get; }
    public double FundamentalDecaySeconds { get; }
    public double DefaultPluckPositionFraction { get; }
    public double DefaultDisplacementMeters { get; }
    public double DefaultAmplitude { get; }
    public InstrumentParameterProvenance ParameterProvenance { get; }
    public string? ProvenanceReference { get; }
    public InstrumentMeasurementContext? MeasurementContext { get; }
    public InstrumentParameterUncertainty? ParameterUncertainty { get; }

    /// <summary>Creates a render request using this definition's physical parameters and defaults.</summary>
    public PluckedStringPerformance CreatePerformance(
        int sampleRateHz,
        double durationSeconds,
        double? pluckPositionFraction = null,
        double? displacementMeters = null,
        double? amplitude = null) =>
        new(
            sampleRateHz,
            durationSeconds,
            SpeakingLengthMeters,
            TensionNewtons,
            LinearDensityKilogramsPerMeter,
            pluckPositionFraction ?? DefaultPluckPositionFraction,
            displacementMeters ?? DefaultDisplacementMeters,
            FundamentalDecaySeconds,
            amplitude ?? DefaultAmplitude);

    private static void RequirePositiveFinite(double value, string parameterName)
    {
        if (!double.IsFinite(value) || value <= 0)
            throw new ArgumentOutOfRangeException(parameterName, value, "Value must be positive and finite.");
    }
}
