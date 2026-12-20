# The Virtual Recording Campus — domain architecture

> Status: architectural direction and staged implementation contract. This document does not claim that venue simulation, orchestral performance, multichannel rendering, recording, or real-time playback is implemented.

## Implementation status — Phase A contract slice

The first executable contract slice now exists in `SingularitySFX.Core.Acoustics`:

- `AcousticFidelity` makes measured, calibrated, physics-model, and illustrative claims explicit.
- `AcousticCoordinateFrame` and `AcousticPosition` establish metre-based coordinates and declared axis/handedness conventions.
- `AcousticDataProvenance` and `AcousticMeasurementSet` carry source/version, license, attribution, permissions, measurement format/method, checksum, and receiver positions.
- `AcousticVenueProfile` is versioned and refuses a measured venue without measurement evidence; embedded measurement data must explicitly permit redistribution and derivative works.
- `AcousticMicrophone` and `AcousticMicrophoneRig` describe finite receiver placement, orientation, model/pattern, calibration reference, and unique output channels.
- `RecordingSessionManifest` pins score/performance/source-model revisions, venue, rig, sample rate/layout, and deterministic seed while snapshotting source revision maps.

A first signal-level acoustic slice now supplements those metadata contracts:

- `AcousticImpulseResponse` snapshots a bounded mono float32 response kernel, validates its sample rate and finite samples, and exposes it read-only.
- `OfflineConvolutionRenderer` applies a mono finite-impulse-response kernel to a mono `RenderedSignal`, requires matching sample rates, preserves sample alignment, and emits the full N + M − 1 tail.
- The renderer deliberately performs no normalization, resampling, channel routing, or geometry/propagation calculation. It is a deterministic response-application primitive, not a room solver.
- Tests use generated synthetic signals and response kernels to prove unit-impulse identity, delay/tail behavior, sample-rate rejection, and defensive snapshots. No external venue measurements are embedded.

A first multi-receiver response-application slice now exists in `MultiReceiverConvolutionRenderer`:

- One mono source is rendered independently through one supplied mono impulse response per receiver.
- Each output retains microphone ID and explicit channel index; channels are returned in channel-index order with identical frame alignment and the full convolution tail.
- Duplicate microphone/channel identities, empty receiver sets, and sample-rate mismatches are rejected. The output is immutable at the collection boundary.
- This is not propagation, response interpolation, panning, normalization, mixdown, resampling, measured venue capture, or a multichannel room solver. The caller must supply the position-specific response for every receiver.
- `AcousticPropagationRequest` now snapshots the source reference conditions, venue ID/version/fidelity, declared coordinate frame, speed of sound, and each microphone's position, forward vector, and channel identity into a versioned host-neutral request (contract v1).
- The request is a boundary DTO only. It does not calculate propagation or introduce a SFX-to-Physics project dependency. Physics remains responsible for mapping its positions and source conditions into its own source/listener/room model and returning a documented response or unsupported result.
- Receiver forward vectors are preserved for future directional microphone models; the current Physics first-order room response remains omnidirectional and does not consume microphone directivity yet.
- A request-aware `MultiReceiverConvolutionRenderer.Render(request, source, responses)` overload now verifies that the supplied response set covers exactly the requested microphone IDs and channel indices. Response order may differ; rendered output is still channel-index ordered. Missing, unexpected, or misrouted receiver responses are rejected before convolution.
- This validation proves only receiver identity/channel coverage. It does **not** prove that a response was calculated from the requested source position, receiver position/orientation, venue geometry, fidelity, or solver revision. That physical provenance remains the responsibility of the Physics response contract and its returned evidence; do not treat a matching ID as proof of a physically correct response.

