# Instrument performance and acoustic source models

> Status: staged domain design with executable ideal-string pluck and first-order circular struck-membrane renderers, plus stream-driven consumers for both families. The current implementation supports deterministic sample-frame-timed string plucks and membrane strikes. It does **not** implement gesture capture, device-to-control calibration/mapping, continuous interpolation, calibrated acoustic radiation, a complete drum kit, cymbal/snare-wire behavior, bowed-string behavior, live recording, or a complete performer engine.

## The causal model

For the capture-to-composition path—including direct instrument input, microphone capture, audio observations, editable musical proposals, and drum/percussion transcription—see [Live performance capture and musical transcription](LIVE_PERFORMANCE_CAPTURE_AND_TRANSCRIPTION.md). That document separates host device acquisition, SFX analysis, Experiences score ownership, and CreatorNetwork take/revision ownership; none of the live capture/transcription capabilities are claimed as implemented.


A performance is not a waveform, and an instrument is not a sound preset. The intended sound path is a sequence of separately versioned transformations:

```text
performer intent and gestures
        ↓
instrument control / excitation
        ↓
instrument physical response
        ↓
radiated acoustic source
        ↓
venue propagation and room response
        ↓
microphone / listener reception
        ↓
recorded channels, stems and mix
```

Each boundary should be inspectable, deterministic when requested, and independently replaceable.

### 1. Performer intent and gestures

The performer expresses *how* a part is played: onset and release, timing, intensity, articulation, pitch/fingering, bow or pick motion, striking location, breath pressure, embouchure/reed control, pedal state, and expressive variation.

Experiences owns score, phrase, ensemble, performer intent and the authored performance plan. A host or interaction layer may capture physical gestures from a controller, camera, instrument interface or other device. Those inputs are mapped into a versioned, instrument-appropriate control stream. SingularitySFX consumes that stream; it does not own the score editor, gesture device, or visitor interaction lifecycle.

A gesture is not assumed to map linearly to loudness or pitch. The mapping is instrument- and technique-specific, bounded, documented and testable. Raw device units must not leak into the instrument model without an explicit calibration/mapping boundary.

**Implemented today:** the plucked-string request accepts a single bounded pluck position, displacement, and output-amplitude value for an offline render. SFX also defines an immutable, versioned `PerformanceControlStream` of normalized per-instrument control changes on an explicit sample-frame timebase. `PluckedStringControlRenderer` consumes that stream for the ideal-string family: persistent controls update pluck position, displacement and amplitude; a trigger event adds a pluck at its exact sample frame; multiple plucks may overlap; same-frame events are applied in sequence order. `StruckMembraneControlRenderer` consumes the same stream contract for the first circular-membrane percussion family: persistent radial strike position, strike angle and amplitude controls feed exact-frame trigger events, with repeatable overlapping strikes. Both adapters validate instrument identity/revision (for their definition-aware overloads), control identities, units and value ranges, and reject unsupported controls rather than silently ignoring them. These are offline rendering consumers, not device capture or gesture mapping.

### Control-stream contract — first executable boundary

`PerformanceControlStream` is now an immutable, versioned SFX contract for one instrument identity/revision. It declares sample rate, total frame count, and an ordered snapshot of `PerformanceControlEvent` values. Each event has a sample-frame offset, monotonically increasing sequence number, named instrument control, finite value, and explicit unit. Events may share a frame; sequence numbers define their deterministic order. Events outside the stream window, non-monotonic frame positions, duplicate/decreasing sequence numbers, invalid identities, and non-finite values are rejected.

The timebase is sample frames, not wall-clock time. This makes a control stream reproducible against a render request and prevents device-clock drift from silently becoming musical timing. A host adapter must explicitly map host time to the render timebase and record its calibration/version.

**Boundary rule:** raw MyVR pose, hand/foot tracking, camera landmarks, button states, and controller axes do not enter this contract. Host/interaction code owns capture and device permissions; a calibrated mapping layer turns them into named instrument semantics; Experiences owns the authored performance intent; SFX consumes the normalized stream. The plucked-string consumer applies discrete control changes at exact sample frames; it does not interpolate continuous movement, capture gestures, or implement a coach/ghost performer.

