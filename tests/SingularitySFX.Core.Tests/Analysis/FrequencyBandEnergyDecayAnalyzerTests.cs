using SingularitySFX.Core.Acoustics;
using SingularitySFX.Core.Analysis;
using Xunit;

namespace SingularitySFX.Core.Tests.Analysis;

public sealed class FrequencyBandEnergyDecayAnalyzerTests
{
    [Fact]
    public void Analyze_ProducesBoundedMonotonicCurvesForEachRequestedBand()
    {
        var samples = new float[8_000];
        samples[0] = 1.0f;
        var response = new AcousticImpulseResponse("synthetic.banded-impulse", 8_000, samples);

        var result = FrequencyBandEnergyDecayAnalyzer.Analyze(response, new[] { 250.0, 1_000.0 });

        Assert.Equal(response.Id, result.ResponseId);
        Assert.Equal(8_000, result.SampleRateHz);
        Assert.Equal(1.0, result.BandwidthOctaves);
        Assert.Equal(2, result.Bands.Count);

        foreach (var band in result.Bands)
        {
            Assert.True(band.LowerCutoffHz < band.CenterFrequencyHz);
            Assert.True(band.CenterFrequencyHz < band.UpperCutoffHz);
            Assert.True(band.TotalEnergy > 0.0);
            Assert.Equal(response.FrameCount, band.FrameCount);
            Assert.Equal(1, band.FrameStride);
            Assert.Equal(0.0, band.Points[0].RelativeEnergyDecibels, 8);
            Assert.Equal(0, band.Points[0].FrameIndex);
            Assert.Equal(response.FrameCount - 1, band.Points[^1].FrameIndex);
            Assert.All(band.Points, point => Assert.True(double.IsFinite(point.RelativeEnergyDecibels)));

            for (var index = 1; index < band.Points.Count; index++)
                Assert.True(band.Points[index].RelativeEnergyDecibels <= band.Points[index - 1].RelativeEnergyDecibels);
        }
    }

    [Fact]
    public void Analyze_DecimatesLongCurvesWithoutLosingFrameTimeCoordinates()
    {
        var samples = new float[FrequencyBandEnergyDecayAnalyzer.MaximumPointsPerBand + 100];
        samples[0] = 1.0f;
        var response = new AcousticImpulseResponse("synthetic.long", 48_000, samples);

        var result = FrequencyBandEnergyDecayAnalyzer.Analyze(response, new[] { 1_000.0 });
        var band = Assert.Single(result.Bands);

        Assert.True(band.FrameStride > 1);
        Assert.True(band.Points.Count <= FrequencyBandEnergyDecayAnalyzer.MaximumPointsPerBand + 1);
        Assert.Equal(response.FrameCount - 1, band.Points[^1].FrameIndex);
        Assert.Equal((double)band.Points[^1].FrameIndex / response.SampleRateHz,
            band.Points[^1].TimeSeconds, 12);
    }

    [Fact]
    public void Analyze_RejectsInvalidBandDefinitionsAndOversizedResponses()
    {
        var response = new AcousticImpulseResponse("synthetic.impulse", 8_000,
            new float[] { 1.0f, 0.0f, 0.0f });

        Assert.Throws<ArgumentNullException>(() =>
            FrequencyBandEnergyDecayAnalyzer.Analyze(null!, new[] { 1_000.0 }));
        Assert.Throws<ArgumentNullException>(() =>
            FrequencyBandEnergyDecayAnalyzer.Analyze(response, null!));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            FrequencyBandEnergyDecayAnalyzer.Analyze(response, new[] { 1_000.0 }, 0.0));
        Assert.Throws<ArgumentException>(() =>
            FrequencyBandEnergyDecayAnalyzer.Analyze(response, new[] { 1_000.0, 1_000.0 }));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            FrequencyBandEnergyDecayAnalyzer.Analyze(response, new[] { 4_000.0 }));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            FrequencyBandEnergyDecayAnalyzer.Analyze(response, Enumerable.Range(1, 13).Select(value => value * 100.0)));
    }
}
