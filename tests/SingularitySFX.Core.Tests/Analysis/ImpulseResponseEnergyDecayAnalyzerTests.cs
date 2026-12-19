using SingularitySFX.Core.Acoustics;
using SingularitySFX.Core.Analysis;
using Xunit;

namespace SingularitySFX.Core.Tests.Analysis;

public sealed class ImpulseResponseEnergyDecayAnalyzerTests
{
    [Fact]
    public void Analyze_UnitImpulseStartsAtZeroDecibelsAndHasExpectedFrameTimes()
    {
        var response = new AcousticImpulseResponse("synthetic.unit", 8_000,
            new float[] { 1.0f, 0.0f, 0.0f, 0.0f });

        var result = ImpulseResponseEnergyDecayAnalyzer.Analyze(response);

        Assert.Equal(response.Id, result.ResponseId);
        Assert.Equal(8_000, result.SampleRateHz);
        Assert.Equal(1.0, result.TotalEnergy, 12);
        Assert.Equal(4, result.FrameCount);
        Assert.Equal(0.0, result.Points[0].RelativeEnergyDecibels, 12);
        Assert.Equal(0.0, result.Points[0].TimeSeconds, 12);
        Assert.Equal(3.0 / 8_000, result.Points[3].TimeSeconds, 12);
        Assert.Equal(ImpulseResponseEnergyDecayAnalyzer.MinimumReportedDecibels,
            result.Points[1].RelativeEnergyDecibels);
    }

    [Fact]
    public void Analyze_UsesBackwardIntegratedEnergyAndIsMonotonic()
    {
        var response = new AcousticImpulseResponse("synthetic.decay", 8_000,
            new float[] { 1.0f, 0.5f, 0.25f, 0.0f });

        var result = ImpulseResponseEnergyDecayAnalyzer.Analyze(response);

        Assert.Equal(0.0, result.Points[0].RelativeEnergyDecibels, 12);
        Assert.True(result.Points[1].RelativeEnergyDecibels < result.Points[0].RelativeEnergyDecibels);
        Assert.True(result.Points[2].RelativeEnergyDecibels < result.Points[1].RelativeEnergyDecibels);
        Assert.Equal(ImpulseResponseEnergyDecayAnalyzer.MinimumReportedDecibels,
            result.Points[3].RelativeEnergyDecibels);
        Assert.All(result.Points, point => Assert.True(double.IsFinite(point.RelativeEnergyDecibels)));
    }

    [Fact]
    public void Analyze_RejectsNullAndZeroEnergyResponses()
    {
        Assert.Throws<ArgumentNullException>(() =>
            ImpulseResponseEnergyDecayAnalyzer.Analyze(null!));

        var silence = new AcousticImpulseResponse("synthetic.silence", 48_000,
            new float[] { 0.0f, 0.0f, 0.0f });

        Assert.Throws<ArgumentException>(() =>
            ImpulseResponseEnergyDecayAnalyzer.Analyze(silence));
    }
}
