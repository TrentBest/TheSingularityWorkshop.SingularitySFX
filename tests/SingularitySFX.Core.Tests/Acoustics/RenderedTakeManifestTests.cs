using SingularitySFX.Core.Acoustics;
using SingularitySFX.Core.Synthesis;
using Xunit;

namespace SingularitySFX.Core.Tests.Acoustics;

public sealed class RenderedTakeManifestTests
{
    private static (RecordingSessionManifest Session, AcousticPropagationRequest Request) Setup()
    {
        var frame = new AcousticCoordinateFrame("stage-v1", "metre", "+Y", "right");
        var provenance = new AcousticDataProvenance("Synthetic test fixture", "1",
            "CC0-1.0", "Generated in tests", true, true);
        var venue = new AcousticVenueProfile("venue.test", 1, "Test Room",
            AcousticFidelity.Illustrative, frame, provenance);
        var rig = new AcousticMicrophoneRig("rig.test",
        [
            new AcousticMicrophone("mic.left", "Test omni", "omnidirectional",
                new AcousticPosition(-1, 1, 0), new AcousticPosition(0, 0, 1), 0),
            new AcousticMicrophone("mic.right", "Test omni", "omnidirectional",
                new AcousticPosition(1, 1, 0), new AcousticPosition(0, 0, 1), 1)
        ]);
        var session = new RecordingSessionManifest("take.test", 1, "score.r1", "performance.r2",
            new Dictionary<string, string> { ["string.model"] = "model.r3" },
            venue, rig, 32_000, "stereo", 731);
        var request = new AcousticPropagationRequest("source.violin",
            new AcousticPosition(0, 1, 0), 80, 1, venue, rig);
        return (session, request);
    }

    private static RenderedSignal Source() =>
        new SineToneRenderer().Render(new SineToneRequest(
            SampleRateHz: 32_000, FrequencyHz: 8_000,
            DurationSeconds: 4.0 / 32_000, Amplitude: 1.0, PhaseRadians: Math.PI / 2.0));

    private static MultiChannelRenderedSignal Render(RenderedSignal source, bool reverseInput = false)
    {
        var response = new AcousticImpulseResponse("synthetic.unit", 32_000, new float[] { 1.0f });
        var receivers = new[]
        {
            new AcousticReceiverResponse("mic.left", 0, response),
            new AcousticReceiverResponse("mic.right", 1, response)
        };
        if (reverseInput)
            Array.Reverse(receivers);
        return new MultiReceiverConvolutionRenderer().Render(source, receivers);
    }

    private static AcousticPropagationEvidence Evidence(
        AcousticPropagationRequest request,
        string solverRevision = "physics.r1",
        double rightGain = 0.25)
    {
        var tapsLeft = new[]
        {
            new AcousticPropagationTapEvidence("direct", 2.0, 2.0 / 343.0, 0.5),
            new AcousticPropagationTapEvidence("wall.left", 4.0, 4.0 / 343.0, 0.1)
        };
        var tapsRight = new[]
        {
            new AcousticPropagationTapEvidence("direct", 2.0, 2.0 / 343.0, rightGain),
            new AcousticPropagationTapEvidence("wall.right", 4.0, 4.0 / 343.0, 0.1)
        };
        return new AcousticPropagationEvidence(request, "Physics.FirstOrderRoomImpulseResponse",
            solverRevision, "room.geometry.r7",
        [
            new AcousticPropagationChannelEvidence("mic.left", 0, request.SourceId,
                "mic.left", "room.main", 343.0, tapsLeft),
            new AcousticPropagationChannelEvidence("mic.right", 1, request.SourceId,
                "mic.right", "room.main", 343.0, tapsRight)
        ]);
    }

    [Fact]
    public void PropagationEvidence_IsDeterministicAndBoundIntoRenderedTakeManifest()
    {
        var (session, request) = Setup();
        var source = Source();
        var rendered = Render(source);
        var evidence = Evidence(request);
        var repeated = Evidence(request);
        var manifest = new RenderedTakeManifest(session, request, source, rendered, evidence);

        Assert.Equal(evidence.EvidenceSha256, repeated.EvidenceSha256);
        Assert.Equal(64, manifest.PropagationEvidenceSha256!.Length);
        Assert.Equal("Physics.FirstOrderRoomImpulseResponse", manifest.PropagationSolverId);
        Assert.Equal("physics.r1", manifest.PropagationSolverRevision);
        Assert.Equal("room.geometry.r7", manifest.RoomGeometryRevision);
        Assert.Equal("room.main", manifest.PropagationRoomId);
    }

