# SingularitySFX Pages build and publication

## Purpose

The Signal Foundry Pages experience is a visitor-facing introduction to the SingularitySFX sound domain. The current site is an accessible static preview and browser-side reference renderer; it is not yet the intended first-person Workshop experience, a live DAW, an audio device host, or a .NET-in-browser execution environment.

## Build and validation

The `.github/workflows/pages.yml` workflow runs on pushes and pull requests targeting `development`. It checks the browser reference module syntax, validates every local route/asset/fragment with `scripts/validate_pages.py`, configures GitHub Pages metadata, and uploads the `site/` artifact.

A successful artifact job proves only that the exact source revision passed those checks and produced a Pages artifact. It does not prove public deployment, browser/device compatibility, live audio output, or StoryBuilder canonical placement.

## Owner-authorized deployment gate

The workflow has a separate reusable deploy job. It runs only when all conditions hold:

1. The event is `workflow_dispatch`.
2. The selected ref is `refs/heads/development`.
3. The `deploy` input is explicitly `true`.
4. The validation/package job succeeds.
5. The pinned shared CiAi deployment workflow accepts and deploys the artifact.

Ordinary pushes and pull requests never deploy. The reusable workflow is pinned to an exact CiAi commit. Do not bypass this path with a repository-specific deploy action or direct Pages mutation.

## Readiness before public deployment

The deployment gate is now available, but the current visitor experience is not yet the requested FPS immersive destination. Before treating it as presentation-ready:

- Implement a first-person Signal Foundry scene using the Workshop-owned Renderer/Visualize/runtime path; the existing [Visualize Soldier Field WebGPU runner](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/tree/development/samples/SoldierField/WebGpuRunner) is a procedural-geometry/observer-API reference, while [FSM_UserIO's first-person consumer](https://github.com/TrentBest/FSM_UserIO/tree/development/samples/FirstPersonInteractionHostSample) supplies the semantic move/look/inspect split. Neither is yet an end-to-end SFX FPS host. Do not introduce a third-party rendering engine.
- Use FSM_UserIO-style separate move, look, and inspect semantics. The host owns camera/player state, proximity checks, and input-loss cleanup.
- Preserve keyboard, pointer, touch, accessibility, reduced-motion, and sound-off paths; do not require a visitor to click merely to keep the simulation alive.
- Make signal/instrument evidence inspectable diegetically: select a source, trigger a control stream, inspect a pluck response, and compare model projections without presenting a projection as a measured spectral peak.
- Keep audio off until a deliberate visitor gesture and expose clear replay/mute/volume behavior if playback is introduced.
- Clearly distinguish implemented offline .NET capabilities, browser reference behavior, planned device capture, and future acoustic/recording features.
- Coordinate canonical destination, route, scene, beat, map placement, and return path with StoryBuilder. Do not mint local canonical IDs.
- Validate the artifact, run exact-head CI and Sith Policy, deploy only through the manual gate, then independently verify the live URL and published source provenance.

## Domain boundaries

- SingularitySFX owns source synthesis, instrument response models, DSP, signal analysis, and finalized sound artifacts.
- FSM_UserIO owns source-neutral semantic interaction contracts; browser adapters collect events, while the host interprets and authorizes them.
- Renderer owns observer-dependent representation/computation policy; Visualize owns visualization/composition.
- Physics owns validated geometry and propagation; it is not replaced by a browser-side approximation.
- Experiences owns score/arrangement/performance intent; CreatorNetwork owns creator projects, immutable revisions, rights/provenance declarations, and publication records.
- StoryBuilder owns canonical narrative destinations and visitor continuity.

## Current disposition

**Deployment mechanism:** implemented as an owner-gated CiAi reusable workflow; not yet invoked for this experience.  
**Current Pages artifact:** static Signal Foundry preview with an explicitly labelled browser reference render.  
**FPS destination:** planned; not yet implemented on the Workshop-owned rendering stack.  
**Public route:** not claimed as deployed or verified.
