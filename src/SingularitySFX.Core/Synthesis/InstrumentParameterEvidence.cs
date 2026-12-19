namespace SingularitySFX.Core.Synthesis;

/// <summary>
/// Records the environmental and setup conditions associated with a parameter measurement.
/// Missing optional values mean the source did not declare them; they are not inferred.
/// </summary>
public sealed class InstrumentMeasurementContext
{
    public InstrumentMeasurementContext(
        string method,
        double? temperatureCelsius = null,
        double? relativeHumidityPercent = null,
        string? setupDescription = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(method);
        if (temperatureCelsius is { } temperature && !double.IsFinite(temperature))
            throw new ArgumentOutOfRangeException(nameof(temperatureCelsius));
        if (relativeHumidityPercent is { } humidity &&
            (!double.IsFinite(humidity) || humidity < 0 || humidity > 100))
            throw new ArgumentOutOfRangeException(nameof(relativeHumidityPercent));

        Method = method;
        TemperatureCelsius = temperatureCelsius;
        RelativeHumidityPercent = relativeHumidityPercent;
        SetupDescription = string.IsNullOrWhiteSpace(setupDescription) ? null : setupDescription;
    }

    public string Method { get; }
    public double? TemperatureCelsius { get; }
    public double? RelativeHumidityPercent { get; }
    public string? SetupDescription { get; }
}

/// <summary>
/// Absolute one-standard-deviation uncertainties for declared physical parameters.
/// Values are in the corresponding SI unit and are not tolerance limits.
/// </summary>
public sealed class InstrumentParameterUncertainty
{
    public InstrumentParameterUncertainty(
        double? speakingLengthMeters = null,
        double? tensionNewtons = null,
        double? linearDensityKilogramsPerMeter = null,
        double? fundamentalDecaySeconds = null)
    {
        if (speakingLengthMeters is { } length) RequirePositiveFinite(length, nameof(speakingLengthMeters));
        if (tensionNewtons is { } tension) RequirePositiveFinite(tension, nameof(tensionNewtons));
        if (linearDensityKilogramsPerMeter is { } density) RequirePositiveFinite(density, nameof(linearDensityKilogramsPerMeter));
        if (fundamentalDecaySeconds is { } decay) RequirePositiveFinite(decay, nameof(fundamentalDecaySeconds));
        if (speakingLengthMeters is null && tensionNewtons is null &&
            linearDensityKilogramsPerMeter is null && fundamentalDecaySeconds is null)
            throw new ArgumentException("At least one parameter uncertainty must be supplied.");

        SpeakingLengthMeters = speakingLengthMeters;
        TensionNewtons = tensionNewtons;
        LinearDensityKilogramsPerMeter = linearDensityKilogramsPerMeter;
        FundamentalDecaySeconds = fundamentalDecaySeconds;
    }

    public double? SpeakingLengthMeters { get; }
    public double? TensionNewtons { get; }
    public double? LinearDensityKilogramsPerMeter { get; }
    public double? FundamentalDecaySeconds { get; }

    private static void RequirePositiveFinite(double value, string parameterName)
    {
        if (!double.IsFinite(value) || value <= 0)
            throw new ArgumentOutOfRangeException(parameterName, value,
                "Standard uncertainty must be positive and finite.");
    }
}
