# SingularitySFX — Repository Experience Brief

> Owner-maintained handoff for StoryBuilder coordination. This brief describes the repository-owned static Signal Foundry preview and the verified offline sound domain; it does not claim a live audio device or canonical StoryBuilder destination exists.

## Identity

- **Repository:** TrentBest/TheSingularityWorkshop.SingularitySFX
- **Accountable owner:** TrentBest
- **Purpose in one sentence:** SingularitySFX is the Workshop's sound foundry: it owns sound-source authoring, offline synthesis, deterministic DSP/signal processing, encoding, and specialist output artifacts.
- **Intended visitor:** Sound designers, creators, simulation authors, and Workshop builders who need inspectable and repeatable sound capabilities.
- **What the visitor should understand after the opening:** A sound is produced through explicit source and processing stages; each stage has parameters, constraints, tests, and an owner.
- **Primary destination / Pages URL:** Proposed distinct Signal Foundry destination; canonical StoryBuilder destination/place/route/scene/beat IDs and public URL are pending. A repository-owned static preview now exists in `site/`; its artifact workflow does not deploy.
- **Return path to the Workshop:** Pending StoryBuilder canonical destination and return-passage assignment.

## Opening cinematic

**Premise:** The intended cinematic visitor journey is a quiet acoustic foundry: a source tone appears as a waveform; envelope, gain, modulation, and filter stages illuminate in sequence; the result becomes an inspectable PCM16 WAV artifact with a content digest. A second view reveals that physical propagation, device output, and creator publication belong to other specialist domains. The current static preview introduces the place and offers a selectable, source-grounded stage inspector plus a visitor-initiated browser reference render that emits a local PCM16 WAV and SHA-256 digest. The browser render mirrors declared stage equations but does not invoke the .NET core or claim cross-runtime byte parity; it is not yet the cinematic or a live device output. The next presentation target is a Workshop-stack first-person Signal Foundry, not another conventional landing page.

**Target duration:** 20–45 seconds for a future authored opening.

| Beat | Visitor sees / hears | Purpose | Evidence classification |
|---|---|---|---|
| Threshold | A silent waveform instrument in a darkened foundry | Establish that sound is authored, not autoplayed | Planned |
| Reveal | A 440 Hz source signal gains an ADSR envelope, gain, tremolo, and filters | Show the current offline processing vocabulary | Live in .NET core; visual/audio presentation is planned |
| Demonstration | The signal is encoded to mono PCM16 WAV and its digest is inspected | Show a real artifact boundary | Live in .NET core and tests |
| Identity | SingularitySFX is named as the sound-source/DSP owner; CreatorNetwork and Physics ownership are shown separately | Preserve domain boundaries | Factual |
| Invitation | Visitor deliberately enables a preview and inspects processing stages | Give control to the visitor | Planned; no playback/device adapter exists |

- **Skip:** Required for a future cinematic opening; not yet implemented.
- **Replay:** Required for a future cinematic opening; not yet implemented.
- **Sound-off equivalent:** Waveform, parameter labels, stage diagrams, and captions must explain the complete experience without audio.
- **Captions / transcript:** Required for any narration or sound demonstration.
- **Reduced-motion behavior:** Provide a static signal-chain and waveform view.
- **Media sources and rights/provenance:** Use original generated test signals or Workshop-owned recordings. External samples and impulse responses require source, license, attribution, and redistribution review.
- **Autoplay audio:** Off. A preview may start only after an explicit visitor gesture.

## Embodied performance direction — the one-person band

The next public-facing proving ground should let a visitor inhabit a performer rather than watch a flat video. A Workshop-owned first-person scene can place a translucent ghost coach slightly ahead of the player, demonstrating hand placements, foot-operated controls, posture, and timing. On supported MyVR hardware, head movement can become a mapped performance control (for example, a deliberate horn cue). The player may mirror, slow-practice, dismiss, or improvise; the guide must never override the player's actual motion.

The architecture is intentionally split: Host captures permitted device input; a calibrated mapping layer turns raw poses/buttons into semantic controls; Experiences owns score/arrangement/parts/tempo/cues/rehearsal intent; SingularitySFX consumes the versioned sample-frame control stream and models instrument response; Physics owns world geometry and physical propagation; Renderer/Visualize present the experience; CreatorNetwork owns project revisions, rights/provenance, recorded artifacts, and publication. Video sharing and ticketed live virtual performances are future CreatorNetwork/Host capabilities, not current claims.

A versioned `PluckedStringInstrumentDefinition` now captures the physical parameter set, default controls, instrument identity/revision, and estimated/measured/calibrated provenance. The definition-aware consumer rejects stream/definition identity or revision mismatches. Measured and calibrated parameter sets require a provenance reference; this does not imply calibrated acoustic radiation.

The normalized, versioned SFX control-stream contract now has two offline instrument-family consumers: ideal plucked strings and first-order circular membranes. The string consumer demonstrates exact-frame pluck triggers and overlapping plucks; the membrane consumer demonstrates radial/angle/amplitude controls and repeated sample-frame-timed strikes. Both bind to versioned instrument definitions and reject identity/revision mismatches. This is the first instrument/percussion foundation, not a complete drum kit or a live studio.