A reproducible rendered-take metadata slice now exists in `RenderedTakeManifest`:
- It binds a completed multichannel output to the recording-session revision, score/performance revisions, venue/version, microphone rig, source identity, propagation contract version, sample rate, frame count, and channel count.
- It computes SHA-256 digests for the mono source and rendered multichannel audio. The output digest uses a canonical channel-major representation: channels ordered by channel index, UTF-8 microphone identity, channel index, and little-endian IEEE-754 float32 samples, with dimensions and sample rate included.
- It rejects sample-rate mismatches, mismatched session venue/rig/frame, missing or unexpected receiver identities, and output that truncates the source timeline.
- The digest proves byte-level reproducibility of the supplied in-memory signals, not physical correctness of the supplied impulse responses, persistent file storage, or CreatorNetwork publication. Physics response evidence and CreatorNetwork artifact/revision lifecycle remain separate responsibilities.
- `AcousticPropagationEvidence` now provides a second canonical SHA-256 fingerprint over the exact propagation request, solver identity/revision, room-geometry revision, room identity, sound-speed configuration, receiver placements, and each channel's sparse path IDs/lengths/delays/pressure gains.
- The evidence envelope requires exact microphone/channel coverage, source/listener identity agreement, one shared room and sound-speed configuration, and finite non-negative physical path values. `RenderedTakeManifest` accepts this evidence only when its request fingerprint matches the exact request used for the render, preventing evidence from a different source placement from being attached to the take.
- The evidence digest is a reproducibility fingerprint of supplied metadata and response values. It does **not** authenticate a solver, prove that geometry/revision claims are truthful, validate the solver's physical accuracy, or transform sparse Physics taps into a sampled FIR kernel. Physics remains the authority for solver implementation and validation; the host must explicitly adapt Physics taps into SFX response kernels under a documented delay/fractional-sample policy.


This is still not a multichannel response renderer, a measured venue profile, a venue propagation solver, an orchestra, physical device capture, or a recording engine.

The response kernel can now be inspected with `ImpulseResponseEnergyDecayAnalyzer`, which reports a Schroeder-style backward-integrated relative energy curve (dB) with frame-time mapping and a finite -120 dB floor. This complements the existing spectrum analyzer without claiming RT60/EDT estimation, octave-band decay, multichannel analysis, calibrated venue evidence, or a room solver. See [Impulse-response energy decay analysis](IMPULSE_RESPONSE_ENERGY_DECAY.md).

## Product vision

SingularitySFX should grow beyond a tone generator into the Workshop's **Virtual Recording Campus**: a place where a creator can choose a recording environment, assemble a simulated ensemble, perform a score, position microphones and listeners, record the resulting signals, and compare the same performance across rooms.

A single performance should be portable between spaces:

- a controlled anechoic / dry reference room;
- a treated recording booth and vocal booth;
- a scoring stage and orchestral recording room;
- small recital and chamber rooms;
- measured, named concert halls;
- iconic architectural venues whose geometry/material models are explicitly classified as measured, calibrated, modeled, or illustrative.

The signature demonstration is a public-domain Bach work performed by a simulated orchestra, captured from multiple microphone/listener positions, and auditioned or inspected across different acoustic spaces. Bach is an example score, not a baked-in renderer preset. The score/performance, instrument models, venue, microphone rig, render settings, and resulting takes must remain independently replaceable.

## Performer-driven instrument source model

The source-generation stage is itself a simulation domain, not merely a choice of timbre. Its causal chain is performer intent/gestures → instrument-specific controls and excitation → instrument vibration/response → radiated source signal → spatial propagation to each receiver. Experiences owns score, phrase, ensemble and authored performance intent; host interaction layers may capture device gestures; SFX consumes a calibrated, versioned control stream and owns the instrument/source response; Physics owns source-to-receiver physical propagation. A pluck, bow, drum strike, reed or lip excitation must have family-specific parameter semantics rather than being flattened into generic loudness/pitch controls. The detailed model, first-family proving sequence, contracts and acceptance tests are in [Instrument performance and acoustic source models](INSTRUMENT_PERFORMANCE_MODEL.md). A first deterministic ideal-string modal pluck approximation is now implemented in `SingularitySFX.Core.Synthesis.PluckedStringRenderer`. It consumes scalar pluck position/displacement plus speaking length, tension, linear density and decay parameters; its output is dimensionless relative displacement, not calibrated acoustic pressure or radiated sound. It is not a device-capture or gesture-mapping implementation, continuous gesture stream renderer, or full instrument solver. See [Instrument performance and acoustic source models](INSTRUMENT_PERFORMANCE_MODEL.md) for the exact scope and validation limits.

