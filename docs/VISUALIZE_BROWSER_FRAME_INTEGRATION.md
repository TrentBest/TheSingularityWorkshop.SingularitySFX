# Visualize browser frame integration

**Consumer:** SingularitySFX / Signal Foundry  
**Consumer branch:** `development`  
**Upstream provider:** [TheSingularityWorkshop.Visualize](https://github.com/TrentBest/TheSingularityWorkshop.Visualize)  
**Reviewed upstream revision:** `dbeb9239ac97f22b82751679505864eb8f318eb5d`

## Why this is the chosen path

The earlier Starbase 01 and Soldier Field WebGPU samples are useful host/observer references, but neither is the generic frame-envelope consumer. Visualize now provides a distinct exporter-to-browser path:

1. `VisualizerFrameSubmissionExporter.Export` serializes a validated Visualizer frame, logical resources, and source provenance as `visualize.browser-submission.v1`.
2. `browser-submission.mjs` validates schema, matrices, resource identity/revisions, geometry/index ranges, representations, draw ranges, and source provenance; its result is detached and deeply immutable.
3. `browser-webgpu-backend.mjs` consumes that validated snapshot and submits the first supported indexed draw.
4. The browser host supplies an already requested device and configured canvas context. Visualize does not acquire, configure, resize, or destroy those host resources.

The Signal Foundry browser navigation model now has a matching host-side view adapter at `site/assets/signal-foundry-view.mjs`. It converts the visitor pose and viewport to the exact view fields expected by the frame envelope. It deliberately does not duplicate Visualize resource realization or GPU execution.

## Verified upstream evidence

At Visualize `development` revision `dbeb9239ac97f22b82751679505864eb8f318eb5d`, the observed exact-head runs passed:

- [Build and test](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/50434876615) — includes C# frame export, browser decoder validation, headless Chromium WebGPU execution, canvas pixel capture, and pixel-proof artifact upload.
- [Sith Policy](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/50434876577)
- [Capsule Clinic Renderer → Visualize proof](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/50434876541)
- [Observer-driven Renderer → Visualize proof](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/50434876631)
- [Pages artifact build](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/50207155807) — build passed; deploy job was skipped.

The browser pixel smoke uses headless Chromium with SwiftShader/software WebGPU. This is browser-rendered pixel evidence, not physical-GPU validation, GPU timing, or a performance claim.

## Exact first-slice limits

The current Visualize browser backend accepts a validated envelope containing ordered commands/resources, but its WebGPU renderer currently executes one selected indexed, non-instanced draw per call. The demonstrated pipeline has no depth attachment or multi-command composition; instancing is represented and validated in the envelope but is not executed by this backend. Retained-image composition is represented in the frame/export contract but is not realized by this backend. The host still owns device/context creation, configuration, resize, and device-loss recovery. The standalone proof fixture is not a live SFX frame or a live Renderer world.

The next SFX vertical slice must use the Visualize C# exporter with an SFX-owned scene/resource fixture, then feed that exported envelope to the pinned Visualize browser decoder/backend. It must not hand-author JSON and call it a .NET/Renderer execution result. Until the required scene composition capabilities exist upstream, SFX should keep its multi-station campus marked as planned.

## Responsibility split

| Concern | Owner |
|---|---|
| Sound sources, instrument models, synthesis, DSP, analysis | SingularitySFX |
| Performance intent, score, arrangement, cues | Experiences |
| Semantic move/look/inspect vocabulary and reusable input contracts | FSM_UserIO |
| Browser event capture, focus, authoritative visitor state, camera matrices, canvas/device lifecycle | Experience host |
| Observer-relative representation and frame semantics | Renderer |
| Frame decoding, resource realization, WebGPU manifestation | Visualize |
| Collision, contact, reachability, physical locomotion | Physics |
| Canonical destination, route, scene/revision/beats, visitor continuity | StoryBuilder |

## StoryBuilder handoff

Signal Foundry remains proposed as a distinct specialist destination, not a room inside Creator Exchange. StoryBuilder issue #61 is the dedicated Signal Foundry / Virtual Recording Campus coordination thread; issue #21 is the broader Workshop-universe Pages and Experiences coordination parent. The source-backed Visualize path and implemented navigation-to-view adapter were reported in the dedicated #61 thread. Canonical destination/place, route, scene/revision/beat IDs, map placement, and return passage remain StoryBuilder-owned and unassigned in this consumer repository.


## Consumer integration build gate — 2026-12-19

The next consumer-owned C# exporter proof is now tracked upstream in [Visualize issue #65 — minimal reusable frame-export consumer contract](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/issues/65). Inspection of Visualize `development` confirms that the root project is intentionally non-packable, targets .NET 10, and resolves FSM_API plus MicroBundleDomain through workspace-aware project references. Its existing build workflow checks out those source repositories before compiling. The frame-envelope generator references both the root Visualize project and the GPU project; the Visualize CI then validates the generated C# envelope with the browser decoder and executes the browser backend.

This is a real integration prerequisite, not a reason to add Visualize source files to SFX core or invent a NuGet dependency. SFX core remains independent. The SFX integration should be a separately scoped consumer/test project with an explicit reviewed Visualize revision and only the minimum source checkouts required by that dependency graph. The intended first specimen is an SFX-generated spectrum result transformed into a bounded visual geometry/material resource and exported by the real C# exporter; the resulting envelope must be decoded and rendered by Visualize's existing browser modules.

Until that consumer build is reproducible in SFX CI, the current visitor spectrum visualization remains a browser-side reference specimen, not a visualization of live .NET analyzer output. No new renderer capability, scene composition, public Pages deployment, or physical-GPU claim is implied by opening the upstream coordination issue.
