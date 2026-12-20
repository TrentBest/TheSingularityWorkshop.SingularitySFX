# SFX → Visualize spectrum bridge

**Consumer branch:** `development`  
**Consumer project:** `samples/VisualizeSpectrumBridge/VisualizeSpectrumBridge.csproj`  
**Upstream Visualize revision:** `57eae23c1b0e2844c7b8b09c69780fcd6a7a7e4a`  
**FSM_API revision:** `cee81bdc095edd940334d6e229f01e145a63d905`  
**MicroBundleDomain revision:** `fdd45a1ba460b246b673c18d43534aa5aa4dabb3`

## Executable vertical slice

The consumer project proves a real domain result can cross the Visualize boundary without making SFX core depend on rendering:

1. `SineToneRenderer` creates a deterministic 48 kHz, 440 Hz, 0.25-second mono signal.
2. `SpectrumAnalyzer` computes a 16,384-point Hann-windowed FFT from that signal.
3. The consumer maps 256 consecutive non-DC spectrum bins to 256 bounded rectangular bars (1,024 vertices and 1,536 indices). It adds a floor, rear wall, two side walls, and three separately identified workstation solids. The resulting frame contains eight ordered draw commands, eight geometry resources, and 1,788 total indices. Bar heights are normalized against the largest selected peak; the source analysis result is not mutated.
4. The consumer creates a real `VisualizerGeometry`, `VisualizerMaterial`, `VisualizerFrame`, resource catalog, and source provenance, then calls `VisualizerFrameSubmissionExporter.Export`.
5. The generated `visualize.browser-submission.v1` JSON is passed unchanged to Visualize's `parseVisualizerBrowserSubmission` validator. The workflow asserts SFX source identity/revision, eight ordered draw/entity identities, expected room-solid and spectrum-display geometry dimensions, and the immutable parsed snapshot.
6. The same workflow runs Visualize's upstream browser submission and WebGPU backend contract tests.

The exported envelope is retained as a GitHub Actions artifact. The artifact is an actual C# SFX-to-Visualize frame submission, not hand-authored JSON or the browser-only reference FFT.

## Reproducible dependency graph

The sample references only:
- this repository's `SingularitySFX.Core`;
- Visualize's non-packable .NET 10 root project;
- Visualize's .NET 10 GPU project.

Visualize's root project has workspace-aware project references to FSM_API and MicroBundleDomain. The dedicated workflow checks out exact immutable revisions for Visualize, FSM_API, and MicroBundleDomain and sets `WorkshopUseRepositorySources=true` with `WorkshopSourceRoot` at the workflow workspace. It does not follow moving `development` heads during a run. The broader Visualize build workflow checks out additional repositories for its other proof lanes; this consumer workflow intentionally does not reproduce that wider graph.

No NuGet package is added, packed, or published. Visualize's root project is explicitly non-packable; SFX core remains independent of Visualize.

## Current backend capability and boundaries

At the pinned Visualize revision, the browser backend:
- consumes all ordered draw commands in a validated submission;
- supports indexed non-instanced and instanced draws;
- creates a depth attachment and uses depth testing;
- selects opaque/transparent and single-sided/double-sided pipeline variants;
- caches geometry and instance buffers by resource identity/revision;
- receives an already-created WebGPU device and configured canvas context from its host.

The current SFX sample emits eight ordered draws: seven room/workstation solids plus one spectrum display containing 256 bars. The browser host now applies the tested host-owned camera matrices on each render, accepts WASD/arrow movement and pointer-drag look, keeps movement within presentation bounds, and accepts an E-key inspection intent when within 2.5 units of a workstation. These are rendered spatial objects and camera controls, not collision-aware locomotion, pointer-ray station activation, or a complete instrument runtime. The CI consumer job validates the exact C# envelope with Visualize's browser decoder and runs upstream backend contract tests. The Pages packaging job now rebuilds the same .NET frame from the pinned source graph, copies the exact pinned Visualize browser modules into the Pages artifact, and publishes the JSON as a same-origin site asset. The Signal Foundry page offers an explicit **Enter Signal Foundry room** action: it loads that generated envelope, validates it, creates the WebGPU device/context in the host, and submits the actual SFX frame through Visualize's browser backend to the visible canvas. The button is user-initiated; the page does not auto-request a device. The dedicated CI consumer lane now launches the actual Signal Foundry page in headless Chromium with SwiftShader/software WebGPU, activates the same visitor button, verifies the source/draw/index/upload diagnostics, captures the WebGPU canvas PNG, and uploads a machine-readable evidence record. This is browser screenshot pixel evidence for the actual SFX envelope on a software adapter; it is not a physical-GPU claim or a native GPU-buffer readback/hash comparison. Visualize's browser backend also does not yet realize retained-image composition operations, and its exported vertex layout currently carries position XYZ only (not SFX waveform metadata, normals, UVs, or vertex colors). Host code remains responsible for device/context creation, configuration, resize, and device-loss recovery.

This is not yet the complete Signal Foundry FPS campus, a live audio instrument, a calibrated measurement display, or a physical-GPU performance proof. The 440 Hz tone is a deterministic test specimen, and the display is a visualization of its actual .NET spectrum result. Workstation solids are presentation geometry, not simulated instruments or physical recording stations. The original visitor chart remains an independent browser-side reference. A separate WebGPU station now consumes the generated .NET artifact; the two evidence paths are labelled independently.

## Responsibility boundaries

| Concern | Owner |
|---|---|
| Source signals, instrument models, synthesis, DSP, analysis | SingularitySFX |
| Performance intent, score, arrangement, cues | Experiences |
| Browser event capture, visitor state, camera matrices, canvas/device lifecycle | Experience host |
| Observer-relative representation and frame semantics | Renderer |
| Frame decoding, resource realization, WebGPU manifestation | Visualize |
| Collision, contact, reachability, physical locomotion | Physics |
| Canonical destination, route, scene/revision/beat IDs, visitor continuity | StoryBuilder |

StoryBuilder issue [#61](https://github.com/TrentBest/StoryBuilder/issues/61) remains the dedicated Signal Foundry / Virtual Recording Campus coordination thread. Canonical destination, route, scene, beat, map, and return-passage identities remain StoryBuilder-owned.

## Validation entry point

`.github/workflows/ci.yml (job `visualize-spectrum-bridge`)` runs on relevant `development` pushes and pull requests, and can be manually dispatched. It builds and executes the sample, validates the exact generated envelope with the pinned browser decoder, runs the upstream browser contract tests, and uploads the frame artifact. A successful workflow is required before describing the bridge as validated at a particular SFX head.

The workflow also runs `tests/browser/signal-foundry-visualize-smoke.mjs`, using the same pinned Visualize decoder/backend and the generated frame served by the actual Signal Foundry site. It uploads `singularitysfx-visualize-browser-pixel-proof` containing the captured canvas PNG and evidence JSON. On pushes to `development` that touch the Pages workflow's watched site/docs/test paths, the workflow validates and packages the artifact, then deploys it through the pinned CiAi reusable workflow. Pull requests only validate/package; manual dispatch remains available with `deploy=true` on `development`.