### 2. Instrument excitation

The control stream drives the physical mechanism that excites the instrument. This is where the mathematical model becomes instrument-specific:

- Plucked strings: contact position, pluck direction, displacement/force, release, string tension, linear density, length, damping and bridge coupling.
- Bowed strings: bow velocity, normal force, contact point, friction/stick-slip behavior, string tension, damping and instrument-body coupling.
- Struck membranes and bars: impact position, contact duration, force/velocity, modal frequencies, damping and boundary conditions.
- Winds: breath/pressure, aperture or reed state, bore geometry, tone-hole state and nonlinear excitation.
- Brass: lip excitation, mouth pressure, embouchure and bore resonance.
- Keyboard/percussion mechanisms: key/hammer/striker velocity, contact mechanics, damper/pedal state and resonator response.

These are not interchangeable “instrument presets.” A family shares a solver and parameter semantics; an individual instrument definition supplies its physical parameters and calibration/provenance. A technique is a controlled excitation mode, not a new instrument identity.

**Versioned instrument definition:** `PluckedStringInstrumentDefinition` now packages the ideal-string physical parameters and default pluck controls behind a stable instrument ID, revision, and schema version. Parameter provenance is explicit: estimated values cannot claim a measurement reference, while measured or calibrated values require one. Construction accepts only the current schema version and rejects unknown older or newer versions rather than interpreting them with potentially incompatible semantics. The stream-driven overload verifies that the stream's instrument ID and revision exactly match the supplied definition before rendering. This closes an important reproducibility hole: a valid control stream cannot silently be rendered against a different revision of the instrument. Provenance records the source/evidence for the parameter set; it does not certify that the current ideal-string solver reproduces a real instrument. Definitions may additionally carry a measurement context (method, optional temperature, relative humidity, and setup description) and parameter-specific one-standard-deviation uncertainties in SI units. Unreported conditions remain unknown; the model never fills them from defaults. Uncertainty values are not tolerance bands, and these metadata do not imply that the solver propagates uncertainty or has been acoustically calibrated. `PluckedStringFrequencyUncertainty.EstimateStandardUncertaintyHz` propagates independent small standard uncertainties in speaking length, tension and linear density to the ideal-string fundamental. `EstimateModeStandardUncertaintyHz` extends the same result to a selected positive mode number; because this ideal model has exact integer-multiple modal frequencies, the mode's absolute frequency uncertainty scales by that integer. Both APIs return no estimate when any required input uncertainty is absent. This is an analytical input-uncertainty estimate only; it does not cover correlated measurements, nonlinear uncertainty, model discrepancy, solver error, damping uncertainty, or acoustic fidelity.

**Implemented source families:** (1) an ideal flexible-string modal approximation and (2) a first-order circular struck-membrane modal approximation implemented by `StruckMembraneRenderer`. The membrane renderer uses fixed-rim Bessel roots to derive modal frequencies from radius, tension per unit length, and areal density; strike radius/angle shape modal excitation; multiple hits are placed at exact sample-frame offsets; and mode-dependent exponential decay shapes the tail. Its output is dimensionless relative displacement, not calibrated acoustic pressure. It is not a complete kick/snare/tom/hi-hat/cymbal kit and does not yet model snare wires, shell coupling, cymbal plates, brushes, detailed contact mechanics, or measured radiation. The ideal-string model remains: Speaking length, tension and linear density determine the fundamental frequency; pluck position determines the modal excitation weights; pluck displacement scales the relative response; a bounded fundamental decay parameter with mode-dependent decay produces the tail. The renderer is deterministic and validates finite, positive physical parameters and Nyquist limits. It deliberately omits bridge/body coupling, nonlinear stiffness, dispersion, and measured radiation.

### 3. Instrument response and radiated source

The instrument model transforms excitation into vibration and then into a radiated source signal. A string model may begin with damped modes or a validated digital-waveguide approximation; a drum model may begin with membrane modes and impact excitation. More detailed nonlinear/contact/body-coupling models can be introduced where they improve measurable behavior.

The output boundary must say what it represents: e.g. a normalized source waveform at a declared reference point, a pressure-like signal with calibrated units, or an illustrative synthesized signal. Do not call arbitrary float samples “sound pressure” without units and calibration.