## Embodied performance and the one-person-band proving ground

The target visitor should be able to inhabit the performer role rather than watch a flat demonstration. In a future Workshop-owned first-person scene, a translucent coach/ghost can demonstrate hand placements, foot-operated controls, body posture, and timing. On MyVR, head pose may contribute to performer intent (for example, a deliberate horn cue); hands and feet may come from supported tracked controllers or other explicitly authorized host inputs. The coach should support mirror/follow, slow practice, optional overlays, calibration, accessibility remapping, and free performance. It must never silently overwrite the player's movement or confuse suggested motion with captured motion.

The data path is deliberately split:

1. Host / MyVR captures device pose and input under explicit permissions and lifecycle.
2. A calibration/mapping layer converts raw device coordinates and buttons into instrument-specific semantic controls. Device units and coordinate frames stop at this boundary.
3. Experiences owns the score, arrangement, parts, tempo, cues, rehearsal plan, and performance intent.
4. SingularitySFX consumes a versioned `PerformanceControlStream` and owns the instrument response/source signal.
5. Physics owns physical performer/instrument/world geometry and validated source-to-receiver propagation.
6. Renderer/Visualize present the embodied coach, instrument response, and evidence without duplicating domain state.
7. CreatorNetwork owns the creator's project, revisions, rights/provenance, recorded artifacts, and publication workflow.

This first control-stream contract is implemented with offline consumers for ideal plucked strings and first-order circular struck membranes. The membrane path supports a versioned drumhead definition plus persistent strike-position/angle/amplitude controls and exact-frame repeated strikes. This is not a complete drum kit. The MyVR capture adapter, ghost coach, calibration/mapping UI, control interpolation, cymbal/snare-wire models, full instrument solvers, spatial audio, recording, and live audience are not implemented. Future recorded video, shareable takes, ticketed virtual performances, and audience participation are product directions—not present capabilities. A live event must add explicit host scheduling/streaming, audience permissions, moderation, rights, and failure handling rather than pretending the offline renderer is a live show.

## Human, agent, and virtual performance capture

The campus is intended to support musicians playing physical instruments, users playing virtual instruments, and embodied agent musicians in the same session. Human audio capture begins at a host-owned device boundary; SFX analyzes immutable takes and proposes instrument-aware note/performance observations; Experiences owns editable score and arrangement; SFX consumes validated instrument controls to render the edited performance. The detailed capture, transcription, guitar, drum, piano, and agent boundaries are specified in [Live performance capture and musical transcription](LIVE_PERFORMANCE_CAPTURE_AND_TRANSCRIPTION.md). This is staged design, not a claim of live recording or transcription today.

## The recording session as a composed artifact

A future session should be a reproducible, versioned composition of independently owned records:

1. **Score / work** — notation or structured musical events, tempo, meter, tuning, articulation, dynamics, and source/edition provenance.
2. **Performance plan** — ensemble roster, instrument/part assignments, performer models, expressive interpretation, timing, and deterministic variation seeds.
3. **Instrument / source models** — excitation, harmonic/noise/transient behavior, envelopes, directivity, articulation, register, and model revision.
4. **Venue profile** — room identity, geometry/material provenance, acoustic measurements, coordinate system, temperature/humidity assumptions where relevant, and fidelity classification.
5. **Stage layout** — source positions/orientations, risers, audience/occupancy assumptions, reflectors, and stage configuration.
6. **Microphone / receiver rig** — microphone model/pattern/calibration, capsule positions/orientations, arrays, reference listener positions, and channel mapping.
7. **Propagation and room response** — direct path, early reflections, late field/reverberation, occlusion, absorption/scattering, and frequency-dependent behavior, with solver ownership explicit.
8. **Mix / capture plan** — gain staging, preamps as modeled transforms, routing, buses, processing, sample format, sample rate, channel layout, and take boundaries.
9. **Take / output artifact** — immutable rendered/captured channel data, metadata, provenance, exact input revisions, deterministic seed, warnings, and content digests.

