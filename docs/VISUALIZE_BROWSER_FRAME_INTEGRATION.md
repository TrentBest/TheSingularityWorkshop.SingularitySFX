# Visualize browser frame integration

**Consumer:** SingularitySFX / Signal Foundry  
**Consumer branch:** `development`  
**Upstream provider:** [TheSingularityWorkshop.Visualize](https://github.com/TrentBest/TheSingularityWorkshop.Visualize)  
**Current reviewed upstream revision:** `57eae23c1b0e2844c7b8b09c69780fcd6a7a7e4a`

## Exporter-to-browser contract

1. `VisualizerFrameSubmissionExporter.Export` serializes a validated Visualizer frame, logical resources, and source provenance as `visualize.browser-submission.v1`.
2. `browser-submission.mjs` validates schema, matrices, resource identity/revisions, geometry/index ranges, representations, draw ranges, and provenance; the parsed snapshot is detached and deeply immutable.
3. `browser-webgpu-backend.mjs` consumes that snapshot using the host-supplied WebGPU device and configured canvas context.
4. The host owns device/context creation, configuration, resize, and device-loss recovery. Visualize does not acquire or configure host resources.

The Signal Foundry host adapter `site/assets/signal-foundry-view.mjs` converts the visitor pose and viewport into the view fields expected by the frame envelope. It is camera math only; it does not own rendering, collision, device lifecycle, or pointer-ray interaction.

## Current upstream backend capabilities

At Visualize revision `57eae23c1b0e2844c7b8b09c69780fcd6a7a7e4a`, source inspection confirms:
- all ordered frame draw commands are submitted in one render pass;
- indexed non-instanced and instanced draw paths are supported;
- a depth attachment and depth testing are enabled;
- opaque/transparent and single-sided/double-sided pipeline variants are selected;
- geometry and instance buffers are cached by resource identity/revision;
- the host still supplies the device, configured context, and texture format.

The browser submission contract carries image-composition records, but this backend does not yet realize retained-image composition. The v1 geometry layout exports position XYZ only; the richer CPU-side vertex fields (normal, UV, color) are not part of the current browser transport layout. The backend is an initial manifestation path, not a complete material/lighting system.

## SFX-owned executable consumer

The concrete consumer bridge is implemented in [SFX → Visualize spectrum bridge](SFX_VISUALIZE_SPECTRUM_BRIDGE.md):

- SFX generates a deterministic mono signal with `SineToneRenderer`.
- SFX computes its real .NET spectrum using `SpectrumAnalyzer`.
- A separate consumer sample maps 256 bins into bounded bar geometry and material resources.
- The sample constructs `VisualizerFrame` and provenance and calls the actual C# `VisualizerFrameSubmissionExporter.Export`.
- The generated envelope is validated unchanged by Visualize's browser submission parser.
- A dedicated SFX workflow checks out exact Visualize/FSM_API/MicroBundleDomain revisions, builds the consumer, validates the generated envelope, runs upstream browser contract tests, and uploads the artifact.

This is no longer merely a proposed consumer contract or a hand-authored envelope. It is a C# SFX-owned frame export plus browser decoder contract gate. The Signal Foundry Pages packaging job now regenerates the frame from the same pinned source graph, includes the exact pinned Visualize browser modules, and exposes a visitor-initiated WebGPU station that loads the generated envelope and submits it through the actual browser backend to a canvas. This is browser manifestation of the SFX-owned frame; automated pixel readback/hash evidence remains a separate future gate.

## Evidence classification and limitations

Visualize's broader browser pixel smoke uses headless Chromium with SwiftShader/software WebGPU. That is software-adapter pixel evidence, not physical-GPU validation, GPU timing, or a performance claim. The SFX bridge CI job runs the upstream browser submission/backend contract tests and an SFX-specific Playwright/Chromium WebGPU smoke against the real Signal Foundry visitor page. It captures a canvas PNG and machine-readable evidence; the adapter is explicitly software SwiftShader, not physical GPU.

The original Signal Foundry spectrum chart remains an independent browser-side reference specimen, not a live .NET analyzer result. A separate visitor-initiated WebGPU station consumes the generated .NET envelope through the pinned Visualize browser modules. CI now runs that exact site station in headless Chromium with SwiftShader/software WebGPU, verifies the SFX source and draw diagnostics, and captures a canvas PNG plus evidence JSON. This is browser screenshot evidence for the actual SFX frame, not physical-GPU validation, native GPU-buffer readback/hash comparison, or an integrated walkable FPS campus.

## Responsibility split

| Concern | Owner |
|---|---|
| Sound sources, instrument models, synthesis, DSP, analysis | SingularitySFX |
| Performance intent, score, arrangement, cues | Experiences |
| Semantic move/look/inspect vocabulary and reusable input contracts | FSM_UserIO |
| Browser event capture, focus, visitor state, camera matrices, canvas/device lifecycle | Experience host |
| Observer-relative representation and frame semantics | Renderer |
| Frame decoding, resource realization, WebGPU manifestation | Visualize |
| Collision, contact, reachability, physical locomotion | Physics |
| Canonical destination, route, scene/revision/beats, visitor continuity | StoryBuilder |

## StoryBuilder handoff

Signal Foundry remains a distinct specialist destination, not a room inside Creator Exchange. StoryBuilder issue [#61](https://github.com/TrentBest/StoryBuilder/issues/61) is the dedicated Signal Foundry / Virtual Recording Campus coordination thread; issue [#21](https://github.com/TrentBest/StoryBuilder/issues/21) is the broader Workshop-universe Pages and Experiences coordination parent. Canonical destination/place, route, scene/revision/beat IDs, map placement, and return passage remain StoryBuilder-owned and are not minted in this consumer repository.

## Pages and release boundary

The Pages workflow validates and packages the visitor site on pushes and pull requests. Actual publication requires a manual `workflow_dispatch` on `development` with `deploy=true`, delegated to the pinned CiAi reusable workflow. The Visualize bridge workflow does not deploy Pages. No NuGet package is added or published, no `master` write or merge is performed, and StoryBuilder canonical IDs remain untouched.
