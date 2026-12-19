namespace SingularitySFX.Core.Arrangement;

/// <summary>
/// One immutable mono source clip placed on a sample-aligned stereo mix timeline.
/// Gain is linear; pan is -1 (left) through 0 (centre) to +1 (right).
/// </summary>
public sealed record AudioTrackClip
{
    public AudioTrackClip(
        string id,
        SingularitySFX.Core.Synthesis.RenderedSignal source,
        int startFrame,
        double gain = 1.0,
        double pan = 0.0)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        ArgumentNullException.ThrowIfNull(source);
        if (startFrame < 0)
            throw new ArgumentOutOfRangeException(nameof(startFrame));
        if (!double.IsFinite(gain) || gain < 0 || gain > 4)
            throw new ArgumentOutOfRangeException(nameof(gain), "Gain must be finite and in [0, 4].");
        if (!double.IsFinite(pan) || pan < -1 || pan > 1)
            throw new ArgumentOutOfRangeException(nameof(pan), "Pan must be finite and in [-1, 1].");

        Id = id;
        Source = source;
        StartFrame = startFrame;
        Gain = gain;
        Pan = pan;
    }

    public string Id { get; }
    public SingularitySFX.Core.Synthesis.RenderedSignal Source { get; }
    public int StartFrame { get; }
    public double Gain { get; }
    public double Pan { get; }
    public int EndFrame => checked(StartFrame + Source.FrameCount);
}

/// <summary>
/// Immutable snapshot of a multitrack arrangement. Clips remain references to
/// immutable source signals; edits create a new arrangement rather than altering takes.
/// </summary>
public sealed class AudioArrangement
{
    public const int MaximumDurationSeconds = 60;

    private readonly AudioTrackClip[] _clips;

    public AudioArrangement(string id, int sampleRateHz, IEnumerable<AudioTrackClip> clips)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        ArgumentNullException.ThrowIfNull(clips);
        if (sampleRateHz is < 8_000 or > 192_000)
            throw new ArgumentOutOfRangeException(nameof(sampleRateHz));

        var snapshot = clips.ToArray();
        if (snapshot.Length == 0 || snapshot.Any(clip => clip is null))
            throw new ArgumentException("An arrangement requires at least one non-null clip.", nameof(clips));
        if (snapshot.Select(clip => clip.Id).Distinct(StringComparer.Ordinal).Count() != snapshot.Length)
            throw new ArgumentException("Clip IDs must be unique within an arrangement.", nameof(clips));
        if (snapshot.Any(clip => clip.Source.SampleRateHz != sampleRateHz))
            throw new ArgumentException("Every clip must use the arrangement sample rate.", nameof(clips));

        var maximumFrames = checked(sampleRateHz * MaximumDurationSeconds);
        if (snapshot.Any(clip => clip.EndFrame > maximumFrames))
            throw new ArgumentException("A clip exceeds the maximum arrangement duration.", nameof(clips));

        Id = id;
        SampleRateHz = sampleRateHz;
        _clips = snapshot;
        Clips = Array.AsReadOnly(_clips);
        FrameCount = _clips.Max(clip => clip.EndFrame);
    }

    public string Id { get; }
    public int SampleRateHz { get; }
    public int FrameCount { get; }
    public double DurationSeconds => (double)FrameCount / SampleRateHz;
    public IReadOnlyList<AudioTrackClip> Clips { get; }
}
