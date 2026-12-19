namespace SingularitySFX.Core.Arrangement;

/// <summary>
/// Offline equal-power stereo summing of mono clips. The mixer deliberately does not
/// clip, normalize, limit, align by waveform, resample, or apply effects.
/// </summary>
public sealed class OfflineStereoMix
{
    private readonly float[] _left;
    private readonly float[] _right;

    internal OfflineStereoMix(int sampleRateHz, float[] left, float[] right)
    {
        SampleRateHz = sampleRateHz;
        _left = left;
        _right = right;
    }

    public int SampleRateHz { get; }
    public int ChannelCount => 2;
    public int FrameCount => _left.Length;
    public double DurationSeconds => (double)FrameCount / SampleRateHz;
    public ReadOnlyMemory<float> LeftSamples => _left;
    public ReadOnlyMemory<float> RightSamples => _right;
}

/// <summary>Deterministic sample-aligned mono-clip to stereo offline mixer.</summary>
public sealed class OfflineStereoMixer
{
    public OfflineStereoMix Render(AudioArrangement arrangement)
    {
        ArgumentNullException.ThrowIfNull(arrangement);
        var left = new float[arrangement.FrameCount];
        var right = new float[arrangement.FrameCount];

        foreach (var clip in arrangement.Clips)
        {
            var angle = (clip.Pan + 1.0) * Math.PI / 4.0;
            var leftGain = clip.Gain * Math.Cos(angle);
            var rightGain = clip.Gain * Math.Sin(angle);
            var source = clip.Source.Samples.Span;

            for (var frame = 0; frame < source.Length; frame++)
            {
                var destinationFrame = clip.StartFrame + frame;
                left[destinationFrame] += (float)(source[frame] * leftGain);
                right[destinationFrame] += (float)(source[frame] * rightGain);
            }
        }

        return new OfflineStereoMix(arrangement.SampleRateHz, left, right);
    }
}