The session is not one opaque preset. Each layer should be inspectable and produce a stable identity/revision so a creator can change the hall without silently changing the orchestra or score.

## Fidelity classes — never blur the evidence

Every venue and acoustic result must carry a declared fidelity class:

- **Measured** — derived from a cited, licensed/redistributable measurement set with measurement method, positions, sample rate, channel format, calibration and known limitations recorded.
- **Calibrated model** — geometry/material/solver parameters fitted against cited measurements, with residual/error metrics and validation procedure.
- **Physics model** — generated from explicit geometry/material/solver assumptions but not calibrated to the named real venue.
- **Illustrative** — visual or teaching representation only; not suitable for acoustic claims or comparative listening.

A famous venue name alone does not make a model of that venue. If the data is unavailable or rights are unclear, show it as an archetype or illustrative reconstruction, not as a measured replica. Keep source URLs, authors, dataset version, license, attribution, redistribution/derivative permissions, and checksums with every external measurement asset. Do not commit third-party RIR/BRIR/audio/scan files until the license and redistribution rights are verified.

## Acoustic architecture and ownership

SingularitySFX owns sound-domain concepts, source/instrument synthesis, signal processing, venue-profile metadata, receiver/microphone semantics, recording/mix contracts, and audio artifact encoding.

Physics owns physical propagation mathematics and validated simulation: source/listener geometry, path lengths, reflection/diffraction/occlusion models, material interactions, and the evidence for solver accuracy. The current Physics acoustic world model is a free-field observation baseline, not a waveform room-acoustics solver. Do not duplicate a second propagation solver in SFX.

The boundary should be a versioned, host-neutral exchange:

- SFX supplies source signals plus source metadata/directivity and requested output/receiver layout.
- Physics consumes spatial/material/source/receiver descriptions and returns a documented propagation/room-response result or an explicit unsupported result.
- SFX applies the returned acoustic response to the source signals, mixes receiver channels, and encodes a take.
- Hosts own live device input/output, permissions, scheduling, streaming, and lifecycle.
- Experiences owns score, ensemble intent, session composition, and the visitor/creator workflow.
- StoryBuilder owns narrative canon, place/destination identity, authored scene/beat sequence, and visitor continuity.
- CreatorNetwork owns creator projects, immutable revisions, rights/provenance declarations, and publication.

A profile may reference Physics-owned geometry or solver artifacts by stable identity and pinned revision; it must not copy or redefine their authoritative data.

## Acoustic methods: staged, measurable, replaceable

Do not jump directly from generic reverb presets to claims of volumetric venue simulation. Establish testable layers:

1. **Reference response processing:** convolve mono/stereo/multichannel source material with legally usable measured impulse responses. Verify impulse alignment, tail handling, normalization policy, sample-rate conversion, channel mapping, and deterministic output.
2. **Direct + early response:** separate direct arrival and early reflections with explicit path/time/gain metadata. Validate against reference impulse responses.
3. **Late-field behavior:** implement a replaceable late-reverberation model only with measurable decay/energy behavior (e.g., frequency-band decay and clarity metrics) and explicit parameter semantics.
4. **Spatial receiver layouts:** support defined microphone/listener positions and channel formats; distinguish binaural/BRIR rendering from generic stereo.
5. **Geometry/material propagation:** integrate Physics-owned calculations when its solver supports the required acoustic phenomena. Record solver revision and error/validation evidence.
6. **Hybrid venue reconstruction:** combine measured responses with validated geometry/solver interpolation only when the calibration procedure and uncertainty are explicit.

A single impulse response is position-specific. It is not a complete room model and cannot justify arbitrary source movement or arbitrary microphone relocation. Interpolation between measured positions requires its own validation.

## Recording environments to build toward

