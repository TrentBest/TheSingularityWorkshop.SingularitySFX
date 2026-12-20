# SingularitySFX — the Workshop sound domain

[![CI](https://github.com/TrentBest/TheSingularityWorkshop.SingularitySFX/actions/workflows/ci.yml/badge.svg?branch=development)](https://github.com/TrentBest/TheSingularityWorkshop.SingularitySFX/actions/workflows/ci.yml) [![Sith Policy](https://github.com/TrentBest/TheSingularityWorkshop.SingularitySFX/actions/workflows/sith-policy.yml/badge.svg?branch=development)](https://github.com/TrentBest/TheSingularityWorkshop.SingularitySFX/actions/workflows/sith-policy.yml) [![Pages Artifact](https://github.com/TrentBest/TheSingularityWorkshop.SingularitySFX/actions/workflows/pages.yml/badge.svg?branch=development)](https://github.com/TrentBest/TheSingularityWorkshop.SingularitySFX/actions/workflows/pages.yml)

**Branch policy:** `development` is the active implementation lane; `master` remains the inherited baseline and is not modified by ongoing work.

SingularitySFX is the Workshop's specialist sound domain. It makes sound a first-class, inspectable creative and simulation medium—not a collection of playback calls or opaque preset wrappers.

Its scope joins two complementary studios:

- **Precision recording and synthesis:** explicit, deterministic parameter models for sources, envelopes, modulation, granular/micro-sound construction, signal shaping, and repeatable renders.
- **Performance venues and volumetric acoustics:** reusable descriptions of physical spaces, measured acoustic responses, geometry/material behavior, reflections, absorption/diffusion, and source-to-listener propagation.

The domain owns sound-source/instrument models, synthesis and DSP, acoustic-space semantics where they are not physical simulation, recording/mix processing contracts, and finalized sound outputs. It does not own Experience composition, world geometry, physical propagation authority, host device lifecycle, creator project revisions, or publication/distribution.

## Long-range domain direction
Live instrument capture, waveform-to-note transcription, and composition from recorded takes are specified in [Live performance capture and musical transcription](docs/LIVE_PERFORMANCE_CAPTURE_AND_TRANSCRIPTION.md). This is an implementation plan: host-owned audio acquisition and SFX-owned capture and musical transcription are not yet implemented. A first circular struck-membrane source model, versioned instrument definition, and sample-frame control consumer now provide a bounded percussion foundation; a complete drum kit and additional percussion families remain future work, alongside direct-input and microphone-based capture.


The next major domain expansion is the **Virtual Recording Campus**: reusable recording environments, ensemble/performance composition, microphone/receiver rigs, measured venue responses, multichannel takes, and reproducible A/B comparisons. The architecture and staged ownership boundaries are defined in [Virtual Recording Campus architecture](docs/VIRTUAL_RECORDING_CAMPUS_ARCHITECTURE.md). The performer-driven instrument chain—gesture/control mapping, physical excitation, instrument response, radiated source and receiver contribution—is specified in [Instrument performance and acoustic source models](docs/INSTRUMENT_PERFORMANCE_MODEL.md). The ideal-string modal pluck and first-order circular struck-membrane model are the first two executable instrument-family approximations. `PluckedStringControlRenderer` and `StruckMembraneControlRenderer` consume normalized sample-frame controls to trigger deterministic, overlapping plucks and strikes; each family has a revisioned, schema-versioned instrument definition with explicit parameter provenance. Gesture capture, device-to-control calibration/mapping, continuous control interpolation, calibrated radiation, bridge/body coupling, and additional instrument families remain staged work. This is a roadmap, not a claim that venue simulation, orchestral rendering, multichannel recording, or device playback is already implemented. Track delivery in [issue #5](https://github.com/TrentBest/TheSingularityWorkshop.SingularitySFX/issues/5).

## Current implementation

The first executable vertical slice now exists on `development`, including bounded FFT spectrum analysis alongside targeted modal projection:

- `SingularitySFX.Core` is a host-independent .NET 10 library.
- `SineToneRenderer` renders bounded offline mono float32 sine signals from explicit sample rate, frequency, duration, amplitude, and initial phase.
- `HarmonicToneRenderer` renders additive harmonic sources from an explicit fundamental and a snapshotted set of partials, each with harmonic number, amplitude, and phase. It rejects duplicate harmonics, partials at/above Nyquist, non-finite parameters, and partial-amplitude sums above one; it does not normalize or clip.
- `SweptSineRenderer` produces bounded offline mono float32 linear-frequency sweeps from explicit start/end frequencies, duration, amplitude, and initial phase. It integrates the linearly changing instantaneous frequency to calculate phase; both endpoints must remain strictly below Nyquist. This is an excitation stimulus, not an acoustic measurement or system-identification result.
- `SeededNoiseRenderer` produces bounded offline mono float32 uniform-noise signals from an explicit non-zero 32-bit seed using a specified xorshift32 recurrence; identical requests are repeatable, distinct seeds produce distinct sequences, and the generator is not cryptographic.
- `PerformanceControlStream` defines an immutable, versioned, per-instrument sequence of normalized control changes on an explicit sample-frame timebase. Events retain instrument identity/revision, named control semantics, declared units, finite values, deterministic sequence ordering, and a bounded frame range. It is an SFX consumption contract—not raw hand/head/foot tracking, gesture capture, coaching, or device input. `PluckedStringControlRenderer` currently consumes `pluck.position` (unit `1`), `pluck.displacement` (unit `m`), `pluck.amplitude` (unit `1`), and `pluck.trigger` (unit `1`, 0 or 1). Values persist until changed; same-frame events apply by sequence, so a control update must precede its trigger. Each trigger adds a deterministic ideal-string response at its exact frame, including overlap with earlier tails. Unsupported controls or units fail explicitly.
- Focused ideal-string tests also check modal projections against analytical behavior: a centered pluck suppresses even modes, and quadrupling tension doubles the fundamental. These are internal model-consistency checks, not measurements of a physical instrument.
- `PluckedStringInstrumentDefinition` is an immutable, schema-versioned physical parameter set with stable instrument identity/revision, SI-unit string parameters, default pluck controls, and explicit estimated/measured/calibrated provenance. Only the currently supported schema version is accepted (unknown older or newer versions fail closed). The stream-driven renderer requires the stream's instrument identity and revision to match the supplied definition; measured/calibrated parameters require a provenance reference. This metadata describes parameter evidence, not proof that the ideal-string solver is a calibrated acoustic replica.
- `PluckedStringRenderer` adds a deterministic ideal-string modal source model driven by explicit performer pluck position/displacement and SI-unit speaking length, tension, and linear density. Its modal frequencies follow the ideal flexible-string equation; pluck position shapes modal excitation and mode-dependent exponential decay shapes the tail. Output is dimensionless relative displacement—not calibrated sound pressure—and the model intentionally omits bridge/body coupling, nonlinear stiffness, dispersion, and radiation.
- `StruckMembraneRenderer` adds a deterministic first-order circular-membrane modal source model with fixed-edge Bessel-mode frequencies, radial/angular strike position, sample-frame-timed multiple hits, and mode-dependent decay. Its inputs use membrane radius, tension per unit length (N/m), and areal density (kg/m²). Output is dimensionless relative displacement—not calibrated pressure. It is a struck-membrane foundation, not a complete drum kit: cymbal/metal plate response, snare-wire behavior, shell coupling, brushes, detailed contact mechanics, measured radiation, and kit-specific instrument definitions remain future work.
- `StruckMembraneInstrumentDefinition` provides a schema-versioned, revisioned membrane parameter set with estimated/measured/calibrated provenance. `StruckMembraneControlRenderer` consumes the same normalized `PerformanceControlStream` contract using persistent radial strike position, angle, amplitude, and exact-frame trigger controls. It verifies instrument identity/revision, applies same-frame events in sequence order, supports repeated overlapping strikes, and fails closed for unknown controls/units/ranges. This is an offline membrane consumer, not a full drum-kit or live performance engine.
- `HarmonicInstrumentDefinition` is a reusable, pitch-independent named spectrum. It validates and snapshots unique positive harmonic partials, exposes the spectrum read-only, and creates independent note requests at caller-selected pitches, durations, and master amplitudes. It is a value definition, not a global preset registry or instrument-performance engine.
- `LinearAdsrEnvelopeProcessor` applies an explicit linear attack/decay/sustain/release gain curve to an existing offline signal without mutating the input or changing its frame count.
- `LinearGainProcessor` applies a finite, non-negative linear amplitude ratio, preserves signal metadata and frame count, does not mutate its input, and leaves clipping/quantization to the selected output encoder.
- `TremoloProcessor` applies deterministic sinusoidal amplitude modulation with explicit rate, depth, and phase; its unipolar gain range attenuates without amplifying, preserves metadata/frame count, and does not mutate its input.
- `LowPassFilterProcessor` applies a second-order low-pass biquad with cutoff in hertz and dimensionless Q (default Butterworth Q = 1/√2); it validates cutoff below Nyquist and Q in (0, 20], preserves signal dimensions, rejects non-finite output, and leaves float output unclipped.
- `HighPassFilterProcessor` applies the complementary second-order high-pass biquad with the same cutoff/Q contract; tests verify low-frequency rejection, high-frequency passband, determinism, and input immutability.
- `BandPassFilterProcessor` applies a second-order band-pass biquad using the constant-0-dB-peak-gain form; its center frequency must be below Nyquist and Q is in (0, 20]. Tests verify center-frequency unity response, off-center attenuation, determinism, metadata preservation, and input immutability.
- `NotchFilterProcessor` applies a second-order notch biquad with an explicit center frequency and dimensionless Q; it preserves sample rate/frame count, rejects invalid parameters and non-finite output, and does not mutate input. Focused tests cover center rejection, passband preservation, determinism, and validation.
- `SignalProcessorPipeline` composes named, ordered offline transforms into an immutable processing sequence. It snapshots stage order, rejects duplicate/invalid identities, preserves sample rate/channel/frame dimensions at every stage boundary, and reports the failing stage identity while retaining the original exception, including nested-pipeline context. It is a composition primitive, not a real-time graph, scheduler, or plugin host.
- `SingularitySFX.Core.Acoustics` now defines versioned venue profiles, fidelity classifications, provenance and measurement-set metadata, metre-based coordinate frames, immutable microphone/receiver rigs, and reproducible recording-session manifests. Measured profiles require a measurement set; embedded data must explicitly permit redistribution and derivative works. These are validated metadata contracts, not yet a room-response renderer or recording engine.
- `AcousticImpulseResponse` and `OfflineConvolutionRenderer` add a bounded mono FIR response-application slice. The renderer requires matching sample rates, snapshots finite response samples, preserves alignment, and emits the complete convolution tail without normalization or resampling. Synthetic tests cover identity, delay/tail, and validation; this is not multichannel room simulation or a Physics propagation solver.
- `Pcm16WaveEncoder` converts the rendered signal to a mono PCM16 RIFF/WAVE artifact with canonical little-endian headers and a SHA-256 content digest.
- Input limits reject unsupported sample rates, non-finite values, invalid amplitudes, frequencies at/above Nyquist, and durations outside the bounded render window. Envelope and gain stages reject invalid parameters and non-finite float32 output.
- Focused tests cover versioned performance-control stream ordering, frame bounds, identity, units, immutable snapshots, render metadata and repeatability, amplitude bounds, silence, ascending/descending swept-sine requests and validation, additive harmonic composition, harmonic Nyquist/identity/amplitude validation, partial-list snapshotting, reusable instrument spectrum ownership, multi-pitch request creation, invalid instrument definitions, plucked-string determinism, string-parameter response, analytical fundamental-frequency shift under tension change, even-mode suppression for a centered pluck, pluck-position spectral variation, displacement scaling, decay behavior, physical-parameter validation, control-driven pluck timing, same-frame event order, overlapping repeated plucks, silence without triggers, unit/control validation, and sample-rate compatibility, sample-aligned signal comparison metrics and mismatch validation, Hann-windowed FFT spectrum bins, amplitude correction, zero padding, transform bounds, and invalid input validation, invalid parameter rejection, envelope stage behavior and input immutability, linear gain/attenuation/amplification, low-pass, high-pass, band-pass, and notch frequency response, ordered pipeline execution, nested stage-specific failure reporting, deterministic output, PCM16/WAVE header fields, full-scale quantization, and stable artifact digests.
- CreatorNetwork's source-pinned integration test exercises the real renderer → ADSR envelope → PCM16 encoder → local media upload → immutable project revision → independent digest read-back path. Its host access policy and owner scope are test fixtures, not production authentication or authorization. The exact source revision is pinned in CreatorNetwork CI.
- `.github/workflows/ci.yml` runs the .NET 10 test project on pushes and pull requests.

This remains a deliberately bounded offline synthesis-and-encoding slice with a small set of independently testable processors—not a DAW, recording engine, general synthesis graph, full DSP suite, spatial renderer, venue simulator, or production device adapter. Repeatability is verified for identical requests in the same test environment; cross-runtime bit-identical floating-point output is not claimed. No audio file capture, persistent asset store, live playback, or real-time scheduling is implemented.

`PluckedStringFrequencyUncertainty` propagates independent small standard uncertainties in speaking length, tension and linear density to the ideal-string fundamental and selected modal frequencies. Modal uncertainty scales with the positive integer mode number in this ideal model. Incomplete parameter uncertainty returns no estimate; correlated-input effects, solver discrepancy and acoustic fidelity are not represented.\n\nThe exact CreatorNetwork artifact-to-project-revision proof, dependency pin, checkpoint-specific CI evidence, trust boundary, and next integration gates are recorded in [CreatorNetwork integration evidence](docs/CREATORNETWORK_INTEGRATION.md). This is a local test-host proof, not production authorization or public media hosting.

## Domain boundaries across the Workshop

| Area | Owner | Boundary |
|---|---|---|
| Instrument/source models, synthesis, DSP, sound-effect generation | **SingularitySFX** | Turns explicit excitation and authored parameters into a source signal or finalized sound artifact. |
| Score, phrase, ensemble, performance plan, Experience identity and visitor journey | **Experiences** | Authors what is performed and how sound capabilities are composed; does not claim an audio engine. See [Sound Experiences](https://github.com/TrentBest/TheSingularityWorkshop.Experiences/blob/development/experiences/Sound/README.md) and [Mathematical Instruments](https://github.com/TrentBest/TheSingularityWorkshop.Experiences/blob/development/experiences/Sound/MATHEMATICAL_INSTRUMENTS.md). |
| Physical propagation, source/listener geometry, acoustic path calculations | **Physics** | Owns validated physical calculations. Its current acoustic world model describes a free-field observation baseline and other staged targets; it is not yet a waveform room-acoustics engine. See [Physics Acoustic World Model](https://github.com/TrentBest/TheSingularityWorkshop.Physics/blob/development/docs/ACOUSTIC_WORLD_MODEL.md). |
| Experience composition and MicroBundle identity/lifecycle | **Experiences / MicroBundleDomain / FSM_COS** | Compose and resolve versioned capabilities; do not duplicate synthesis or acoustic solvers. |
| Device capture/output, scheduling, permissions, application lifecycle | **Host adapters** | Bind specialist output to actual devices under explicit host authority. |
| Creator projects, immutable revisions, finalization handoff, publication and distribution | **CreatorNetwork** | Owns creator workflow and provenance of finalized artifacts; consumes audio output without reimplementing the engine. |
| Story canon, narrative destinations, scene/beat/route identities | **StoryBuilder** | Owns canonical visitor journey; does not own audio implementation. |

The signal chain stays explicit:

```text
performance intent / event
        ↓
excitation + instrument model       (SingularitySFX)
        ↓
emitted source signal               (SingularitySFX)
        ↓
amplitude envelope / signal shaping (SingularitySFX)
        ↓
physical propagation / reception    (Physics, where implemented)
        ↓
mix / monitoring / device output    (host and specialist output adapters)
        ↓
finalized audio artifact             (handed to CreatorNetwork)
```

A note event is not a waveform. An instrument model is not a room. A room-pressure or propagation result is not a speaker output. A sound Experience manifest is not an executable sound provider. Keep these stages separately testable and replaceable.

## Next implementation sequence

1. Connect host-captured body/controller motion through an explicit calibration and instrument-mapping boundary into the versioned `PerformanceControlStream`; add deterministic interpolation/hold semantics and instrument-family consumers before claiming continuous performance. Extend the ideal-string model with measured/calibrated string and bridge/body behavior, then extend the existing struck-membrane foundation and add independently validated bowed-string and other instrument families. The current plucked-string model is a deliberately bounded first approximation, not a complete guitar/violin model. Grow source authoring from reusable instrument spectra and swept-sine excitation toward explicitly modeled excitation and performance variation; keep note/render requests separate from instrument identity and avoid a global preset registry until persistence/versioning has an owner.
2. Grow the fixed offline pipeline only where processor input/output semantics, metadata invariants, and failure attribution remain explicit; introduce editable graph semantics only with a separately tested graph model.
3. Expand filter response/phase characterization and add processor-specific response tests. The current low-pass, high-pass, band-pass, and notch biquads are a tested starter set, not a complete filter suite.
4. Add canonical signal metadata and additional encoded artifact boundaries (sample format, channel layout, sample rate, frame count, digest); keep creator revision ownership in CreatorNetwork.
5. Add recording/capture contracts separately from device-specific host adapters.
6. Add data-driven venue profiles and measurement references; verify source, license, attribution, and redistribution rights before including external datasets.
7. Integrate with Physics through explicit source/receiver/propagation contracts; do not reimplement physical calculations.
8. Expose parameters in a real studio UI only after the controls invoke the tested core.
9. Extend the existing CreatorNetwork integration proof from its test-only host policy to a separately reviewed trusted-host authentication/authorization contract; keep publication and creator revision ownership in CreatorNetwork.

## Verification and evidence rules

- A model or DTO is not an executable authoring operation.
- A generated test buffer is not a device-output integration.
- A venue profile is not validated acoustic simulation.
- A waveform screenshot is not proof of deterministic output.
- Every claimed operation needs tests and a reproducible example that records exact parameters, tool/version identity, output format, and digest.
- External impulse-response datasets and venue scans require source, license, attribution, and redistribution review before inclusion.
- Keep CPU/offline behavior as the first acceptance target; real-time GPU/device acceleration is a later adapter concern, not a core dependency.

## Related domain work

- [StoryBuilder Pages experience brief](docs/STORYBUILDER_EXPERIENCE_BRIEF.md)
- [CreatorNetwork](https://github.com/TrentBest/TheSingularityWorkshop.CreatorNetwork)
- [Experiences](https://github.com/TrentBest/TheSingularityWorkshop.Experiences)
- [Physics](https://github.com/TrentBest/TheSingularityWorkshop.Physics)
- [StoryBuilder](https://github.com/TrentBest/StoryBuilder)


## Signal Foundry Pages preview

A repository-owned visitor experience now lives in `site/`. It introduces the Signal Foundry as a specialist sound laboratory and includes an accessible stage inspector, a visitor-initiated browser reference renderer, and a separate .NET-to-Visualize WebGPU manifestation station. The reference renderer produces a downloadable mono PCM16 WAV and SHA-256 digest; it remains browser-side reference code, not the .NET assembly, byte-parity proof, or audio playback. The separate WebGPU station loads the actual .NET-generated spectrum frame and submits it through Visualize's pinned browser backend.

`.github/workflows/pages.yml` checks JavaScript syntax, validates local routes/assets/fragments, configures Pages metadata, and uploads a `github-pages` artifact. A separate manual `workflow_dispatch` deploy job is restricted to `development`, requires the explicit `deploy: true` input, and delegates the actual publication to the pinned shared CiAi Pages workflow. Pushes and pull requests only validate/package; they never deploy.


Instrument definitions can also carry optional measurement context (method, temperature, relative humidity, and setup description) and parameter-specific one-standard-deviation uncertainties in SI units. Missing context fields remain unknown rather than being inferred; uncertainty values are not tolerance limits. These evidence fields do not change the current ideal-string solver or claim acoustic calibration.


`ModalProjectionAnalyzer` now projects a rendered signal onto selected ideal-string mode frequencies derived from a versioned instrument definition. It applies a Hann window and reports the expected mode frequency, normalized projection magnitude, phase, and analysis timebase. This is a targeted-frequency projection—not a spectral peak search, mode-isolation guarantee, or proof of measured acoustic behavior; other components and finite-window leakage can contribute to the projection.

`SpectrumAnalyzer` adds a bounded one-sided magnitude spectrum using a Hann window and a radix-2 FFT. It reports DC-through-Nyquist bin frequencies and window-corrected sinusoidal peak-amplitude estimates, supports explicit power-of-two zero padding, and caps the transform at 1,048,576 samples. This is an offline spectrum estimate—not a calibrated measurement instrument, a spectrogram, or a peak-tracking/transcription system. See [Offline spectrum analysis](docs/SPECTRUM_ANALYSIS.md) for the window, normalization, bin, and bounds contract.


The ideal-string fundamental-frequency uncertainty helper propagates declared one-standard-deviation uncertainties in speaking length, tension, and linear density using a first-order independent-input approximation. It deliberately returns no estimate when any required uncertainty is missing and does not claim to quantify solver or acoustic-model error.


## Impulse-response energy decay analysis

`ImpulseResponseEnergyDecayAnalyzer` now computes a Schroeder-style backward-integrated energy decay curve from a bounded mono `AcousticImpulseResponse`. It reports one immutable point per frame with frame time and relative integrated-energy level, begins at 0 dB, remains non-increasing, and uses a finite -120 dB floor when remaining energy reaches zero. This complements `SpectrumAnalyzer`'s frequency-bin view with a time-domain energy-decay view. It is not an RT60/EDT estimator, octave-band analysis, calibrated venue measurement, or room solver; see [Impulse-response energy decay analysis](docs/IMPULSE_RESPONSE_ENERGY_DECAY.md).


## First-person navigation groundwork

A browser-side consumer navigation model now preserves separate FSM_UserIO-style move/look/inspect semantics, bounded yaw-relative movement, independent look, source-release cleanup, and proximity-gated station inspection. It is tested by Node.js in both CI and Pages artifact validation. This is a host-state contract, not yet a rendered FPS scene, Visualize observer integration, collision system, device adapter, or public deployment. See [First-person navigation boundary](docs/FIRST_PERSON_NAVIGATION_BOUNDARY.md) and the [StoryBuilder experience brief](docs/STORYBUILDER_EXPERIENCE_BRIEF.md).


## First-person and Visualize integration checkpoint — 2026-12-20

The browser-side navigation foundation retains separate move/look/inspect semantics and a tested camera handoff:

- `site/assets/signal-foundry-navigation.mjs` applies the consumer-owned semantic envelope to host-owned visitor state.
- `site/assets/signal-foundry-view.mjs` converts that state and viewport into the view/projection matrices expected by Visualize. This remains host camera math, not a renderer or GPU backend.
- The modules have focused Node contract tests and are checked by CI and Pages artifact validation.

The selected upstream manifestation path is Visualize's `visualize.browser-submission.v1` exporter/decoder/WebGPU backend at reviewed revision `57eae23c1b0e2844c7b8b09c69780fcd6a7a7e4a`. This revision supports ordered multi-command indexed and instanced draws, depth testing, opaque/transparent and single-/double-sided pipeline variants, and revision-aware geometry/instance buffer reuse. The host supplies and owns the WebGPU device and configured canvas context. Retained-image composition is not yet realized, and the browser geometry transport currently carries position XYZ only.

SFX now exports an actual .NET `SpectrumAnalyzer` result through Visualize's C# `VisualizerFrameSubmissionExporter.Export`. The Signal Foundry visitor site packages the exact generated envelope and pinned Visualize browser modules, and its explicit **Manifest .NET spectrum frame** action submits that frame to a visible WebGPU canvas. CI also opens this exact site in headless Chromium with SwiftShader/software WebGPU, checks SFX source/draw/index diagnostics, and captures a canvas PNG plus machine-readable evidence. This is software-adapter screenshot evidence—not physical-GPU validation, native GPU-buffer readback/hash comparison, or performance evidence.

The visitor experience is still a specialist domain preview with first-person navigation groundwork, not yet a fully walkable FPS campus or integrated live audio instrument. See [SFX → Visualize spectrum bridge](docs/SFX_VISUALIZE_SPECTRUM_BRIDGE.md), [Visualize browser frame integration](docs/VISUALIZE_BROWSER_FRAME_INTEGRATION.md), and [first-person navigation boundary](docs/FIRST_PERSON_NAVIGATION_BOUNDARY.md).

StoryBuilder continues to own canonical destination/place, route, scene/revision/beat, map placement, visitor continuity, and return-passage identities. Those IDs remain unassigned here. Pages publication remains owner-gated/manual; NuGet is frozen; `master` remains untouched.


## Sample-aligned multitrack composition — 2026-12-18

AudioArrangement snapshots immutable mono source clips on a shared sample-rate/frame timeline. Each AudioTrackClip carries a stable clip ID, source signal, exact start-frame offset, linear gain, and normalized stereo pan. OfflineStereoMixer renders those clips into a deterministic stereo float32 mix using equal-power panning and additive summing. It preserves source signals, does not overwrite takes, and deliberately does not clip, normalize, limit, resample, waveform-align, apply effects, or provide live monitoring. Inputs must share a sample rate; clip IDs are unique; the arrangement is bounded to 60 seconds and the supported sample-rate range. Tests cover sample offsets, equal-power center pan, gain, overlapping summation above full scale (proving no hidden clipping/normalization), deterministic repeat renders, source immutability, and invalid arrangements.

This is the first executable composition/mix operation, not yet a DAW: there is no persistent project/take store, editable timeline UI, multichannel source format, track automation, destructive splice operation, effect routing graph, playback device, or real-time engine. The intended Hermit workflow is to propose non-destructive arrangement edits, render alternatives, let the creator audition/select/refine, and preserve source takes plus edit provenance. Experiences continues to own musical score/parts/arrangement intent; SFX owns sample-domain clip mixing and audio processing; CreatorNetwork owns project revisions and publication; Host owns actual capture and playback devices.


## Frequency-band impulse-response analysis

`FrequencyBandEnergyDecayAnalyzer` adds caller-selected, independently filtered frequency-band decay curves for bounded mono impulse responses. It uses cascaded second-order Butterworth high-pass/low-pass sections, reports each band's center and cutoff frequencies plus total filtered energy, and computes backward-integrated relative-energy curves. Results preserve source frame/time coordinates while explicitly decimating long curves to a bounded point count. The analyzer is capped at 12 bands and 1,048,576 response frames. These are implementation-defined descriptive analysis filters, not standards-certified octave-band measurements, RT60/EDT estimates, calibrated venue measurements, or a room solver. See [Frequency-band energy decay](docs/FREQUENCY_BAND_ENERGY_DECAY.md).


## SFX → Visualize consumer bridge

A separate .NET 10 sample takes an actual `SpectrumAnalyzer` result, maps it to bounded indexed bar geometry, builds a Visualize frame, and exports it through `VisualizerFrameSubmissionExporter.Export`. The dedicated workflow checks out pinned Visualize/FSM_API/MicroBundleDomain revisions, validates the envelope with Visualize's immutable browser decoder, runs upstream backend contract tests, then launches the actual Signal Foundry site in headless Chromium/SwiftShader, submits the generated frame through WebGPU, and captures a canvas PNG plus evidence JSON. The visitor page offers the same user-initiated manifestation path. This is software-WebGPU browser pixel evidence, not physical-GPU validation or native buffer readback; the independent browser-side reference chart remains separate. See [SFX → Visualize spectrum bridge](docs/SFX_VISUALIZE_SPECTRUM_BRIDGE.md) and [Visualize browser frame integration](docs/VISUALIZE_BROWSER_FRAME_INTEGRATION.md).