**Current plucked-string output is dimensionless relative displacement**, not calibrated pressure, acceleration, bridge velocity, or a physically radiated acoustic waveform. Its modal behavior is a testable first approximation, not a validated instrument replica. The focused renderer tests now also project the generated signal against analytically predicted modal frequencies: a fourfold tension change must move the fundamental to twice its prior frequency, and a centered pluck must suppress the even modes implied by the ideal-string excitation equation. These are model-consistency tests, not measured-instrument validation. `SingularitySFX.Core.Analysis.SignalComparison` now provides a deliberately separate sample-aligned residual analysis primitive: root-mean-square error, peak absolute error, mean signed error, reference RMS, and normalized RMSE when the reference has nonzero energy. It requires equal sample rates and frame counts and rejects non-finite samples. It does not perform time alignment, gain matching, frequency alignment, calibration, or causal diagnosis. The caller must establish that reference and observed signals represent comparable quantities and are already aligned. Residuals are evidence of difference, not proof of which model component caused it.

Source models should expose meaningful controls and measurable behavior: pitch/partials, attack and decay, sustain/release, transient response, spectral evolution, damping, directivity where supported, and energy bounds. Model revisions, solver version, parameter set, calibration source and deterministic seed belong in render provenance.

### 4. Spatial source placement and venue contribution

Once a source signal exists, its source pose and directivity are supplied with the performance/stage layout. Each source contributes independently to each receiver through the venue/propagation layer. The physical path depends on source position/orientation, receiver position/orientation, geometry, materials, occlusion and the validated solver's supported phenomena.

Physics owns those physical calculations. SingularitySFX applies the returned response to the source signals, maps them to receiver channels, and mixes/encodes the resulting takes. A single measured impulse response is valid only for its declared source/receiver configuration; it is not a room model that can be moved arbitrarily around a volume.

The intended composition for receiver r is conceptually:

```text
receiver[r] = Σ instrumentSource[i] * propagationResponse[i,r]
```

The actual operation may be time-varying, multichannel, frequency-dependent or more complex than a static convolution. The equation is a conceptual boundary, not a claim that the current mono FIR renderer already supports it.

## One instrument at a time: the recommended proving sequence

1. **Plucked string — first executable approximation.** The ideal-string modal renderer now exists. Next validate its pitch and modal response against analytical fixtures, characterize parameter sensitivity, then add a versioned instrument definition and measured/calibrated body/bridge coupling. Keep the current relative-displacement output clearly labeled.
2. **Bowed string.** Add bow velocity/force/contact point and a stick-slip excitation model. Validate stable sustained tones, transitions, harmonics and response to bow-control changes.
3. **Struck membrane.** Add impact location/velocity and damped membrane modes. Validate modal response, decay and spatially varying excitation.
4. **Winds and brass.** Add pressure-driven reed/lip excitation coupled to bore resonance, with explicit nonlinear solver limits.
5. **Keyboard and other mechanisms.** Model key/hammer/striker, resonator, damping and pedal state.

This is a proposed engineering order, not a claim about musical priority. It begins with a relatively bounded string model, then increases the complexity of contact and fluid/air coupling. Each family must earn its fidelity label through tests and evidence.

## Required contracts before implementation expands

- **Instrument definition:** stable ID/revision, family, physical parameters, units, coordinate/reference conventions, supported techniques, model fidelity and provenance.
- **Performance control stream:** implemented boundary: versioned per-instrument control events with sample-frame offsets, deterministic sequence ordering, named semantic controls, declared units, finite values, frame bounds, and instrument identity/revision. The plucked-string consumer supports `pluck.position` (unit `1`, strictly between 0 and 1), `pluck.displacement` (unit `m`, positive), `pluck.amplitude` (unit `1`, [0,1]), and `pluck.trigger` (unit `1`, exactly 0 or 1). Values persist until changed; sequence order resolves events sharing a frame. Device calibration/mapping identity, confidence, continuous interpolation and transport remain future extensions.
- **Excitation request:** instrument revision, technique, control stream, sample rate, duration/window, deterministic seed and render settings. Current pluck request is a smaller family-specific offline request, not this full contract.
- **Source result:** samples plus declared signal meaning/units, channel layout, source reference pose/directivity metadata, model/solver revision, warnings, parameter digest and content digest.
- **Stage/source layout:** source identity, position/orientation, coordinate frame, motion policy and timebase. Stage layout and world geometry are not silently duplicated in SFX.
- **Receiver response:** source/receiver identity and pose, response format, channel mapping, sample rate, solver/data provenance, fidelity and validation evidence.
- **Take:** immutable references to the score/performance, instrument/source revisions, stage layout, venue/solver response, receiver rig, mix graph and output artifacts.

