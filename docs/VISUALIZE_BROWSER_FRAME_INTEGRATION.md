# Visualize browser frame integration

**Consumer:** SingularitySFX / Signal Foundry  
**Consumer branch:** `development`  
**Upstream provider:** [TheSingularityWorkshop.Visualize](https://github.com/TrentBest/TheSingularityWorkshop.Visualize)  
**Reviewed upstream revision:** `6115fb538fe4a681d00831edcd5b063d8725b70d`

## Why this is the chosen path

The earlier Starbase 01 and Soldier Field WebGPU samples are useful host/observer references, but neither is the generic frame-envelope consumer. Visualize now provides a distinct exporter-to-browser path:

1. `VisualizerFrameSubmissionExporter.Export` serializes a validated Visualizer frame, logical resources, and source provenance as `visualize.browser-submission.v1`.
2. `browser-submission.mjs` validates schema, matrices, resource identity/revisions, geometry/index ranges, representations, draw ranges, and source provenance; its result is detached and deeply immutable.
3. `browser-webgpu-backend.mjs` consumes that validated snapshot and submits the first supported indexed draw.
4. The browser host supplies an already requested device and configured canvas context. Visualize does not acquire, configure, resize, or destroy those host resources.

The Signal Foundry browser navigation model now has a matching host-side view adapter at `site/assets/signal-foundry-view.mjs`. It converts the visitor pose and viewport to the exact view fields expected by the frame envelope. It deliberately does not duplicate Visualize resource realization or GPU execution.

## Verified upstream evidence

At Visualize `development` revision `6115fb538fe4a681d00831edcd5b063d8725b70d`, the observed exact-head runs passed:

- [Build and test](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/50207155483) — includes C# frame export, browser decoder validation, headless Chromium WebGPU execution, canvas pixel capture, and pixel-proof artifact upload.
- [Sith Policy](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/50207155500)
- [Capsule Clinic Renderer → Visualize proof](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/50207155510)
- [Observer-driven Renderer → Visualize proof](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/50207155531)
- [Pages artifact build](https://github.com/TrentBest/TheSingularityWorkshop.Visualize/actions/runs/50207155807) — build passed; deploy job was skipped.

The browser pixel smoke uses headless Chromium with SwiftShader/software WebGPU. This is browser-rendered pixel evidence, not physical-GPU validation, GPU timing, or a performance claim.

## Exact first-slice limits

The current Visualize browser backend supports one indexed, non-instanced draw. It has no depth attachment, multi-command composition, instancing, retained-image pixel resolution, or device-loss recovery/complete resize lifecycle. The standalone proof fixture is not a live SFX frame or a live Renderer world.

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