The two instrument families now each have an explicit immutable definition: `PluckedStringInstrumentDefinition` and `StruckMembraneInstrumentDefinition`, both schema version 1 with stable instrument identity/revision and estimated/measured/calibrated parameter provenance. The circular-membrane definition records radius, tension per unit length, areal density, decay, and default strike controls; it does not claim a complete drum-kit model or calibrated acoustic radiation. The Signal Foundry preview's evidence panel now reports both definitions, and its embodiment cards use sequential beat labels. MyVR capture, calibration UI, ghost coach, continuous control interpolation, cymbal/snare-wire models, full instrument solvers, spatial audio, recording, and live audience infrastructure are not implemented.


The analysis bench now includes a Hann-windowed modal projection primitive. A visitor-facing evidence station can show selected ideal-string mode frequencies and the signal's targeted projection magnitude/phase while clearly labeling the output as a projection rather than a measured peak or calibrated instrument result. This is a core analysis capability; the interactive station and its narrative placement remain StoryBuilder work. A bounded `SpectrumAnalyzer` now complements that targeted projection with a one-sided Hann-windowed radix-2 FFT: it reports DC-through-Nyquist bin frequencies and window-corrected sinusoidal peak-amplitude estimates, supports explicit power-of-two zero padding, and caps transforms at 1,048,576 samples. It remains offline analysis—not calibrated measurement, spectrogram generation, peak tracking, or transcription. The full analyzer convention and deliberate limits are recorded in [Offline spectrum analysis](SPECTRUM_ANALYSIS.md). The Signal Foundry preview now includes an Analyze station and a browser-side spectrum plot generated from its own reference specimen. That JavaScript FFT is independently tested and explicitly labelled as a browser reference—not a .NET execution trace or calibrated measurement. The visitor-facing station and its narrative placement remain subject to StoryBuilder's canonical scene/beat direction.

The offline response-analysis bench now also has `ImpulseResponseEnergyDecayAnalyzer`: it computes a Schroeder-style backward-integrated relative-energy curve from the existing mono response kernel, with frame/time metadata and a finite -120 dB floor. This gives the future venue-comparison station a real signal-analysis primitive alongside the FFT spectrum. It is not RT60/EDT, octave-band decay, multichannel analysis, or measured-room validation; see [Impulse-response energy decay analysis](IMPULSE_RESPONSE_ENERGY_DECAY.md).

## First-person interaction and presentation direction

FSM_UserIO's compile-verified first-person consumer provides the semantic split to preserve: `workshop.navigation.move`, `workshop.navigation.look`, and `workshop.navigation.inspect` remain separate intents; keyboard/touch can converge on movement; pointer look changes orientation independently; the host owns player/camera state, pitch bounds, inspection proximity, and observer snapshots; source loss clears held movement. The page adapter must preserve those semantics rather than making camera controls direct domain authority. Renderer owns observer-dependent representation policy, Visualize owns visualization/composition, and the host owns the actual browser/device presentation. The SingularityBunnies field station is a useful first-person interaction reference, but its exhibit documentation identifies an unfinished module boundary and an external Three.js renderer; neither should be copied as the Workshop production stack. A Signal Foundry FPS scene remains a planned presentation integration until it consumes the Workshop-owned runtime/rendering path and passes browser/device acceptance.

## FPS implementation direction — Workshop stack only

The next implementation should be a walkable Signal Foundry rather than a flat explainer or an unrelated low-poly playground. The useful starting points already exist in the Workshop:

- [FSM_UserIO first-person consumer](https://github.com/TrentBest/FSM_UserIO/tree/development/samples/FirstPersonInteractionHostSample) defines separate `workshop.navigation.move`, `workshop.navigation.look`, and `workshop.navigation.inspect` semantics. Its compile-verified host sample demonstrates keyboard/touch convergence, independent look, bounded pitch, host-gated inspection, deterministic replay, and source-loss cleanup. It is a .NET consumer proof—not a browser runtime or a device adapter.
- [Visualize Soldier Field WebGPU runner](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/tree/development/samples/SoldierField/WebGpuRunner) is an existing Workshop-owned browser 3D path with procedural geometry, a same-origin host observer API, and Renderer-derived representation policy. Its observer API accepts host-owned pose/projection snapshots; pointer ray/hit testing and a first-person movement adapter are not yet part of that runner.
- [Renderer's Observer's Edge brief](https://github.com/TrentBest/TheSingularityWorkshop.Renderer/blob/development/docs/STORYBUILDER_EXPERIENCE_BRIEF.md) establishes the diegetic observatory/promotion narrative and the source/observer revision rules. Visualize remains the presentation path; Renderer owns representation policy.

Proposed visitor sequence (not StoryBuilder canon): arrive at a welcoming music-shop lobby; open the instruments door; browse distinct bays for guitars/bass, drums and percussion, brass/woodwind (including trombone), keyboards/piano, and other instrument families; inspect a versioned instrument and bring a selected instance into a studio; position it in the room alongside other instruments and microphones; choose direct input or microphone capture when those host capabilities exist; perform; preserve an immutable take; listen back; inspect waveform/onset/pitch/performance observations; then arrange, splice, edit, mix, compare, and replay versions. In the current executable slice, the visitor can inspect source models and trigger explicitly labelled offline string/membrane control-stream specimens, then compare expected modal frequencies with targeted projection magnitude/phase. The instrument-shop and movable-room sequence is a proposed experience, not implemented inventory or device behavior. Physics owns physical placement/collision authority; SFX owns instrument/source models and audio processing; Experiences owns parts/score/arrangement; Host owns devices and capture lifecycle; CreatorNetwork owns project/take revisions and publication; StoryBuilder owns canonical destinations, routes, scenes, beats, and continuity. The scene should be legible without sound, keep audio disabled until a deliberate gesture, expose skip/replay and reduced-motion paths, and never present browser fixture state as .NET execution. A ghost coach can be a later Experiences/Host feature; it must remain advisory and never override player motion.

Do not import Three.js or another rendering engine. Do not clone Bunnies' browser-only simulation. The immediate engineering bridge is host-owned move/look/inspect → explicit observer snapshot → Visualize WebGPU frame, with Renderer policy deciding representation. The SFX domain contributes instrument/signal artifacts and diegetic evidence, not camera ownership or a second runtime.

## Long-range experience direction — Virtual Recording Campus

The Signal Foundry is the first station, not the whole destination. The intended larger experience is a **Virtual Recording Campus** where visitors can enter a dry reference room, recording booth, scoring stage, chamber room, or evidence-backed venue; assemble a simulated ensemble; perform a score; place microphones/listeners; and compare the same reproducible performance across spaces.

The signature future demonstration is a simulated orchestra performing a provenance-recorded public-domain Bach passage, with independent stems and A/B takes through a dry booth and a rights-cleared measured venue response. Score, ensemble, instruments, performance, venue, microphone rig, and take remain separate records. Experiences owns score and performance intent; SingularitySFX owns source/instrument rendering and recording artifacts; Physics owns validated propagation; hosts own devices; StoryBuilder owns narrative canon.

Architecture and fidelity gates: [Virtual Recording Campus architecture](VIRTUAL_RECORDING_CAMPUS_ARCHITECTURE.md). Delivery tracker: [issue #5](https://github.com/TrentBest/TheSingularityWorkshop.SingularitySFX/issues/5). This is proposed direction only; no full orchestra, score renderer, venue simulator, multichannel recorder, or device output is currently claimed.

## Navigation model

- [ ] FPS / first-person — next presentation target using Renderer/Visualize and FSM_UserIO semantic navigation; not implemented or claimed. Do not copy Bunnies' external Three.js import map or its browser-only simulation as the production rendering path.
- [x] Domain-specific controls — intended future sound-studio controls for source parameters, envelope, modulation, filters, and artifact inspection.
- [x] Static / guided domain tour — implemented as the accessible `site/` preview; it is an explanatory stage inspector, not a live authoring tool.

Do not add a third-party 3D framework or claim a live studio UI. The future spatial presentation must consume the Workshop's owned rendering/visualization capabilities when those integrations are available and verified.

## Technical truth and evidence

| Claim shown to visitor | Classification | Implementation location | Test / source evidence | Last verified SHA |
|---|---|---|---|---|
| Bounded offline mono float32 sine rendering | Live | `src/SingularitySFX.Core/Synthesis/SineToneRenderer.cs` | `SineToneRendererTests` | `e59f902370ee9a0c63d4ce9821bf641c671285f883f7f2814515c39a5ebc1947` |
| Seeded uniform-noise source rendering with explicit xorshift32 seed and bounded amplitude | Live; exact-head CI and Sith Policy passed at `dcfec5ccfc0e3b1f5c99f9522e86c30ba0fe8b6d9e2b45dc7b82ff8339e0ae64` | `src/SingularitySFX.Core/Synthesis/SeededNoiseRenderer.cs` | `SeededNoiseRendererTests` cover repeatability, seed sensitivity, amplitude bounds, silence, and invalid requests | `dcfec5ccfc0e3b1f5c99f9522e86c30ba0fe8b6d9e2b45dc7b82ff8339e0ae64` |
| Linear swept-sine excitation with explicit endpoints, duration, amplitude, and initial phase | Live; exact-head .NET 10 CI and Sith Policy passed at `505099a5a86d8dca8eab03ba45508cb36d1d057b899769d7d6996f54714c4235` | `src/SingularitySFX.Core/Synthesis/SweptSineRenderer.cs` | `SweptSineRendererTests` cover frame metadata, amplitude bounds, repeatability, ascending/descending sweeps, silence, and invalid requests | `505099a5a86d8dca8eab03ba45508cb36d1d057b899769d7d6996f54714c4235` |
| Additive harmonic source rendering with validated partials | Live; exact-head CI and Sith passed at `8474416c33dd6c356c106ea76b7f8498cf5e6d5c012b91fc319b7de9e55d69a4` | `src/SingularitySFX.Core/Synthesis/HarmonicToneRenderer.cs` | `HarmonicToneRendererTests` | `8474416c33dd6c356c106ea76b7f8498cf5e6d5c012b91fc319b7de9e55d69a4` |
| Reusable named harmonic instrument spectra; independent requests at different pitches | Live; exact-head .NET 10 CI and Sith Policy passed | `src/SingularitySFX.Core/Synthesis/HarmonicInstrumentDefinition.cs` | `HarmonicInstrumentDefinitionTests` | `5b88c87a2e231cddadadb2855dae79cbbb7f635c1e6015178e42b991193e80e0` |
| Linear ADSR, gain, and tremolo processing | Live | `src/SingularitySFX.Core/Synthesis` | Focused processor tests | `758b9b02ae4a8de0add4924b2e19d55561a57b5d18d4f4e10f614416da7cd0df` |
| Low-pass, high-pass, band-pass, and notch biquad filtering | Live | `src/SingularitySFX.Core/Synthesis` | Focused frequency-response, determinism, immutability, and validation tests | `758b9b02ae4a8de0add4924b2e19d55561a57b5d18d4f4e10f614416da7cd0df` |
| Bounded one-sided Hann-windowed radix-2 FFT spectrum with DC-through-Nyquist bins, window-corrected peak-amplitude estimates, and explicit zero-padding | Live on `development`; .NET 10 test suite passed (244 tests, 0 failures) at source revision `cadc168b7e7d149ca2a6ecf473fbb5e6c97a0d8024f64e02c1817eef2b46f777` | `src/SingularitySFX.Core/Analysis/SpectrumAnalyzer.cs` | `SpectrumAnalyzerTests` cover bin-centered amplitude recovery, frequency resolution, Nyquist inclusion, zero padding, invalid sizes, short signals, and null input | `cadc168b7e7d149ca2a6ecf473fbb5e6c97a0d8024f64e02c1817eef2b46f777` |\n| Mono PCM16 RIFF/WAVE encoding and SHA-256 content digest | Live | `src/SingularitySFX.Core/Encoding/Pcm16WaveEncoder.cs` | Encoder tests cover headers, quantization, and stable digest | `758b9b02ae4a8de0add4924b2e19d55561a57b5d18d4f4e10f614416da7cd0df` |
| CreatorNetwork records finalized WAV bytes in an immutable project revision and independently verifies read-back | Live in automated local integration test; exact-head CreatorNetwork .NET 10 CI, Sith Policy, Pages artifact, and CiAi evidence passed at CreatorNetwork revision `7215f8fefc94154c3de4c5a3e53bbadc64068c5a` | CreatorNetwork's source-pinned integration remains deliberately narrow: offline WAV → local Creator Node → immutable project revision → byte/digest read-back. It does not claim instrument-performance ingestion, device capture, live audio, or production publishing authorization. | [CreatorNetwork exact-head CI](https://github.com/TrentBest/TheSingularityWorkshop.CreatorNetwork/actions/runs/50428628574), [Sith Policy](https://github.com/TrentBest/TheSingularityWorkshop.CreatorNetwork/actions/runs/50428628559), [Pages artifact](https://github.com/TrentBest/TheSingularityWorkshop.CreatorNetwork/actions/runs/50428628748), [CiAi evidence](https://github.com/TrentBest/TheSingularityWorkshop.CreatorNetwork/actions/runs/50428628570) | `7215f8fefc94154c3de4c5a3e53bbadc64068c5a` |
| Versioned plucked-string physical definition with SI parameters, provenance status/reference, optional measurement context and per-parameter standard uncertainties, plus stream identity/revision matching | Live on `development`; exact-head .NET 10 CI and Sith Policy passed at `60ee8490294638ee2ebbdf1e2bc25bb1442ea85217800234c9f691a08465a75a`; later documentation/workflow updates passed at `a8cdb63408c8a4599f011348ea9d689b80e5b73332894010bdcfd2083533ffea` | `PluckedStringInstrumentDefinition.cs`, `PluckedStringControlRenderer.cs`, `InstrumentMeasurementContext`, `InstrumentParameterUncertainty`, and `PluckedStringFrequencyUncertainty` | Exact-head source tests plus [CI](https://github.com/TrentBest/TheSingularityWorkshop.SingularitySFX/actions/runs/50428869595) and [Sith Policy](https://github.com/TrentBest/TheSingularityWorkshop.SingularitySFX/actions/runs/50428869568) | `a8cdb63408c8a4599f011348ea9d689b80e5b73332894010bdcfd2083533ffea` |
| Recording, real-time playback/scheduling, multichannel processing, room-acoustics simulation, or device adapters | Not implemented | — | No implementation/test evidence | — |

## Visual and audio ownership

- **Visualization source / owner:** Visualize owns visualization and scene resource realization.
- **Rendering source / owner:** Renderer owns observer-relative rendering policy and representations.
- **Audio or score source / owner:** SingularitySFX owns sound generation and DSP; Experiences owns score/performance intent; Physics owns physical source/listener propagation calculations.
- **Asset provenance and approval:** CreatorNetwork owns creator-project asset references, rights/provenance declarations, immutable revisions, and publication.
- **Fallback when an optional provider is unavailable:** Keep offline rendering and artifact inspection usable; show playback or spatialization as unavailable rather than simulating a production device path.
- **Unverified integrations that must not be implied:** Real-time device I/O, recording/capture, spatial audio, measured venue responses, production Physics waveform propagation, or hosted CreatorNetwork publishing.

## Status and visitor handoff

- **Build status source:** [SingularitySFX CI](https://github.com/TrentBest/TheSingularityWorkshop.SingularitySFX/actions/workflows/ci.yml)
- **Test status source:** [SingularitySFX CI](https://github.com/TrentBest/TheSingularityWorkshop.SingularitySFX/actions/workflows/ci.yml)
- **Pages artifact / workflow evidence:** [Pages Artifact run](https://github.com/TrentBest/TheSingularityWorkshop.SingularitySFX/actions/runs/50428869866), [CI run](https://github.com/TrentBest/TheSingularityWorkshop.SingularitySFX/actions/runs/50428869595), and [Sith Policy run](https://github.com/TrentBest/TheSingularityWorkshop.SingularitySFX/actions/runs/50428869568) all completed successfully at exact source revision `a8cdb63408c8a4599f011348ea9d689b80e5b73332894010bdcfd2083533ffea`. The Pages workflow has a manual `workflow_dispatch` gate on `development` requiring explicit `deploy: true`, delegated to the pinned shared CiAi deployment workflow. The gate is implemented; it has not been invoked.
- **Known limitations:** Offline mono float32 only; sine, additive harmonic, and seeded uniform-noise sources with reusable pitch-independent harmonic spectra; bounded envelope/gain/tremolo and four biquad filter types; an immutable ordered offline `SignalProcessorPipeline`; mono PCM16 output. No editable/general synthesis graph, sample recording, real-time scheduling, playback device adapter, multichannel format, validated venue/room acoustic model, or production authorization.
- **Next meaningful action for the visitor:** Inspect a reproducible offline signal chain and compare source parameters, processor behavior, and final artifact digest.
- **Related repository handoffs and why they matter:** CreatorNetwork owns project revisions and publication; Physics owns physical propagation; Experiences owns performance intent; StoryBuilder owns shared narrative continuity and destination placement.

## Acceptance record

- [ ] Opening explains the sound domain's actual capabilities.
- [ ] Skip and Replay are available.
- [ ] Essential meaning survives sound-off and reduced-motion settings.
- [ ] Navigation model is introduced before required interaction.
- [ ] Controls invoke the tested core or are clearly marked planned.
- [x] Status and source evidence are linked.
- [x] Live, simulated, illustrative, and planned capabilities are distinguished in this brief.
- [ ] Return-to-Workshop path works.
- [x] Owning repository .NET 10 CI, Sith Policy, and Pages artifact validation passed at exact source revision `a8cdb63408c8a4599f011348ea9d689b80e5b73332894010bdcfd2083533ffea` (runs linked above).

**Reviewed by repository owner:** Pending
**Review date (UTC):** Pending
**Latest validated source checkpoint:** `a8cdb63408c8a4599f011348ea9d689b80e5b73332894010bdcfd2083533ffea` — .NET 10 CI, Sith Policy, and Pages artifact validation all passed.
**Outstanding decisions:** StoryBuilder canonical destination/route/scene/beat/map/return IDs; cinematic/immersive experience and return path; source/instrument expansion; general processing graph; recording/device adapters; channel layouts; acoustic-space model and licensed measurement data.


## New composition primitive — 2026-12-17

The offline signal-processing slice now includes `SignalProcessorPipeline`: a fixed ordered sequence of named transformations. It snapshots and validates stage identities, enforces stable sample rate/channel/frame dimensions at every boundary, and reports the failing stage while retaining the original exception, including outer and nested stage identities when pipelines are composed. Its tests cover declared order, repeatability, input immutability, duplicate/empty-stage rejection, dimension invariants, and nested failure attribution. This is not a general-purpose editable DSP graph, real-time scheduler, plugin host, or streaming engine. The initial pipeline implementation at `a15bce311a2c4305e6ebca691d403de4bfd553908ca27dac8f4ed1fd9f13bad4` passed exact-head .NET 10 CI and Sith Policy; the nested-failure enhancement passed exact-head CI and Sith Policy at `e59f902370ee9a0c63d4ce9821bf641c671285f883f7f2814515c39a5ebc1947`.


## New source model — 2026-12-17

`HarmonicToneRenderer` adds bounded additive harmonic synthesis: one fundamental plus an explicit, snapshotted collection of harmonic partials with individual amplitude and phase. Harmonic numbers are unique positive integers; every partial frequency must remain strictly below Nyquist; partial amplitudes must sum to no more than one before the master amplitude is applied. The renderer does not normalize or clip. Focused tests cover deterministic composition, peak bounds, collection snapshotting, Nyquist rejection, duplicate harmonics, invalid amplitude totals, empty/null partials, and non-finite phase. Exact-head .NET 10 CI and Sith Policy passed at `5b88c87a2e231cddadadb2855dae79cbbb7f635c1e6015178e42b991193e80e0`.


## Seeded noise source — 2026-12-17

`SeededNoiseRenderer` adds bounded offline mono uniform-noise synthesis using an explicit non-zero 32-bit seed and the xorshift32 recurrence. Identical requests produce the same sequence; distinct seeds are tested to produce distinct sequences. The generator is deterministic but not cryptographic, and no spectral shaping or real-time source scheduling is claimed. Exact-head .NET 10 CI run `49981651187` and Sith Policy run `49981651157` both passed at source revision `dcfec5ccfc0e3b1f5c99f9522e86c30ba0fe8b6d9e2b45dc7b82ff8339e0ae64`.


## Reusable source definition — 2026-12-17

`HarmonicInstrumentDefinition` separates a reusable, named, pitch-independent harmonic spectrum from a particular note/render request. Construction validates a non-empty name, non-empty spectrum, unique positive harmonic numbers, finite partial amplitudes/phases, and a total partial amplitude no greater than one. It snapshots the caller's collection and exposes it read-only. `CreateRenderRequest` applies the same spectrum to caller-selected sample rate, fundamental pitch, duration, and master amplitude; the renderer still performs pitch-dependent Nyquist validation. This is not a global preset registry, persistence/versioning service, or instrument-performance engine. Focused tests cover collection ownership, read-only exposure, reuse at distinct pitches, and invalid definitions. Exact-head .NET 10 CI and Sith Policy passed at `5b88c87a2e231cddadadb2855dae79cbbb7f635c1e6015178e42b991193e80e0`.


## Linear swept-sine excitation — 2026-12-17

`SweptSineRenderer` adds an offline mono linear-frequency sweep with explicit start and end frequencies, duration, amplitude, and initial phase. Its phase is calculated by integrating the linearly changing instantaneous frequency, so ascending and descending sweeps share one defined model. Both frequency endpoints must be finite, positive, and strictly below Nyquist; duration and amplitude use the bounded source contracts. The renderer creates an excitation signal only: it does not measure a response, identify a system, infer a room model, or claim acoustic validation. Focused tests cover frame metadata, amplitude bounds, deterministic repeatability, ascending/descending sweeps, silence, and invalid requests. Exact-head .NET 10 CI run `50198441682` and Sith Policy run `50198441750` both passed at source revision `505099a5a86d8dca8eab03ba45508cb36d1d057b899769d7d6996f54714c4235`.


## Pages preview status

- **Repository artifact:** `site/index.html` plus `site/assets/signal-foundry.css` and `site/assets/signal-foundry.js` provide a responsive static Signal Foundry preview with accessible stage selection and explicit implementation boundaries.
- **What is interactive:** visitors select one of five signal-chain stages to inspect its purpose, implementation status, owning domain, and limitations. This includes an explanatory stage inspector and a browser-side reference renderer that produces a downloadable PCM16 WAV plus SHA-256 digest after an explicit click. It does not invoke the .NET core, claim byte-identical output, or play audio.
- **Validation and publication:** `scripts/validate_pages.py` checks local routes, assets, and HTML fragments. `.github/workflows/pages.yml` validates/packages on pushes and pull requests. Public publication is available only through a manual `workflow_dispatch` on `development` with `deploy: true`, delegated to the pinned shared CiAi Pages deployment workflow. The gate is implemented; no public deployment is claimed.
- **StoryBuilder canon:** Signal Foundry is proposed as a distinct specialist destination, not a room inside Creator Exchange. Canonical place/destination, route, scene/beat, map placement, and return passage remain pending StoryBuilder assignment. Do not mint parallel narrative IDs here.
- **Build provenance:** each Pages artifact, CI, and Sith Policy run records the exact source revision in GitHub Actions. Consult the linked run before making a current-pass claim; no public deployment is implied.


The plucked-string definition may include optional measurement context and parameter-specific standard uncertainties. `PluckedStringFrequencyUncertainty` propagates the declared independent standard uncertainties in speaking length, tension, and linear density through a first-order ideal-string approximation; it returns no estimate when any required input uncertainty is absent. This does not estimate solver discrepancy, correlated-input effects, or acoustic fidelity.


## Current integration and publication checkpoint — 2026-12-18

This section supersedes older status statements above where historical entries conflict with the current repository state.

- **Current source checkpoint:** `a8cdb63408c8a4599f011348ea9d689b80e5b73332894010bdcfd2083533ffea`. Exact-head .NET 10 CI, Sith Policy, and Pages artifact validation all passed. The latest documentation-only follow-up is also validated; see the linked workflow runs in Status and visitor handoff.
- **Pages workflow:** artifact validation/package runs on ordinary pushes and pull requests. A separate manual deployment job is gated to `workflow_dispatch`, `development`, and explicit `deploy: true`, then delegates to the pinned shared CiAi workflow. No deployment has been requested or claimed.
- **Visitor experience:** the current static site is a truthful domain preview, not the requested first-person FPS destination. Public deployment remains gated until a Workshop-owned first-person scene is implemented, tested, accessible, and independently verified.
- **Interaction/rendering integration:** FSM_UserIO's `FirstPersonInteractionHostSample` is a compile-verified semantic host example for separate move/look/inspect intents; it is not a browser input adapter. Visualize's `SoldierField/WebGpuRunner` exposes a validated observer snapshot API and a Workshop-owned WebGPU scene; it does not yet supply SFX-specific first-person navigation or pointer-ray interaction. These are integration references, not a completed SFX runtime.
- **Bunnies comparison:** the inspected Bunnies page currently starts its animation loop on page load, while its Enter control only dismisses the overlay and requests pointer lock; its current page also imports Three.js externally. SingularitySFX will not copy that lifecycle or rendering dependency. Its own lifecycle must make initialization, visitor entry, simulation start, pause/focus loss, and teardown explicit.
- **CreatorNetwork:** the updated source pin and exact-head validation passed at CreatorNetwork revision `7215f8fefc94154c3de4c5a3e53bbadc64068c5a`. The verified scope remains offline WAV to local immutable project revision and digest read-back; live performance capture and hosted publication are not implied.
- **StoryBuilder:** StoryBuilder retains ownership of canonical destination/place, route, scene/beat, map placement, and return passage identities. The SFX experience brief remains a proposal until those identities are assigned.
- **Governance:** work remains on `development`; no master changes, branch mutations, NuGet publication, or public Pages deployment were performed.


## First-person navigation implementation checkpoint — 2026-12-18

The repository now contains a tested browser-side navigation consumer boundary in `site/assets/signal-foundry-navigation.mjs`, with coverage in `tests/browser/signal-foundry-navigation.test.mjs`. It preserves the FSM_UserIO sample's separate move/look/inspect intent names and declared payload schema identifiers, but it is explicitly a consumer-owned browser envelope—not the C# `SemanticInteraction` type, a change to FSM_UserIO core, or a device adapter. The host-side state model implements yaw-relative movement, normalized diagonals, independent look, full yaw wrap, bounded pitch, 100 ms suspended-frame delta cap, bounded presentation navigation, proximity-gated station inspection, neutral source-release input, and fail-closed payload validation.

Both .NET CI and Pages artifact workflows now execute the Node.js contract tests; Pages also syntax-checks the module and includes the browser tests in its path filter. See [First-person navigation boundary](FIRST_PERSON_NAVIGATION_BOUNDARY.md). This is meaningful input/state groundwork, but it is not yet connected to a rendered 3D scene, pointer ray/hit testing, Visualize observer API, collision, Physics locomotion, MyVR, or public Pages. The next integration remains Host/FSM_UserIO semantic input → host-owned visitor state → Visualize observer snapshot, with Renderer policy and Physics retaining their responsibilities.


## Visualize browser frame integration checkpoint — 2026-12-19

The earlier reference to the SoldierField observer API as the next SFX renderer integration is superseded. Visualize `development` now has a separate reusable `visualize.browser-submission.v1` path: C# `VisualizerFrameSubmissionExporter` → immutable browser decoder → Visualize-owned one-indexed-draw WebGPU backend. At reviewed Visualize revision `6115fb538fe4a681d00831edcd5b063d8725b70d`, exact-head CI includes a headless Chromium/SwiftShader browser draw and captured canvas pixel artifact. The software adapter evidence does not establish physical-GPU behavior or performance.

SingularitySFX now has `site/assets/signal-foundry-view.mjs`, a tested host-side adapter from its move/look visitor state to Visualize's row-major `observerPosition`, `viewMatrix`, and `projectionMatrix` frame fields. It does not duplicate the Visualize decoder/backend or claim a rendered SFX frame. The backend's current one-command/no-depth/no-instancing limits are documented in `docs/VISUALIZE_BROWSER_FRAME_INTEGRATION.md`.

Next: create an SFX-owned instrument/station scene through the Visualize C# frame/resource contracts, export the actual envelope with source and semantic entity/part provenance, then consume it through the pinned Visualize browser backend. Do not hand-author a fake live frame or claim the .NET SFX engine is running in the browser. StoryBuilder canonical destination/place, route, scene/revision/beat, map placement, and return passage remain pending StoryBuilder assignment; no local canonical IDs are minted.


## Multitrack composition checkpoint — 2026-12-18

The core now has a first executable, offline composition operation: immutable sample-aligned AudioArrangement snapshots contain uniquely identified mono clips with exact start-frame offsets, linear gain, and stereo pan. OfflineStereoMixer renders the arrangement as deterministic stereo float32 by equal-power panning and additive overlap. The mixer preserves source signals and does not clip, normalize, limit, resample, align waveforms, play audio, or mutate original takes.

**Visitor-facing opportunity:** after recording or importing takes (future Host/CreatorNetwork integration), the creator can place a guitar phrase, drum part, keyboard layer, or agent-performed stem on a shared timeline; move/duplicate/trim through non-destructive edit operations; audition alternative balances and pans; compare mixes; and choose a direction. Hermit should be able to generate candidate arrangements from creator intent, explain what changed, preserve the original takes, and refine from selection/correction. The current implementation proves only the core clip placement, gain/pan and stereo summing operation—not timeline editing, persistence, playback, track automation, splice UI, or agent performance.

**Domain ownership:** Experiences authors musical parts, score, arrangement intent, tempo and cues. SingularitySFX owns offline sample-domain processing and mix rendering. Host owns device capture and playback lifecycle. CreatorNetwork owns creator projects, immutable takes/revisions, rights/provenance and publication. StoryBuilder owns canonical destinations, routes, scenes/beats and visitor continuity; this brief assigns no canonical IDs.


## StoryBuilder coordination — 2026-12-18

Canonical narrative and visitor-route coordination is tracked in [StoryBuilder issue #61 — The Signal Foundry and Virtual Recording Campus](https://github.com/TrentBest/StoryBuilder/issues/61). StoryBuilder owns canonical destination/place/route/scene/beat identities and the Workshop return passage; this repository must not mint parallel canonical IDs. The handoff connects [SingularitySFX #4](https://github.com/TrentBest/TheSingularityWorkshop.SingularitySFX/issues/4), [SingularitySFX #5](https://github.com/TrentBest/TheSingularityWorkshop.SingularitySFX/issues/5), the verified offline artifact path into [CreatorNetwork](https://github.com/TrentBest/TheSingularityWorkshop.CreatorNetwork), and Hermit's creator-assistant work in [Hermit #13](https://github.com/TrentBest/TheSingularityWorkshop.Hermit/issues/13).

The Signal Foundry is the first proposed destination; the Virtual Recording Campus is a staged future district. The browser reference render, offline .NET pipeline, local CreatorNetwork integration, first-person navigation boundary, and future Workshop-stack 3D scene must remain separately classified. No live audio device, production capture/playback, calibrated venue simulation, full orchestra, or public deployment may be implied without exact evidence.


## Exact-head verification refresh — 2026-12-18

The current owner-maintained brief was checked against the `development` checkpoint that includes StoryBuilder coordination issue #61: [commit `733b39216464433eb301d597e092976d386b9fc63e3e39fbeea93337023ffcef`](https://github.com/TrentBest/TheSingularityWorkshop.SingularitySFX/commit/733b39216464433eb301d597e092976d386b9fc63e3e39fbeea93337023ffcef). At that exact source revision:

- [SingularitySFX CI #50445950812](https://github.com/TrentBest/TheSingularityWorkshop.SingularitySFX/actions/runs/50445950812) completed successfully.
- [Sith Policy #50445950770](https://github.com/TrentBest/TheSingularityWorkshop.SingularitySFX/actions/runs/50445950770) completed successfully.
- [Pages Artifact #50445951163](https://github.com/TrentBest/TheSingularityWorkshop.SingularitySFX/actions/runs/50445951163) completed successfully.

These results validate the tested source/build and Pages artifact workflow at that checkpoint. They do not establish a public Pages deployment, live device capture/playback, calibrated venue simulation, or a first-person Workshop-stack scene. StoryBuilder issue #61 remains the canonical narrative handoff; destination and return-passage IDs remain StoryBuilder-owned.


## Consumer-owned Visualize export bridge — 2026-12-19

The next technical bridge is being coordinated with Visualize in [issue #65](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/issues/65). Visualize's root project is intentionally non-packable and has workspace-aware FSM_API/MicroBundleDomain project dependencies; its current exporter proof builds inside Visualize's own multi-repository CI workspace. SFX will keep its core independent and add a separately scoped consumer proof only when the minimum source-checkout/build recipe is reproducible. The target is an actual .NET SFX spectrum result driving Visualize geometry/material/frame data, exported by the C# frame exporter, then validated and manifested by Visualize's browser decoder/backend. The browser Analyze station remains an independent reference calculation until this bridge is proven; it must not be presented as live .NET output.


## Frequency-band analysis milestone — 2026-12-19

The offline analysis bench now has a second impulse-response view: `FrequencyBandEnergyDecayAnalyzer` computes independently filtered, backward-integrated decay curves for caller-selected center frequencies. Each band exposes its cutoffs, total filtered energy, original frame count, and explicit decimation stride. The current filter design is an implementation-defined Butterworth high-pass/low-pass cascade, not a standards-certified measurement filter bank. The result is descriptive and does not estimate RT60/EDT, validate a real venue, or replace Physics propagation.

**Visitor-facing opportunity:** let a visitor compare a synthetic response's broad-band decay against selected low/mid/high bands, inspect the filter limits and point stride, and understand why one room response can behave differently across frequency. Keep every specimen labelled synthetic until rights-cleared measurements and calibration evidence are available. StoryBuilder continues to own the station's canonical destination/route/scene/beat/map/return identities; this repo creates none.