## Modal projection evidence

`ModalProjectionAnalyzer` computes a Hann-windowed single-frequency projection at caller-selected ideal-string mode frequencies derived from a versioned `PluckedStringInstrumentDefinition`. Each result reports mode number, expected frequency, projection magnitude in the input signal's sample units, phase, frame count, and sample rate. Requests must use unique supported mode numbers, and every requested frequency must remain strictly below Nyquist. At least three finite input frames are required.

This operation is deliberately a targeted projection, not a spectral peak estimator or a mode-separation algorithm. Finite observation windows, decay, inharmonic content, noise, and other signal components can affect the result. It does not infer physical parameters, certify that a mode exists, align recordings, estimate solver discrepancy, or validate acoustic radiation. Pair it with explicit signal provenance and independent reference measurements when making instrument claims.

## Acceptance tests

Every first-family implementation should prove:

- Same model revision, controls, render settings and seed produce repeatable output under the declared determinism guarantee.
- Changing one gesture/control changes only the expected instrument behavior and is observable in signal metrics.
- Changing the instrument physical parameter changes the expected modal/pitch/decay behavior.
- Invalid, non-finite, out-of-range and unsupported controls fail explicitly rather than silently clipping or inventing behavior.
- Instrument/source rendering is independent of venue and receiver layout.
- Changing only venue/receiver response does not mutate the source stem or performance identity.
- Source pose and receiver pose are passed through explicit coordinate contracts; no implicit unit or axis conversion.
- Numerical tests compare against analytic/reference behavior, not only snapshots or “sounds plausible” listening checks.
- Simplified and illustrative models are labeled as such; measured/calibrated claims include evidence and uncertainty.

## Explicit non-claims

The current SFX implementation has reusable harmonic spectra, offline source generators, signal processors, a deterministic ideal-string modal pluck approximation, a discrete stream-driven plucked-string consumer, mono FIR response application and acoustic/recording metadata contracts. It does not yet implement performer gesture capture, device-to-control calibration/mapping, continuous gesture interpolation, physical bowed-string/membrane/air-column simulation, calibrated instrument radiation, a general instrument-performance engine, a multichannel spatial source renderer, or a complete volume propagation solver. Next steps are analytical validation against reference fixtures, a versioned instrument-definition/calibration model, richer excitation physics and additional instrument families—not a fabricated full orchestra.


## Sample-aligned composition and mix — first executable slice

AudioTrackClip and AudioArrangement define an immutable sample-aligned timeline of mono rendered source clips. Each clip has a unique arrangement-local ID, source signal, integer start-frame offset, finite non-negative linear gain (bounded to 4), and pan in [-1, 1]. All sources must share the arrangement sample rate; the arrangement is bounded to 60 seconds. Constructing a changed arrangement produces a new immutable snapshot; the referenced source signals remain unchanged.

OfflineStereoMixer applies equal-power pan gains and sums clips into a stereo float32 mix. Overlapping clips add; the mixer deliberately leaves values above [-1, 1] intact and performs no clipping, normalization, limiting, resampling, waveform alignment, automation, effect routing, or device output. This makes the mix a deterministic offline operation with explicit limits, not a DAW or live monitoring path.

For Hermit and creator-facing workflows, this is a useful first non-destructive operation: retain original takes, create alternative clip placements/gain/pan arrangements, render candidate mixes, compare them, and preserve selected edit decisions as revisioned creator work. Experiences owns musical arrangement/score intent; SFX owns signal-domain clip rendering/mixing; CreatorNetwork owns durable project/take revisions and provenance; Host owns real capture/playback devices. The current core does not yet persist edit history or expose an interactive timeline.
