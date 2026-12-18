namespace SingularitySFX.Core.Synthesis;

/// <summary>
/// A normalized, instrument-specific control change at an exact sample-frame offset.
/// Values and units are defined by the named control contract; raw controller or body-tracking
/// coordinates must be calibrated and mapped before they enter this stream.
/// </summary>
public sealed class PerformanceControlEvent
{
    public PerformanceControlEvent(long frameOffset, long sequence, string controlId, double value, string unit)
    {
        if (frameOffset < 0)
            throw new ArgumentOutOfRangeException(nameof(frameOffset));
        if (sequence < 0)
            throw new ArgumentOutOfRangeException(nameof(sequence));
        if (string.IsNullOrWhiteSpace(controlId))
            throw new ArgumentException("A control identity is required.", nameof(controlId));
        if (!double.IsFinite(value))
            throw new ArgumentOutOfRangeException(nameof(value), "Control values must be finite.");
        if (string.IsNullOrWhiteSpace(unit))
            throw new ArgumentException("A declared unit is required; use '1' for dimensionless controls.", nameof(unit));

        FrameOffset = frameOffset;
        Sequence = sequence;
        ControlId = controlId;
        Value = value;
        Unit = unit;
    }

    public long FrameOffset { get; }
    public long Sequence { get; }
    public string ControlId { get; }
    public double Value { get; }
    public string Unit { get; }
}

/// <summary>
/// Immutable, versioned normalized control events for one instrument revision.
/// The stream uses sample-frame time, not wall-clock time or device timestamps.
/// It carries musical/instrument semantics, never raw MyVR, camera, hand, foot, or controller data.
/// </summary>
public sealed class PerformanceControlStream
{
    private readonly IReadOnlyList<PerformanceControlEvent> _events;

    public PerformanceControlStream(
        int schemaVersion,
        int sampleRateHz,
        long frameCount,
        string instrumentId,
        string instrumentRevision,
        IEnumerable<PerformanceControlEvent> events)
    {
        if (schemaVersion <= 0)
            throw new ArgumentOutOfRangeException(nameof(schemaVersion));
        if (sampleRateHz is < SineToneRenderer.MinimumSampleRateHz or > SineToneRenderer.MaximumSampleRateHz)
            throw new ArgumentOutOfRangeException(nameof(sampleRateHz));
        if (frameCount <= 0 || frameCount > (long)sampleRateHz * SineToneRenderer.MaximumDurationSeconds)
            throw new ArgumentOutOfRangeException(nameof(frameCount));
        if (string.IsNullOrWhiteSpace(instrumentId))
            throw new ArgumentException("An instrument identity is required.", nameof(instrumentId));
        if (string.IsNullOrWhiteSpace(instrumentRevision))
            throw new ArgumentException("An instrument revision is required.", nameof(instrumentRevision));
        ArgumentNullException.ThrowIfNull(events);

        var snapshot = events.ToArray();
        long previousFrame = -1;
        long previousSequence = -1;
        foreach (var item in snapshot)
        {
            ArgumentNullException.ThrowIfNull(item);
            if (item.FrameOffset >= frameCount)
                throw new ArgumentOutOfRangeException(nameof(events), "Every event must fall inside the stream frame range.");
            if (item.FrameOffset < previousFrame)
                throw new ArgumentException("Events must be ordered by nondecreasing frame offset.", nameof(events));
            if (item.Sequence <= previousSequence)
                throw new ArgumentException("Event sequence values must be strictly increasing to make ordering deterministic.", nameof(events));
            previousFrame = item.FrameOffset;
            previousSequence = item.Sequence;
        }

        SchemaVersion = schemaVersion;
        SampleRateHz = sampleRateHz;
        FrameCount = frameCount;
        InstrumentId = instrumentId;
        InstrumentRevision = instrumentRevision;
        _events = Array.AsReadOnly(snapshot);
    }

    public int SchemaVersion { get; }
    public int SampleRateHz { get; }
    public long FrameCount { get; }
    public string InstrumentId { get; }
    public string InstrumentRevision { get; }
    public IReadOnlyList<PerformanceControlEvent> Events => _events;
}
