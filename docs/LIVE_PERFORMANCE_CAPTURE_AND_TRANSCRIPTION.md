# Live performance capture and musical transcription

> Status: domain design and implementation plan. The current core has offline source rendering and a normalized, sample-frame-timed plucked-string control consumer. It does not capture an audio device, record a microphone or instrument input, detect notes from a waveform, transcribe polyphonic playing, or provide live monitoring.

## The goal: play first, compose from the take

A musician should be able to perform naturally—plug in an electric guitar, play an acoustic instrument into a microphone, strike a drum kit, or play a virtual keyboard—and then turn that take into editable musical material. Preserve the original performance as evidence. Treat extracted notes and controls as a proposed interpretation that the musician can inspect, correct, arrange, and replay.

The system should not force a choice between notation and feel. Keep the source take, detected events, edited score, and rendered result as separate artifacts with explicit relationships and revisions.

## Capture and interpretation pipeline

1. **Device acquisition — host authority.** The application host owns audio-device enumeration, permissions, input selection, sample-clock acquisition, channel configuration, buffering, monitoring, device loss, and lifecycle. A direct instrument connection is still an audio input device; it is not a guarantee of clean or calibrated data. Microphone input follows the same host boundary.
2. **Immutable source take — capture artifact.** Preserve captured samples and metadata: sample rate, channel layout, frame count, device/input identity when permitted, gain path if known, capture timebase, and content digest. Never overwrite the original when cleaning, filtering, separating, or transcribing.
3. **Analysis preparation — SFX signal domain.** Make explicitly versioned derived copies for DC removal, filtering, channel selection, noise profiling, onset enhancement, or other analysis. Record each transform and its parameters. Do not silently normalize away dynamics that carry playing information.
4. **Feature extraction — SFX analysis.** Estimate time-local features such as onset candidates, pitch/frequency content, harmonicity, duration, spectral envelope, transient energy, and dynamics. Every estimate carries method/version, source-frame interval, confidence or uncertainty, and known limitations.
5. **Instrument-aware interpretation — SFX specialist models.** Apply guitar, bass, piano, drum/percussion, or other instrument-specific interpretation. A direct electric-guitar signal may simplify pitch and onset extraction, but bends, slides, vibrato, distortion, alternate tunings, chords, and overlapping strings remain ambiguous. A microphone can capture more acoustic context but adds room, bleed, noise, and competing sources.
6. **Musical proposal — Experiences handoff.** Convert observations into proposed note/performance events with source provenance and confidence. Experiences owns score, meter, tempo, parts, notation, arrangement, and the user's editable musical intent. The musician accepts, edits, rejects, or reassigns the proposals.
7. **Replay and compare — SFX rendering.** Render the edited event/control representation through the selected instrument model. Compare the result with the preserved source take; do not imply that synthesis is a bit-identical reconstruction of the performer.

## Instrument-specific realities

### Electric and acoustic guitar

A direct pickup/interface path can provide a relatively clean pitched signal. Monophonic lines are a sensible first transcription target. Polyphonic chords, multiple strings sounding the same pitch, bends, slides, vibrato, harmonics, palm muting, pick attack, alternate tunings, and effects need dedicated interpretation and user correction. Microphone capture can retain pick noise and acoustic/body character but may also include room response and other instruments.

A useful first result is not an overconfident tablature generator: show candidate notes, onset times, duration, pitch trajectories, and confidence, then let the player assign strings/frets or accept a score-level pitch representation. Preserve bends and slides as expressive trajectories where the analysis supports them.

### Drums and percussion

Drum transcription is event-oriented rather than ordinary pitched-note transcription. Detect candidate hits, estimate onset and intensity, classify likely kit voice (kick, snare, tom, hi-hat, cymbal, percussion), and retain uncertainty when voices overlap. A drum performance should preserve ghost notes, flams, rolls, open/closed hi-hat articulation, cymbal decay, brushes/mallets, and expressive timing. A microphone array or close-mic inputs can improve separation, but device routing and multichannel capture remain host-owned.

The first synthesis family should distinguish struck membranes from bars/plates and noisy/transient components. A kick, snare, tom, ride, and closed hi-hat are not one generic oscillator with different labels. A practical hybrid model may combine deterministic modal/noise excitation with rights-cleared or user-owned sample layers; every layer needs source/provenance and velocity/articulation metadata.

