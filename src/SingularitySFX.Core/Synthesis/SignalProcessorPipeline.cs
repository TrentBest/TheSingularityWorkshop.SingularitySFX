namespace SingularitySFX.Core.Synthesis;

/// <summary>
/// A named, ordered offline transformation. The delegate must be deterministic for a
/// given input and must not mutate the input signal.
/// </summary>
public sealed record SignalProcessorStage(string Id, Func<RenderedSignal, RenderedSignal> Transform);

/// <summary>
/// Identifies a failure while applying a named stage in an offline signal pipeline.
/// </summary>
public sealed class SignalProcessorStageException : InvalidOperationException
{
    public SignalProcessorStageException(string stageId, Exception innerException)
        : base($"Signal processing failed at stage '{stageId}'.", innerException)
    {
        StageId = stageId;
    }

    public string StageId { get; }
}

/// <summary>
/// Applies a fixed, immutable sequence of named offline transformations. The pipeline
/// preserves sample rate, channel count, and frame count at every boundary. It does not
/// own scheduling, streaming, device I/O, encoding, or persistence.
/// </summary>
public sealed class SignalProcessorPipeline
{
    private readonly SignalProcessorStage[] _stages;
    private readonly IReadOnlyList<string> _stageIds;

    public SignalProcessorPipeline(IEnumerable<SignalProcessorStage> stages)
    {
        ArgumentNullException.ThrowIfNull(stages);

        _stages = stages.ToArray();
        if (_stages.Length == 0)
        {
            throw new ArgumentException("A signal pipeline must contain at least one stage.", nameof(stages));
        }

        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (var stage in _stages)
        {
            if (stage is null)
            {
                throw new ArgumentException("Pipeline stages cannot contain null entries.", nameof(stages));
            }

            if (string.IsNullOrWhiteSpace(stage.Id) ||
                stage.Id.Length > 100 ||
                stage.Id.Any(char.IsControl))
            {
                throw new ArgumentException("Each stage requires a non-empty ID of at most 100 printable characters.", nameof(stages));
            }

            if (!ids.Add(stage.Id))
            {
                throw new ArgumentException($"Duplicate pipeline stage ID '{stage.Id}'.", nameof(stages));
            }

            ArgumentNullException.ThrowIfNull(stage.Transform);
        }

        _stageIds = Array.AsReadOnly(_stages.Select(stage => stage.Id).ToArray());
    }

    /// <summary>Ordered stage identities, copied and exposed read-only.</summary>
    public IReadOnlyList<string> StageIds => _stageIds;

    /// <summary>Applies each stage in declaration order to an offline signal.</summary>
    public RenderedSignal Apply(RenderedSignal signal)
    {
        ArgumentNullException.ThrowIfNull(signal);

        var current = signal;
        foreach (var stage in _stages)
        {
            RenderedSignal next;
            try
            {
                next = stage.Transform(current)
                    ?? throw new InvalidOperationException("A pipeline stage returned a null signal.");

                if (next.SampleRateHz != signal.SampleRateHz ||
                    next.ChannelCount != signal.ChannelCount ||
                    next.FrameCount != signal.FrameCount)
                {
                    throw new InvalidOperationException(
                        "A pipeline stage changed sample rate, channel count, or frame count.");
                }
            }
            catch (Exception exception) when (exception is not SignalProcessorStageException)
            {
                throw new SignalProcessorStageException(stage.Id, exception);
            }

            current = next;
        }

        return current;
    }
}
