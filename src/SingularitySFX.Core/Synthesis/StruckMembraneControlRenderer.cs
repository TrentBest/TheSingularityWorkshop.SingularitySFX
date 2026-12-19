namespace SingularitySFX.Core.Synthesis;

/// <summary>
/// Maps normalized, sample-frame-aligned performance controls to an offline circular
/// membrane response. Device capture and raw gesture interpretation remain host-owned.
/// </summary>
/// <remarks>
/// Controls: <c>membrane.strike.position</c> (unit 1, radius fraction [0,1]),
/// <c>membrane.strike.angle</c> (unit rad), <c>membrane.strike.amplitude</c>
/// (unit 1, [0,1]), and <c>membrane.strike.trigger</c> (unit 1, exactly 0 or 1).
/// Values persist until changed. Trigger 1 creates a strike; 0 is a no-op.
/// </remarks>
public sealed class StruckMembraneControlRenderer
{
    public const string PositionControlId = "membrane.strike.position";
    public const string AngleControlId = "membrane.strike.angle";
    public const string AmplitudeControlId = "membrane.strike.amplitude";
    public const string TriggerControlId = "membrane.strike.trigger";

    private readonly StruckMembraneRenderer _renderer;

    public StruckMembraneControlRenderer(StruckMembraneRenderer? renderer = null) =>
        _renderer = renderer ?? new StruckMembraneRenderer();

    public RenderedSignal Render(PerformanceControlStream stream, StruckMembraneInstrumentDefinition instrument)
    {
        ArgumentNullException.ThrowIfNull(stream);
        ArgumentNullException.ThrowIfNull(instrument);
        if (!string.Equals(stream.InstrumentId, instrument.InstrumentId, StringComparison.Ordinal))
            throw new ArgumentException("The control stream instrument identity does not match the supplied definition.", nameof(stream));
        if (!string.Equals(stream.InstrumentRevision, instrument.Revision, StringComparison.Ordinal))
            throw new ArgumentException("The control stream instrument revision does not match the supplied definition.", nameof(stream));

        var position = instrument.DefaultRadialStrikePosition;
        var angle = instrument.DefaultStrikeAngleRadians;
        var amplitude = instrument.DefaultAmplitude;
        var hits = new List<StruckMembraneHit>();
        foreach (var item in stream.Events)
        {
            switch (item.ControlId)
            {
                case PositionControlId:
                    RequireUnit(item, "1");
                    if (item.Value < 0 || item.Value > 1)
                        throw new ArgumentOutOfRangeException(nameof(stream), item.Value, "Radial strike position must be within [0, 1].");
                    position = item.Value;
                    break;
                case AngleControlId:
                    RequireUnit(item, "rad");
                    angle = item.Value;
                    break;
                case AmplitudeControlId:
                    RequireUnit(item, "1");
                    if (item.Value < 0 || item.Value > 1)
                        throw new ArgumentOutOfRangeException(nameof(stream), item.Value, "Strike amplitude must be within [0, 1].");
                    amplitude = item.Value;
                    break;
                case TriggerControlId:
                    RequireUnit(item, "1");
                    if (item.Value is not (0 or 1))
                        throw new ArgumentOutOfRangeException(nameof(stream), item.Value, "Strike trigger must be exactly 0 or 1.");
                    if (item.Value == 1)
                        hits.Add(new StruckMembraneHit(item.FrameOffset, position, angle, amplitude));
                    break;
                default:
                    throw new ArgumentException($"Unsupported membrane control '{item.ControlId}'.", nameof(stream));
            }
        }

        var frameCount = checked((int)stream.FrameCount);
        if (hits.Count == 0)
            return new RenderedSignal(stream.SampleRateHz, new float[frameCount]);

        var durationSeconds = stream.FrameCount / (double)stream.SampleRateHz;
        var performance = instrument.CreatePerformance(stream.SampleRateHz, durationSeconds, hits);
        return _renderer.Render(performance);
    }

    private static void RequireUnit(PerformanceControlEvent item, string expected)
    {
        if (!string.Equals(item.Unit, expected, StringComparison.Ordinal))
            throw new ArgumentException($"Control '{item.ControlId}' requires unit '{expected}', but received '{item.Unit}'.", nameof(item));
    }
}