### Piano and keyboard

A keyboard can generate precise key-down, key-up, velocity, aftertouch, and pedal events without audio transcription. The instrument model can map those events to note voices and pedal/damper behavior. Acoustic piano response is more than one sample per key: hammer velocity, string partials, damper release, sustain-pedal coupling, sympathetic resonance, register, and overlapping notes matter.

Avoid enumerating every possible combination of keys and pedals as a giant lookup table. Prefer per-note voice definitions plus shared pedal/resonance state and optional measured velocity layers or a physically motivated model. If an instrument interface provides key and pedal events, use those directly; microphone transcription remains a separate path for acoustic piano.

## Shared performance representation

PerformanceControlStream is already a versioned, per-instrument, sample-frame-timed control sequence, currently consumed by the plucked-string renderer. It is not yet a general score or note-event format. Keep three distinct concepts:

- **Audio observations:** what analysis detected in the captured waveform, including uncertainty and source-frame provenance.
- **Musical events:** proposed or edited notes, rests, tempo/meter, parts, articulations, and expressive curves; Experiences owns the score/arrangement semantics.
- **Instrument controls:** normalized instrument-specific excitation and performance controls consumed by SFX renderers.

A conversion between these representations must be explicit and versioned. Preserve both source audio time and mapped musical time so tempo estimation or later edits do not erase the original timing evidence. Agents and virtual instruments should emit the same instrument-control contracts that human performances eventually target; they must not bypass instrument validation with a separate rendering path.

## Agents in the studio

The immersive recording campus can host agent musicians as embodied performers at instruments: a drummer at a kit, a pianist at a keyboard, guitarists on a stage, and a conductor/coach. Their authored performance plans belong to Experiences; their instrument-control events use the same versioned SFX contracts; their rendered source signals pass through the same venue, receiver, and mix chain. Agent motion is a visual/interaction representation, not a substitute for the authoritative event stream.

The visitor should be able to walk among performers, inspect a part, solo/mute stems, move microphones, compare a dry booth with a venue, and switch between observing, conducting, rehearsing, and recording. These are target experience capabilities, not current runtime claims. StoryBuilder owns canonical destinations, routes, scenes, and beats.

## Staged delivery

1. **Drum voice foundation — first membrane slice implemented:** `StruckMembranePerformance` and `StruckMembraneRenderer` now provide a deterministic offline circular-membrane modal response with Bessel-root frequencies, strike-position excitation, multiple sample-frame-timed hits, and focused analytical tests. It is a generic fixed-rim membrane model, not a calibrated drum, complete kit, cymbal, snare-wire, or live performance engine. Next add versioned instrument definitions and a stream-driven consumer, then distinct metallic/noise/transient families.
2. **Instrument-control families:** extend the control contract with documented family-specific controls and render consumers; retain strict unknown-control rejection and schema compatibility.
3. **Audio observation primitives:** add tested onset and pitch/frequency analysis on supplied offline signals, with explicit windows, frame mapping, uncertainty, and synthetic fixtures.
4. **Take and observation contracts:** add immutable captured-take metadata and versioned analysis-result/proposal records; device acquisition itself remains host-owned.
5. **Monophonic direct-input transcription:** establish guitar/bass note candidates from a supplied signal before attempting polyphonic microphone transcription.
6. **Drum transcription:** classify transient events and kit-voice candidates with confidence; test overlapping hits, bleed/noise fixtures, and ambiguous cases.
7. **Keyboard event mapping:** consume direct key/pedal event sources first; add microphone-based piano transcription separately.
8. **Creator workflow:** let Experiences accept and edit proposals; CreatorNetwork owns creator project revisions, rights/provenance, retained takes, and publication.
9. **Embodied studio:** integrate host capture, GUI/interaction, Renderer/Visualize, Physics, and StoryBuilder only through their owned contracts.

## Non-negotiable truth rules

- Direct electrical input and microphone input are capture sources, not transcription guarantees.
- Preserve raw takes; derived processing and note proposals are separate artifacts.
- Every inferred note/event must expose confidence and provenance; ambiguous passages remain ambiguous until corrected.
- Do not claim perfect polyphonic transcription, source separation, live playback, or device recording until implemented and validated.
- Use only user-owned or rights-cleared samples and measurement assets.
- The same validated instrument/control/render path should serve human performers, agents, and virtual instruments.