| Environment | Purpose | Minimum credible evidence |
|---|---|---|
| Anechoic / dry reference | Isolate source and instrument behavior | Declared near-dry response or sourced measurement; noise floor and bandwidth caveats |
| Recording / vocal booth | Close-mic detail and controlled reflections | Dimensions/material assumptions or measured response; microphone placement reference |
| Scoring stage | Ensemble balance and orchestral capture | Stage geometry, source layout, receiver rig, measured or calibrated response |
| Chamber / recital room | Small-ensemble intimacy | Position-dependent response data and decay/clarity metrics |
| Famous concert hall | Compare recognizable venue acoustics | Rights-cleared measured data or calibrated model; otherwise label as archetype/illustration |
| Outdoor / amphitheatre | Long paths and environmental reflections | Weather/ground/terrain assumptions and Physics-owned propagation evidence |

## The orchestral performance path

The Bach demonstration should be assembled from the same reusable contracts as any other performance:

- A public-domain composition/edition is represented as a score or event sequence with provenance. A public-domain composition does not automatically make every modern edition, engraving, MIDI arrangement, or recording public domain.
- The ensemble maps score parts to instrument definitions and performer models. Initial implementation may use explicitly labeled synthesized timbres; it must not imply sample-library realism.
- Each part produces an independently inspectable source stem with note/event provenance.
- The performance engine resolves timing, articulation, dynamics, expression, and deterministic variation from explicit inputs.
- The stage layout positions sources and receivers.
- Venue/Physics response is applied to the stems or grouped sources with a documented mix policy.
- Microphone arrays produce separate channels/stems; mixdown is a derived artifact, not the only retained result.
- The same score/performance can be re-rendered into the booth, scoring stage, and measured hall with comparable loudness and controlled render settings.

Keep score authoring and performance intent in Experiences; SingularitySFX implements the signal/instrument rendering contracts it consumes. This avoids a second score-authoring system.

## Proposed implementation sequence

### Phase A — contracts and provenance
- Versioned venue, room geometry reference, measurement-set, receiver/microphone rig, and recording-session metadata contracts.
- Units, coordinate handedness/origin/axes, orientation convention, channel ordering, sample-rate policy, and timebase.
- Fidelity classes and license/provenance validation.
- A small test fixture with synthetic impulse responses created in-repo; no external audio assets needed.
- Tests for validation, stable serialization, immutability, references, and unsupported/incomplete venue claims.

### Phase B — measured-response rendering
- Select 2–3 legally redistributable public measurement datasets only after license review.
- Implement offline convolution and multi-channel response handling with reference tests.
- Provide a dry reference booth plus one measured venue profile, clearly labeling exact response positions and dataset provenance.
- Compare impulse, frequency response, energy decay, and channel mapping against known fixtures.

### Phase C — instrument and performance breadth
- Add instrument families through reusable, versioned source models (strings, winds, brass, percussion, keyboard), not one-off hard-coded notes.
- Add note/event scheduling as an offline performance renderer with deterministic timing and articulation.
- Render independent stems and preserve part/event provenance.
- Consume score/ensemble/performance plans from Experiences through a versioned contract.

### Phase D — microphone rigs, multichannel and recording
- Add immutable microphone/receiver definitions, calibration references, polar patterns, placement and channel maps.
- Add multichannel rendered signal representation, mix buses, routing and explicit encoding formats.
- Add take manifests and artifact digests; retain stems and derived mixes.
- Keep device capture and real-time monitoring in host adapters.

### Phase E — spatial venue simulation
- Integrate Physics-owned propagation as its solver matures.
- Add calibrated venue models, position interpolation, hybrid measured/modelled response, and uncertainty reporting.
- Build the Workshop-owned Visualize/Renderer/Physics spatial recording campus when those providers can support the required scene and instrument controls; do not introduce a third-party production 3D engine.

## First concrete vertical slice

The first substantial proof should be:

1. A source-generated, deterministic small ensemble playing a short public-domain Bach passage from a provenance-recorded score/event fixture.
2. Independent stems for each part.
3. One dry/booth reference environment and one venue response sourced from a verified, redistributable measurement dataset (or a clearly labeled synthetic fixture until that dataset is cleared).
4. Two receiver positions or a small microphone rig with explicit channel semantics.
5. A/B render of the same performance through both environments, with sample rate, frame count, channel layout, peak/RMS, decay/energy metrics, and SHA-256 digest.
6. Automated tests that compare against known signal/impulse fixtures and prove that changing only the venue leaves score/performance/source identities unchanged.
7. A visitor-facing scene that lets people select the environment, inspect the orchestra/receiver placement, and compare the resulting take without claiming unsupported live playback.