    [Fact]
    public void RenderedTakeManifest_RejectsEvidenceForDifferentPhysicalRequest()
    {
        var (session, request) = Setup();
        var source = Source();
        var otherRequest = new AcousticPropagationRequest(request.SourceId,
            new AcousticPosition(0.25, 1, 0), request.SourceReferenceLevelDbSpl,
            request.SourceReferenceDistanceMeters, session.Venue, session.MicrophoneRig);
        var evidenceForOtherPlacement = Evidence(otherRequest);

        Assert.Throws<ArgumentException>(() => new RenderedTakeManifest(
            session, request, source, Render(source), evidenceForOtherPlacement));
    }

    [Fact]
    public void PropagationEvidenceDigestChangesWhenSolverRevisionOrPathGainChanges()
    {
        var (_, request) = Setup();

        Assert.NotEqual(Evidence(request).EvidenceSha256,
            Evidence(request, solverRevision: "physics.r2").EvidenceSha256);
        Assert.NotEqual(Evidence(request).EvidenceSha256,
            Evidence(request, rightGain: 0.2).EvidenceSha256);
    }

    [Fact]
    public void PropagationEvidence_RejectsMissingOrMisroutedReceiverResponses()
    {
        var (_, request) = Setup();
        var oneChannel = new[]
        {
            new AcousticPropagationChannelEvidence("mic.left", 0, request.SourceId,
                "mic.left", "room.main", 343.0,
                [new AcousticPropagationTapEvidence("direct", 2.0, 2.0 / 343.0, 0.5)])
        };
        Assert.Throws<ArgumentException>(() => new AcousticPropagationEvidence(request,
            "Physics.FirstOrderRoomImpulseResponse", "physics.r1", "room.geometry.r7", oneChannel));

        var misrouted = new[]
        {
            new AcousticPropagationChannelEvidence("mic.left", 0, request.SourceId,
                "mic.other", "room.main", 343.0,
                [new AcousticPropagationTapEvidence("direct", 2.0, 2.0 / 343.0, 0.5)]),
            new AcousticPropagationChannelEvidence("mic.right", 1, request.SourceId,
                "mic.right", "room.main", 343.0,
                [new AcousticPropagationTapEvidence("direct", 2.0, 2.0 / 343.0, 0.5)])
        };
        Assert.Throws<ArgumentException>(() => new AcousticPropagationEvidence(request,
            "Physics.FirstOrderRoomImpulseResponse", "physics.r1", "room.geometry.r7", misrouted));
    }

    [Fact]
    public void Manifest_IsRepeatableAndIndependentOfResponseInputOrder()
    {
        var (session, request) = Setup();
        var source = Source();
        var first = new RenderedTakeManifest(session, request, source, Render(source));
        var second = new RenderedTakeManifest(session, request, source, Render(source, reverseInput: true));

        Assert.Equal(first.SourceSignalSha256, second.SourceSignalSha256);
        Assert.Equal(first.RenderedAudioSha256, second.RenderedAudioSha256);
        Assert.Equal(64, first.RenderedAudioSha256.Length);
        Assert.Equal("take.test", first.SessionId);
        Assert.Equal("source.violin", first.SourceId);
        Assert.Equal(2, first.ChannelCount);
        Assert.Equal(source.FrameCount, first.FrameCount);
    }

    [Fact]
    public void Manifest_ChangesOutputDigestWhenRenderedSamplesChange()
    {
        var (session, request) = Setup();
        var source = Source();
        var normal = Render(source);
        var altered = new MultiReceiverConvolutionRenderer().Render(source,
        [
            new AcousticReceiverResponse("mic.left", 0,
                new AcousticImpulseResponse("synthetic.left", 32_000, new float[] { 0.5f })),
            new AcousticReceiverResponse("mic.right", 1,
                new AcousticImpulseResponse("synthetic.right", 32_000, new float[] { 1.0f }))
        ]);

        var first = new RenderedTakeManifest(session, request, source, normal);
        var second = new RenderedTakeManifest(session, request, source, altered);

        Assert.NotEqual(first.RenderedAudioSha256, second.RenderedAudioSha256);
    }

    [Fact]
    public void Manifest_RejectsOutputWithWrongReceiverIdentity()
    {
        var (session, request) = Setup();
        var source = Source();
        var wrong = new MultiReceiverConvolutionRenderer().Render(source,
        [
            new AcousticReceiverResponse("mic.left", 0,
                new AcousticImpulseResponse("synthetic.left", 32_000, new float[] { 1.0f })),
            new AcousticReceiverResponse("mic.other", 1,
                new AcousticImpulseResponse("synthetic.other", 32_000, new float[] { 1.0f }))
        ]);

        Assert.Throws<ArgumentException>(() => new RenderedTakeManifest(session, request, source, wrong));
    }
}
