# SingularitySFX — the Workshop sound domain

**Branch policy:** `development` is the active implementation lane; `master` remains the inherited baseline and is not modified by ongoing work.

SingularitySFX is the Workshop's specialist sound domain. It should make sound a first-class, inspectable creative and simulation medium—not a collection of playback calls or opaque preset wrappers.

Its scope joins two complementary studios:

- **Precision recording and synthesis:** explicit, deterministic parameter models for sources, envelopes, modulation, granular/micro-sound construction, signal shaping, and repeatable renders.
- **Performance venues and volumetric acoustics:** reusable descriptions of physical spaces, measured acoustic responses, geometry/material behavior, reflections, absorption/diffusion, and source-to-listener propagation.

The domain owns sound semantics, authoring models, synthesis/DSP, acoustic-space models, and sound-output artifacts. Hosts own device selection, real-time scheduling, application lifecycle, user authorization, and runtime integration. Other Workshop domains may request or consume sound capabilities through explicit contracts; they do not reimplement the audio engine.

## Implementation truth

The initial `development` branch is created from the existing `master` baseline. The inherited repository README was title-only; no executable source, project file, build, test, synthesis engine, venue model, or public authoring API was verified at this starting point.

Accordingly, this README describes the intended domain and a staged implementation plan. It does **not** claim that a DAW, synthesizer, DSP pipeline, spatial audio renderer, venue simulator, recording engine, or production device adapter already exists.

## Domain boundaries

| Area | SingularitySFX owns | Host / adjacent domain owns |
|---|---|---|
| Sound source | Source identity, semantic role, source configuration, authoring state | Input-device permissions and capture lifecycle |
| Synthesis | Deterministic generator models, parameter validation, signal-processing operations, render metadata | Real-time scheduling and device output |
| Acoustic venue | Space profile, coordinate/reference frame, material/acoustic descriptors, measured response references | World geometry authority, scene navigation, physical simulation |
| Spatial propagation | Acoustic query models and propagation results within the declared fidelity | Application physics, listener movement authority, final presentation |
| Recording | Capture-session description, take metadata, source/output lineage | OS/device capture, storage credentials, host lifecycle |
| Finalized sound | Stable artifact identity, format/duration/sample metadata, content integrity | Creator project/revision ownership and publication/distribution |
| Experience integration | Typed sound cues, assets, and controllable sound behaviors | Experiences owns its composition and lifecycle; FSM_COS/Execution own runtime composition/execution |

A sound-generation result is not automatically a publication. A venue profile is not a game-world scene. An acoustic measurement reference is not a license to redistribute the underlying dataset. A requested sound cue is not authorization to play it.

## First implementation sequence

1. **Executable core vocabulary:** define validated, immutable models for sound sources, synthesis parameters, envelopes, channel/sample format, and render requests/results. Keep the core independent of audio devices and application hosts.
2. **Deterministic offline generator:** implement one bounded, reproducible synthesis operation with explicit sample rate, channel count, frame count, parameter limits, and stable output metadata. Add tests for parameter validation, repeatability, boundary conditions, and signal invariants.
3. **Artifact boundary:** produce a finalized audio artifact with a content digest and explicit format/sample metadata. Keep persistence and creator revision ownership with their owning host/repository.
4. **Studio controls:** expose the core's real parameters as inspectable controls; avoid a mock DAW surface that does not execute the engine.
5. **Venue profiles:** add data-driven acoustic-space descriptors and measurement references before implementing propagation. Start with a small, licensed and reproducible measurement corpus.
6. **Spatial acoustics:** add a separately testable query/propagation model with declared fidelity and numerical limits; do not conflate it with the synthesis core.
7. **Host adapters:** integrate output/capture devices only behind a host-owned lifecycle and explicit permission boundary.
8. **CreatorNetwork bridge:** let CreatorNetwork reference and revise finalized audio artifacts through its project contract; SingularitySFX remains the authoring specialist.

## Verification and evidence rules

- A model or DTO is not an executable authoring operation.
- A generated test buffer is not a device-output integration.
- A venue profile is not validated acoustic simulation.
- A waveform screenshot is not proof of deterministic output.
- Every claimed operation needs tests and a reproducible example that records exact parameters, tool/version identity, output format, and digest.
- External impulse-response datasets and venue scans require source, license, attribution, and redistribution review before inclusion.
- Keep CPU/offline deterministic behavior as the first acceptance target; real-time GPU/device acceleration is a later adapter concern, not a core dependency.

## Related domain work

- [Real-world venues and reference spaces](https://github.com/TrentBest/TheSingularityWorkshop.SingularitySFX/issues/3) — open research and modeling scope.
- [CreatorNetwork](https://github.com/TrentBest/TheSingularityWorkshop.CreatorNetwork) — project/revision, publication, distribution, and creator economics; consumes finalized specialist artifacts.
- [Experiences](https://github.com/TrentBest/TheSingularityWorkshop.Experiences) — Experience definitions and composition.
- [StoryBuilder](https://github.com/TrentBest/StoryBuilder) — canonical narrative and visitor journey; not an audio-engine owner.

The first deliverable should be a small, testable sound-generation capability that can genuinely execute—not a visual studio mockup.
