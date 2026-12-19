namespace SingularitySFX.Core.Synthesis;

/// <summary>
/// Consumes normalized pluck controls and renders a deterministic sequence of
/// ideal-string plucks into one mono relative-displacement signal.
/// </summary>
/// <remarks>
/// Supported controls are <c>pluck.position</c> (unit <c>1</c>, fraction in (0,1)),
/// <c>pluck.displacement</c> (unit <c>m</c>, positive), <c>pluck.amplitude</c>
/// (unit <c>1</c>, [0,1]), and <c>pluck.trigger</c> (unit <c>1</c>, exactly 0 or 1).
/// Control values persist until changed. A trigger value of 1 excites the string;
/// 0 is an explicit no-op/release of the trigger state. Events at one frame are
/// applied in sequence order, so controls must precede a trigger at that frame.
/// </remarks>
public sealed class PluckedStringControlRenderer
{
    public const string PositionControlId = "pluck.position";
    public const string DisplacementControlId = "pluck.displacement";
    public const string AmplitudeControlId = "pluck.amplitude";
    public const string TriggerControlId = "pluck.trigger";

    private readonly PluckedStringRenderer _renderer;

    public PluckedStringControlRenderer(PluckedStringRenderer? renderer = null)
    {
        _renderer = renderer ?? new PluckedStringRenderer();
    }

    /// <summary>
    /// Renders a stream against a versioned instrument definition, requiring an exact
    /// instrument identity and revision match before any events are consumed.
    /// </summary>
    public RenderedSignal Render(PerformanceControlStream stream, PluckedStringInstrumentDefinition instrument)
    {
        ArgumentNullException.ThrowIfNull(stream);
        ArgumentNullException.ThrowIfNull(instrument);
        if (!string.Equals(stream.InstrumentId, instrument.InstrumentId, StringComparison.Ordinal))
            throw new ArgumentException("The control stream instrument identity does not match the supplied definition.", nameof(stream));
        if (!string.Equals(stream.InstrumentRevision, instrument.Revision, StringComparison.Ordinal))
            throw new ArgumentException("The control stream instrument revision does not match the supplied definition.", nameof(stream));

        var durationSeconds = stream.FrameCount / (double)stream.SampleRateHz;
        var performance = instrument.CreatePerformance(stream.SampleRateHz, durationSeconds);
        return Render(stream, performance);
    }

    /// <summary>
    /// Renders all trigger events in <paramref name="stream"/> using the physical
    /// string parameters in <paramref name="instrument"/>. The instrument's initial
    /// pluck controls seed the stream state; stream events override them.
    /// </summary>
    public RenderedSignal Render(PerformanceControlStream stream, PluckedStringPerformance instrument)
    {
        ArgumentNullException.ThrowIfNull(stream);
        ArgumentNullException.ThrowIfNull(instrument);

        if (stream.SampleRateHz != instrument.SampleRateHz)
            throw new ArgumentException("The stream and instrument must use the same sample rate.", nameof(stream));

        var position = instrument.PluckPositionFraction;
        var displacement = instrument.DisplacementMeters;
        var amplitude = instrument.Amplitude;
        var output = new float[checked((int)stream.FrameCount)];

        foreach (var item in stream.Events)
        {
            switch (item.ControlId)
            {
                case PositionControlId:
                    RequireUnit(item, "1");
                    if (item.Value <= 0 || item.Value >= 1)
                        throw new ArgumentOutOfRangeException(nameof(stream), item.Value, "Pluck position must be strictly inside (0, 1).");
                    position = item.Value;
                    break;

                case DisplacementControlId:
                    RequireUnit(item, "m");
                    if (item.Value <= 0)
                        throw new ArgumentOutOfRangeException(nameof(stream), item.Value, "Pluck displacement must be positive.");
                    displacement = item.Value;
                    break;

                case AmplitudeControlId:
                    RequireUnit(item, "1");
                    if (item.Value < 0 || item.Value > 1)
                        throw new ArgumentOutOfRangeException(nameof(stream), item.Value, "Pluck amplitude must be within [0, 1].");
                    amplitude = item.Value;
                    break;

                case TriggerControlId:
                    RequireUnit(item, "1");
                    if (item.Value is not (0 or 1))
                        throw new ArgumentOutOfRangeException(nameof(stream), item.Value, "Pluck trigger must be exactly 0 or 1.");
                    if (item.Value == 1)
                        AddPluck(output, item.FrameOffset, stream.SampleRateHz, instrument, position, displacement, amplitude);
                    break;

                default:
                    throw new ArgumentException($"Unsupported plucked-string control '{item.ControlId}'.", nameof(stream));
            }
        }

        return new RenderedSignal(stream.SampleRateHz, output);
    }

    private void AddPluck(
        float[] destination,
        long frameOffset,
        int sampleRateHz,
        PluckedStringPerformance instrument,
        double position,
        double displacement,
        double amplitude)
    {
        var remainingFrames = destination.Length - checked((int)frameOffset);
        if (remainingFrames <= 0)
            return;

        var performance = new PluckedStringPerformance(
            sampleRateHz,
            remainingFrames / (double)sampleRateHz,
            instrument.SpeakingLengthMeters,
            instrument.TensionNewtons,
            instrument.LinearDensityKilogramsPerMeter,
            position,
            displacement,
            instrument.FundamentalDecaySeconds,
            amplitude);

        var pluck = _renderer.Render(performance);
        var samples = pluck.Samples.Span;
        var start = checked((int)frameOffset);
        for (var i = 0; i < samples.Length; i++)
            destination[start + i] += samples[i];
    }

    private static void RequireUnit(PerformanceControlEvent item, string expected)
    {
        if (!string.Equals(item.Unit, expected, StringComparison.Ordinal))
            throw new ArgumentException(
                $"Control '{item.ControlId}' requires unit '{expected}', but received '{item.Unit}'.",
                nameof(item));
    }
}
