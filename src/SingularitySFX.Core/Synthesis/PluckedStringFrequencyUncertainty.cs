namespace SingularitySFX.Core.Synthesis;

/// <summary>
/// First-order uncertainty propagation for the ideal-string fundamental frequency.
/// Assumes independent input parameters and small uncertainties; it is not a solver-error
/// estimate, a confidence interval, or an acoustic calibration result.
/// </summary>
public static class PluckedStringFrequencyUncertainty
{
    /// <summary>
    /// Estimates the one-standard-deviation uncertainty of the ideal-string fundamental
    /// frequency. Returns null unless length, tension, and linear-density uncertainties
    /// are all declared on the instrument definition.
    /// </summary>
    public static double? EstimateStandardUncertaintyHz(
        PluckedStringInstrumentDefinition definition)
    {
        ArgumentNullException.ThrowIfNull(definition);

        var uncertainty = definition.ParameterUncertainty;
        if (uncertainty?.SpeakingLengthMeters is not { } lengthUncertainty ||
            uncertainty.TensionNewtons is not { } tensionUncertainty ||
            uncertainty.LinearDensityKilogramsPerMeter is not { } densityUncertainty)
            return null;

        var length = definition.SpeakingLengthMeters;
        var tension = definition.TensionNewtons;
        var density = definition.LinearDensityKilogramsPerMeter;
        var fundamentalHz = Math.Sqrt(tension / density) / (2 * length);

        var relativeLength = lengthUncertainty / length;
        var relativeTension = tensionUncertainty / tension;
        var relativeDensity = densityUncertainty / density;
        var relativeFrequencyUncertainty = Math.Sqrt(
            relativeLength * relativeLength +
            0.25 * relativeTension * relativeTension +
            0.25 * relativeDensity * relativeDensity);

        var result = fundamentalHz * relativeFrequencyUncertainty;
        if (!double.IsFinite(result))
            throw new InvalidOperationException("The propagated frequency uncertainty is not finite.");

        return result;
    }

    /// <summary>
    /// Estimates the one-standard-deviation uncertainty of an ideal-string mode frequency.
    /// For this model, mode n is exactly n times the fundamental, so its propagated
    /// standard uncertainty scales by the same positive integer. Returns null when the
    /// required fundamental-frequency parameter uncertainties are incomplete.
    /// </summary>
    public static double? EstimateModeStandardUncertaintyHz(
        PluckedStringInstrumentDefinition definition,
        int modeNumber)
    {
        ArgumentNullException.ThrowIfNull(definition);
        if (modeNumber <= 0)
            throw new ArgumentOutOfRangeException(nameof(modeNumber), modeNumber,
                "Mode number must be a positive integer.");

        var fundamentalUncertainty = EstimateStandardUncertaintyHz(definition);
        return fundamentalUncertainty is { } value ? modeNumber * value : null;
    }

}
