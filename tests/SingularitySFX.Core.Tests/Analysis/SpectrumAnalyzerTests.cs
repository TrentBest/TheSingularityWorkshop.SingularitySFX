using SingularitySFX.Core.Analysis;
using SingularitySFX.Core.Synthesis;
using Xunit;

namespace SingularitySFX.Core.Tests.Analysis;

public sealed class SpectrumAnalyzerTests
{
    [Fact]
    public void Analyze_ReportsBinCenteredToneWithWindowCorrectedPeakAmplitude()
    {
        const int sampleRate = 48_000;
        const int frameCount = 1_024;
        const double frequency = 750;
        const double amplitude = 0.6;
        var signal = new SineToneRenderer().Render(
            new SineToneRequest(sampleRate, frequency, (double)frameCount / sampleRate, amplitude));

        var result = SpectrumAnalyzer.Analyze(signal);
        var peak = result.Bins.Single(bin => bin.BinIndex == 16);

        Assert.Equal(frameCount, result.FrameCount);
        Assert.Equal(frameCount, result.TransformSize);
        Assert.Equal(sampleRate, result.SampleRateHz);
        Assert.Equal((double)sampleRate / frameCount, result.FrequencyResolutionHz, 12);
        Assert.Equal(frequency, peak.FrequencyHz, 12);
        Assert.Equal(amplitude, peak.PeakAmplitude, 3);
        Assert.Equal((frameCount / 2) + 1, result.Bins.Count);
        Assert.Equal(0, result.Bins[0].BinIndex);
        Assert.Equal(sampleRate / 2.0, result.Bins[^1].FrequencyHz, 12);
    }

    [Fact]
    public void Analyze_ZeroPadsToExplicitPowerOfTwoAndRetainsSourceFrameCount()
    {
        const int sampleRate = 48_000;
        const int frameCount = 1_025;
        var signal = new SineToneRenderer().Render(
            new SineToneRequest(sampleRate, 440, (double)frameCount / sampleRate));

        var result = SpectrumAnalyzer.Analyze(signal, 2_048);

        Assert.Equal(frameCount, result.FrameCount);
        Assert.Equal(2_048, result.TransformSize);
        Assert.Equal(2_048, result.Bins.Count * 2 - 2);
        Assert.Equal((double)sampleRate / 2_048, result.FrequencyResolutionHz, 12);
    }

    [Fact]
    public void Analyze_RejectsInvalidTransformSizesAndSignalsTooShortForHannWindow()
    {
        var renderer = new SineToneRenderer();
        var signal = renderer.Render(new SineToneRequest(48_000, 440, 1_024.0 / 48_000));
        var shortSignal = renderer.Render(new SineToneRequest(48_000, 440, 2.0 / 48_000));

        Assert.Throws<ArgumentOutOfRangeException>(() => SpectrumAnalyzer.Analyze(signal, 1_024 - 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => SpectrumAnalyzer.Analyze(signal, 1_500));
        Assert.Throws<ArgumentOutOfRangeException>(() => SpectrumAnalyzer.Analyze(signal, SpectrumAnalyzer.MaximumTransformSize * 2));
        Assert.Throws<ArgumentException>(() => SpectrumAnalyzer.Analyze(shortSignal));
        Assert.Throws<ArgumentNullException>(() => SpectrumAnalyzer.Analyze(null!));
    }
}