This vertical slice should be compelling because it is reproducible and inspectable, not because it fakes a famous hall.

## Open research / implementation gates

- Which public venue measurement sets explicitly permit redistribution and derivative processing?
- What is the minimum useful response format for the first measured profile: mono RIR, stereo RIR, multichannel RIR, BRIR, or Ambisonic?
- Which Physics-owned propagation outputs can be consumed today, and what additional solver validation is required?
- What is the versioned contract between Experiences score/performance plans and SFX note/event rendering?
- Which microphone polar-pattern and calibration data can be used with clear provenance?
- What sample formats/channel layouts should be first-class before the recorder and mix graph expand?

## Explicit non-claims

Until independently implemented and tested, this repository does not claim a live DAW, real-time recording/playback, production device adapter, full orchestra renderer, score engraving/notation editor, measured replica of a named venue, validated waveform room-acoustics solver, binaural renderer, or deployed immersive campus.


## Frequency-dependent impulse-response decay analysis

`FrequencyBandEnergyDecayAnalyzer` adds independently filtered decay curves for caller-selected center frequencies. The current implementation uses cascaded second-order Butterworth high-pass and low-pass sections to define each requested fractional-octave band, then backward-integrates filtered squared energy. It reports center/cutoff frequencies, per-band energy, source frame count, explicit point stride, and immutable time/decibel samples. Work is bounded to 12 bands and 1,048,576 source frames; curves are decimated to a bounded display/analysis point count without inventing interpolated samples.

This is a useful comparison axis alongside full-band energy decay and FFT magnitude: it shows how the chosen signal's decay differs across selected spectral regions. It is not an RT60/EDT estimator, a standards-certified octave/third-octave filter bank, calibrated venue measurement, noise-compensated regression, multichannel analysis, or a physical room model. Filter transient behavior remains part of the result. See [Frequency-band energy decay](FREQUENCY_BAND_ENERGY_DECAY.md).


## Sparse Physics path taps to sampled SFX kernels

The current Physics v1 result is a sparse set of ideal arrivals, not a sampled PCM impulse response. SFX now has an explicit host-neutral conversion path:

- `SparsePropagationKernelFactory.CreateReceiverResponses(evidence, sampleRateHz)` converts each evidence channel into one mono `AcousticImpulseResponse`, preserving microphone ID and channel index.
- Integer-sample arrivals deposit their pressure gain in that sample. Fractional-sample arrivals use deterministic two-sample linear interpolation: a delay at sample position `n + f` contributes `gain * (1 - f)` at `n` and `gain * f` at `n + 1`.
- Overlapping paths sum into the same FIR samples. The complete response tail is retained. The kernel is bounded by the existing ten-second response limit; sample rates remain 8–192 kHz.
- `MultiReceiverConvolutionRenderer.Render(request, source, evidence)` verifies the exact request fingerprint, converts all receiver kernels, validates exact receiver/channel coverage, then renders independent channels with shared tail alignment.

This is deliberately a simple, explicit interpolation policy, not a claim of ideal band-limited fractional delay. Linear interpolation has frequency-dependent magnitude/phase error; higher-order or band-limited delay filters can be introduced later behind a versioned policy after reference tests. The current Physics taps are frequency-independent real gains, so this conversion does not model frequency-dependent materials, air absorption, diffraction, diffuse/late reverberation, or microphone directivity.

The source waveform is interpreted at the Physics source reference distance; path gains are applied as dimensionless pressure ratios. SFX does not silently convert the source's declared dB SPL into digital full scale. A future calibrated source-level mapping must define the digital reference, headroom, and unit conversion explicitly.

The conversion and end-to-end render tests use generated synthetic taps only. They prove deterministic kernel construction, fractional delay distribution, channel identity, request binding, and bounded behavior—not agreement with measured room impulse responses or solver physical accuracy.
