using SingularitySFX.Core.Acoustics;
using SingularitySFX.Core.Synthesis;
using Xunit;

namespace SingularitySFX.Core.Tests.Acoustics;

public sealed class MultiReceiverConvolutionRendererTests
{
    private readonly MultiReceiverConvolutionRenderer _renderer = new();

    private static RenderedSignal Source() =>
        new SineToneRenderer().Render(new SineToneRequest(
            SampleRateHz: 32_000,
            FrequencyHz: 8_000,
            DurationSeconds: 4.0 / 32_000,
            Amplitude: 1.0,
            PhaseRadians: Math.PI / 2.0));

    private static AcousticPropagationRequest PropagationRequest()
    {
        var frame = new AcousticCoordinateFrame("stage-v1", "metre", "+Y", "right");
        var provenance = new AcousticDataProvenance(
            "Synthetic test fixture", "1", "CC0-1.0", "Generated in tests", true, true);
        var venue = new AcousticVenueProfile(
            "venue.test", 1, "Test Room", AcousticFidelity.Illustrative, frame, provenance);
        var rig = new AcousticMicrophoneRig("rig.test",
        [
            new AcousticMicrophone("mic.left", "Test omni", "omnidirectional",
                new AcousticPosition(-1, 1, 0), new AcousticPosition(0, 0, 1), 0),
            new AcousticMicrophone("mic.right", "Test omni", "omnidirectional",
                new AcousticPosition(1, 1, 0), new AcousticPosition(0, 0, 1), 1)
        ]);
        return new AcousticPropagationRequest(
            "source.test", new AcousticPosition(0, 1, 0), 80, 1, venue, rig);
    }

    [Fact]
    public void Render_WithPropagationRequestRequiresExactReceiverIdentityAndChannelCoverage()
    {
        var request = PropagationRequest();
        var response = new AcousticImpulseResponse("synthetic.unit", 32_000, new float[] { 1.0f });
        var result = _renderer.Render(request, Source(),
        [
            new AcousticReceiverResponse("mic.right", 1, response),
            new AcousticReceiverResponse("mic.left", 0, response)
        ]);

        Assert.Equal(new[] { "mic.left", "mic.right" },
            result.Channels.Select(channel => channel.MicrophoneId));
        Assert.Equal(new[] { 0, 1 }, result.Channels.Select(channel => channel.ChannelIndex));
    }

    [Fact]
    public void Render_WithPropagationRequestRejectsMissingUnexpectedOrMisroutedResponses()
    {
        var request = PropagationRequest();
        var response = new AcousticImpulseResponse("synthetic.unit", 32_000, new float[] { 1.0f });

        Assert.Throws<ArgumentException>(() => _renderer.Render(request, Source(),
        [
            new AcousticReceiverResponse("mic.left", 0, response)
        ]));
        Assert.Throws<ArgumentException>(() => _renderer.Render(request, Source(),
        [
            new AcousticReceiverResponse("mic.left", 0, response),
            new AcousticReceiverResponse("mic.unknown", 1, response)
        ]));
        Assert.Throws<ArgumentException>(() => _renderer.Render(request, Source(),
        [
            new AcousticReceiverResponse("mic.left", 1, response),
            new AcousticReceiverResponse("mic.right", 0, response)
        ]));
    }

    [Fact]
    public void Render_ProducesIndependentReceiverChannelsInChannelOrder()
    {
        var source = Source();
        var result = _renderer.Render(source, new[]
        {
            new AcousticReceiverResponse("right", 1,
                new AcousticImpulseResponse("synthetic.right", 32_000, new float[] { 0.5f })),
            new AcousticReceiverResponse("left", 0,
                new AcousticImpulseResponse("synthetic.left", 32_000, new float[] { 1.0f }))
        });

        Assert.Equal(2, result.ChannelCount);
        Assert.Equal(new[] { "left", "right" }, result.Channels.Select(channel => channel.MicrophoneId));
        Assert.Equal(new[] { 0, 1 }, result.Channels.Select(channel => channel.ChannelIndex));
        Assert.Equal(source.Samples.ToArray(), result.Channels[0].Signal.Samples.ToArray());
        Assert.Equal(source.Samples.ToArray().Select(sample => sample * 0.5f),
            result.Channels[1].Signal.Samples.ToArray());
    }

    [Fact]
    public void Render_PreservesPerReceiverDelayAndTailAlignment()
    {
        var source = Source();
        var result = _renderer.Render(source, new[]
        {
            new AcousticReceiverResponse("near", 0,
                new AcousticImpulseResponse("synthetic.near", 32_000, new float[] { 1.0f })),
            new AcousticReceiverResponse("far", 1,
                new AcousticImpulseResponse("synthetic.far", 32_000, new float[] { 0.0f, 0.5f, 0.25f }))
        });

        Assert.Equal(source.FrameCount + 2, result.FrameCount);
        Assert.Equal(0.0f, result.Channels[1].Signal.Samples.Span[0]);
        Assert.Equal(result.FrameCount, result.Channels[0].Signal.FrameCount);
        Assert.Equal(result.FrameCount, result.Channels[1].Signal.FrameCount);
    }

    [Fact]
    public void Render_IsRepeatableForIdenticalSourceAndReceiverResponses()
    {
        var source = Source();
        var receivers = new[]
        {
            new AcousticReceiverResponse("left", 0,
                new AcousticImpulseResponse("synthetic.left", 32_000, new float[] { 1.0f, 0.25f, 0.1f })),
            new AcousticReceiverResponse("right", 1,
                new AcousticImpulseResponse("synthetic.right", 32_000, new float[] { 0.5f, 0.0f, 0.2f, 0.1f }))
        };

        var first = _renderer.Render(source, receivers);
        var second = _renderer.Render(source, receivers);

        Assert.Equal(first.FrameCount, second.FrameCount);
        for (var channel = 0; channel < first.ChannelCount; channel++)
            Assert.Equal(first.Channels[channel].Signal.Samples.ToArray(),
                second.Channels[channel].Signal.Samples.ToArray());
    }

    [Fact]
    public void Render_RejectsDuplicateMicrophoneAndChannelIdentity()
    {
        var response = new AcousticImpulseResponse("synthetic.unit", 32_000, new float[] { 1.0f });
        Assert.Throws<ArgumentException>(() => _renderer.Render(Source(), new[]
        {
            new AcousticReceiverResponse("mic", 0, response),
            new AcousticReceiverResponse("mic", 1, response)
        }));
        Assert.Throws<ArgumentException>(() => _renderer.Render(Source(), new[]
        {
            new AcousticReceiverResponse("left", 0, response),
            new AcousticReceiverResponse("right", 0, response)
        }));
    }

    [Fact]
    public void Render_RejectsMismatchedReceiverSampleRate()
    {
        var response = new AcousticImpulseResponse("synthetic.rate", 44_100, new float[] { 1.0f });
        Assert.Throws<ArgumentException>(() => _renderer.Render(Source(),
            new[] { new AcousticReceiverResponse("mic", 0, response) }));
    }

    [Fact]
    public void Render_RequiresAtLeastOneReceiver()
    {
        Assert.Throws<ArgumentException>(() => _renderer.Render(Source(), Array.Empty<AcousticReceiverResponse>()));
    }
}
