# Physics → SingularitySFX host adapter

This document describes the integration seam between the Physics-owned sparse propagation solver and SFX's sampled-response renderer. It is intentionally a **host-side** integration: neither repository takes a project/package dependency on the other.

## Ownership

- Physics owns room geometry resolution, propagation calculations, sparse path taps, solver identity/revision, and the room geometry revision supplied by its resolver.
- SFX owns the versioned host-neutral placement request, evidence fingerprint, sparse-tap-to-FIR conversion policy, PCM convolution, receiver channel alignment, and rendered-take manifest.
- The host owns mapping between the two public DTO shapes, venue/room resolver configuration, orchestration, and persistence.

## Mapping sequence

1. Build one SFX `AcousticPropagationRequest` from the recording session's source, venue, and microphone rig.
2. Map the source and receiver coordinates into Physics `AcousticPosition3` values without changing units or axes. Reject incompatible coordinate frames; Physics v1 does not transform coordinates.
3. Pass the request's venue ID/version/frame, source reference conditions, speed of sound, and receiver IDs/channel indices to `AcousticPropagationContractV1.Calculate`.
4. Require `result.Succeeded`. On failure, preserve the typed Physics failure and do not fabricate an empty response or substitute another room.
5. Map the successful Physics result's actual solver identity/revision, resolver-pinned room geometry revision, and every sparse tap into SFX `AcousticPropagationEvidence`.
6. Call `MultiReceiverConvolutionRenderer.Render(request, source, evidence)`; this checks the exact request fingerprint, builds one sampled FIR kernel per receiver, and renders independently aligned channels.
7. Create `RenderedTakeManifest(session, request, source, rendered, evidence)`. Retain the evidence/manifest with the output artifact.

## Host-side C# sketch

The sketch assumes the host references both projects. It is not compiled into either library and deliberately does not add a cross-project reference.

```csharp
using SingularitySFX.Core.Acoustics;
using TheSingularityWorkshop.Physics.Acoustics;

// Map SFX positions into the Physics frame only after verifying the frame contract.
static AcousticPosition3 ToPhysics(AcousticPosition p) => new(p.X, p.Y, p.Z);

var receivers = request.Receivers.Select(receiver =>
    new AcousticPropagationReceiverInput(
        receiver.MicrophoneId,
        ToPhysics(receiver.Position),
        ToPhysics(receiver.Forward),
        receiver.ChannelIndex));

var result = AcousticPropagationContractV1.Calculate(
    request.ContractVersion,
    request.SourceId,
    ToPhysics(request.SourcePosition),
    request.SourceReferenceLevelDbSpl,
    request.SourceReferenceDistanceMeters,
    request.VenueId,
    request.VenueVersion,
    request.CoordinateFrame.Id,
    request.CoordinateFrame.LengthUnit,
    request.CoordinateFrame.UpAxis,
    request.CoordinateFrame.Handedness,
    request.MicrophoneRigId,
    receivers,
    request.SpeedOfSoundMetersPerSecond,
    roomResolver);

if (!result.Succeeded || result.RoomGeometryRevision is null)
    throw new InvalidOperationException(
        $"Physics propagation failed: {result.Failure}: {result.Message}");

var evidenceChannels = result.Channels.Select(channel =>
    new AcousticPropagationChannelEvidence(
        channel.MicrophoneId,
        channel.ChannelIndex,
        channel.Response.SourceId,
        channel.Response.ListenerId,
        channel.Response.RoomId,
        channel.Response.SpeedOfSoundMetersPerSecond,
        channel.Response.Taps.Select(tap =>
            new AcousticPropagationTapEvidence(
                tap.PathId,
                tap.PathLengthMeters,
                tap.DelaySeconds,
                tap.PressureGain)).ToArray()));

var evidence = new AcousticPropagationEvidence(
    request,
    result.SolverId,
    result.SolverRevision,
    result.RoomGeometryRevision,
    evidenceChannels);

var rendered = new MultiReceiverConvolutionRenderer()
    .Render(request, sourceSignal, evidence);

var manifest = new RenderedTakeManifest(
    session, request, sourceSignal, rendered, evidence);
```

The host must ensure that the SFX request frame exactly matches the room resolver's Physics frame. Matching labels alone are not proof that coordinates were transformed correctly. If the host transforms coordinates, it must do so explicitly and create the SFX request in the resulting canonical frame before calculating propagation.

## Current v1 conversion semantics

- A Physics tap at sample position `n + f` is distributed to samples `n` and `n + 1` with gains `g(1-f)` and `gf`.
- Integer-sample arrivals deposit their full gain at one sample; coincident paths sum.
- The conversion uses the source sample rate and rejects response kernels exceeding ten seconds.
- The renderer applies the supplied gains as dimensionless pressure ratios. It does not infer a dB SPL-to-digital-full-scale conversion.
- Linear interpolation is deterministic and easy to verify, but is not an ideal band-limited fractional-delay filter. The policy must be versioned if replaced.
- The current Physics solver is a sparse, frequency-independent direct-plus-first-order-reflection model. The resulting FIR is not a full measured room impulse response and contains no diffuse/late field, frequency-dependent wall response, air absorption, diffraction, or directivity.

## Evidence limits

The SHA-256 values fingerprint the exact request and supplied solver metadata/path values. They detect accidental changes and mismatched placement evidence. They do not authenticate the host, solver binary, room geometry artifact, or claim physical accuracy. For stronger provenance, the host should separately retain build/artifact identity, the immutable room geometry artifact digest, the Physics result, and the final audio bytes.

No NuGet release, package version change, or SFX→Physics project reference is required for this integration.
