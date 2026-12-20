using SingularitySFX.Core.Acoustics;
using SingularitySFX.Core.Synthesis;
using Xunit;

namespace SingularitySFX.Core.Tests.Acoustics;

public sealed class SparsePropagationKernelFactoryTests
{
    private static AcousticPropagationRequest Request(
        AcousticPosition sourcePosition = default)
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
        if (sourcePosition == default)
            sourcePosition = new AcousticPosition(0, 1, 0);
        return new AcousticPropagationRequest(
            "source.test", sourcePosition, 80, 1, venue, rig);
    }

    private static AcousticPropagationEvidence Evidence(AcousticPropagationRequest request) =>
        new(request,
            "Physics.FirstOrderRoomImpulseResponse",
            "1",
            "room.geometry.r1",
        [
            new AcousticPropagationChannelEvidence("mic.left", 0, request.SourceId,
                "mic.left", "room.test", 343d,
                [
                    new AcousticPropagationTapEvidence("direct", 1d, 0.5d / 32_000d, 0.8d),
                    new AcousticPropagationTapEvidence("wall", 2d, 1.25d / 32_000d, 0.4d)
                ]),
            new AcousticPropagationChannelEvidence("mic.right", 1, request.SourceId,
                "mic.right", "room.test", 343d,
                [
                    new AcousticPropagationTapEvidence("direct", 1d, 1d / 32_000d, 0.5d)
                ])
        ]);

    private static RenderedSignal Source() =>
        new SineToneRenderer().Render(new SineToneRequest(
            SampleRateHz: 32_000,
            FrequencyHz: 8_000,
            DurationSeconds: 4.0 / 32_000,
            Amplitude: 1.0,
            PhaseRadians: Math.PI / 2.0));

    [Fact]
    public void CreateReceiverResponses_UsesLinearTwoSampleFractionalDelayInterpolation()
    {
        var request = Request();
        var responses = SparsePropagationKernelFactory.CreateReceiverResponses(
            Evidence(request), 32_000);

        Assert.Equal(new[] { "mic.left", "mic.right" },
            responses.Select(response => response.MicrophoneId));
        Assert.Equal(new[] { 0, 1 }, responses.Select(response => response.ChannelIndex));
        Assert.Equal(new[] { 0.4f, 0.7f, 0.1f },
            responses[0].Response.Samples.ToArray());
        Assert.Equal(new[] { 0.0f, 0.5f }, responses[1].Response.Samples.ToArray());
    }

    [Fact]
    public void Render_AppliesEvidenceKernelsAndPreservesReceiverIdentity()
    {
        var request = Request();
        var evidence = Evidence(request);
        var source = Source();
        var rendered = new MultiReceiverConvolutionRenderer().Render(request, source, evidence);

        Assert.Equal(new[] { "mic.left", "mic.right" },
            rendered.Channels.Select(channel => channel.MicrophoneId));
        Assert.Equal(new[] { 0, 1 },
            rendered.Channels.Select(channel => channel.ChannelIndex));
        Assert.Equal(source.FrameCount + 2, rendered.FrameCount);
    }

    [Fact]
    public void Render_RejectsEvidenceFromDifferentSourcePlacement()
    {
        var request = Request();
        var otherPlacement = Request(new AcousticPosition(0.25, 1, 0));
        var source = Source();

        Assert.Throws<ArgumentException>(() =>
            new MultiReceiverConvolutionRenderer().Render(
                request, source, Evidence(otherPlacement)));
    }

    [Fact]
    public void Evidence_RejectsNullSparseTapEntries()
    {
        var request = Request();
        var channels = new[]
        {
            new AcousticPropagationChannelEvidence("mic.left", 0, request.SourceId,
                "mic.left", "room.test", 343d, [null!]),
            new AcousticPropagationChannelEvidence("mic.right", 1, request.SourceId,
                "mic.right", "room.test", 343d,
                [new AcousticPropagationTapEvidence("direct", 1d, 0d, 0.5d)])
        };

        Assert.Throws<ArgumentException>(() => new AcousticPropagationEvidence(
            request, "Physics.FirstOrderRoomImpulseResponse", "1", "room.geometry.r1", channels));
    }

    [Fact]
    public void CreateReceiverResponses_RejectsDelayBeyondTenSecondKernelLimit()
    {
        var request = Request();
        var invalid = new AcousticPropagationEvidence(request,
            "Physics.FirstOrderRoomImpulseResponse", "1", "room.geometry.r1",
        [
            new AcousticPropagationChannelEvidence("mic.left", 0, request.SourceId,
                "mic.left", "room.test", 343d,
                [new AcousticPropagationTapEvidence("direct", 1d, 11d, 0.5d)]),
            new AcousticPropagationChannelEvidence("mic.right", 1, request.SourceId,
                "mic.right", "room.test", 343d,
                [new AcousticPropagationTapEvidence("direct", 1d, 0d, 0.5d)])
        ]);

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            SparsePropagationKernelFactory.CreateReceiverResponses(invalid, 32_000));
    }
}
