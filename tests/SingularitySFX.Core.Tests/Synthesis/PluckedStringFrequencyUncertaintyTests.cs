using SingularitySFX.Core.Synthesis;
using Xunit;

namespace SingularitySFX.Core.Tests.Synthesis;

public sealed class PluckedStringFrequencyUncertaintyTests
{
    [Fact]
    public void EstimateStandardUncertaintyHz_PropagatesIndependentParameterUncertainties()
    {
        const double length = 0.65;
        const double tension = 70;
        const double density = 0.0005;
        const double lengthUncertainty = 0.00065;
        const double tensionUncertainty = 0.7;
        const double densityUncertainty = 0.000005;
        var definition = new PluckedStringInstrumentDefinition(
            "string.a", "rev-1", length, tension, density, 2, 0.25, 0.002,
            parameterUncertainty: new InstrumentParameterUncertainty(
                lengthUncertainty, tensionUncertainty, densityUncertainty));

        var actual = PluckedStringFrequencyUncertainty.EstimateStandardUncertaintyHz(definition);

        var fundamental = Math.Sqrt(tension / density) / (2 * length);
        var expected = fundamental * Math.Sqrt(
            Math.Pow(lengthUncertainty / length, 2) +
            0.25 * Math.Pow(tensionUncertainty / tension, 2) +
            0.25 * Math.Pow(densityUncertainty / density, 2));
        Assert.NotNull(actual);
        Assert.Equal(expected, actual.Value, 10);
    }

    [Fact]
    public void EstimateStandardUncertaintyHz_ReturnsNullWhenAnyRequiredUncertaintyIsMissing()
    {
        var definition = new PluckedStringInstrumentDefinition(
            "string.a", "rev-1", 0.65, 70, 0.0005, 2, 0.25, 0.002,
            parameterUncertainty: new InstrumentParameterUncertainty(
                speakingLengthMeters: 0.0001, tensionNewtons: 0.5));

        Assert.Null(PluckedStringFrequencyUncertainty.EstimateStandardUncertaintyHz(definition));
    }

    [Fact]
    public void EstimateStandardUncertaintyHz_RejectsNullDefinition()
    {
        Assert.Throws<ArgumentNullException>(() =>
            PluckedStringFrequencyUncertainty.EstimateStandardUncertaintyHz(null!));
    }
    [Fact]
    public void EstimateModeStandardUncertaintyHz_ScalesWithIdealStringModeNumber()
    {
        var definition = new PluckedStringInstrumentDefinition(
            "string.a", "rev-1", 0.65, 70, 0.0005, 2, 0.25, 0.002,
            parameterUncertainty: new InstrumentParameterUncertainty(
                speakingLengthMeters: 0.0001, tensionNewtons: 0.5,
                linearDensityKilogramsPerMeter: 0.000001));

        var fundamental = PluckedStringFrequencyUncertainty.EstimateStandardUncertaintyHz(definition);
        var thirdMode = PluckedStringFrequencyUncertainty.EstimateModeStandardUncertaintyHz(definition, 3);

        Assert.NotNull(fundamental);
        Assert.Equal(3 * fundamental.Value, thirdMode);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void EstimateModeStandardUncertaintyHz_RejectsNonPositiveModeNumbers(int modeNumber)
    {
        var definition = new PluckedStringInstrumentDefinition(
            "string.a", "rev-1", 0.65, 70, 0.0005, 2, 0.25, 0.002);

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            PluckedStringFrequencyUncertainty.EstimateModeStandardUncertaintyHz(definition, modeNumber));
    }
}
