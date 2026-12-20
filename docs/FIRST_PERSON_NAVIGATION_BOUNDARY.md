# Signal Foundry first-person navigation and Visualize boundary

**Status:** The browser-side semantic navigation model and its camera-matrix adapter are implemented and tested. The repository does not yet contain a rendered 3D Signal Foundry scene or an end-to-end visitor runtime.

## Implemented host-side contracts

- `site/assets/signal-foundry-navigation.mjs` maps source-neutral move, look, inspect, and source-release actions to a consumer-owned browser envelope using the FSM_UserIO sample's distinct semantic intent names.
- Movement is yaw-relative, diagonal input is normalized, look is independent, yaw wraps, pitch is bounded, suspended-frame deltas are capped, presentation bounds are enforced, inspection is proximity-gated, and source release emits neutral movement.
- `site/assets/signal-foundry-view.mjs` converts the host-owned position/yaw/pitch state and logical viewport into the `observerPosition`, `viewMatrix`, and `projectionMatrix` fields expected by Visualize's `visualize.browser-submission.v1` frame envelope.
- The view adapter uses System.Numerics-compatible row-major matrix serialization and a right-handed perspective projection with WebGPU [0,1] clip depth. It creates immutable matrices; it does not draw or own GPU resources.

These browser modules are consumer/host code. They do not instantiate the C# `SemanticInteraction` type, change FSM_UserIO core, authenticate an input source, or claim that the browser is executing the .NET SFX synthesis engine.

## Visualize integration target

Visualize `development` currently exposes the reusable browser-side frame path at exact source revision:

`57eae23c1b0e2844c7b8b09c69780fcd6a7a7e4a`

- `VisualizerFrameSubmissionExporter.Export` emits the versioned `visualize.browser-submission.v1` JSON envelope from a Visualizer frame, resource provider, and source provenance.
- `browser-submission.mjs` validates the envelope and returns a detached, deeply immutable snapshot.
- `browser-webgpu-backend.mjs` consumes that snapshot using a host-supplied WebGPU device, configured canvas context, and format. Visualize owns logical resource realization and draw submission; the host owns device/context creation and teardown.
- Visualize's exact-head Build and test workflow includes C# frame export, browser transport validation, headless Chromium WebGPU execution, pixel capture, and artifact upload. At the pinned revision the exact-head Build/test, Sith Policy, Renderer-to-Visualize, Capsule Clinic, and Pages artifact workflows passed. Pages deployment was skipped by its manual gate.

This is a real exporter-to-browser WebGPU path with software-adapter pixel evidence. It is not evidence of physical-GPU behavior or production performance.

### Current backend limits

At the pinned Visualize revision, the browser backend supports ordered multi-command submission, indexed non-instanced and instanced draws, depth attachment/testing, opaque and transparent pipeline variants, single- and double-sided variants, and geometry/instance buffer reuse by resource identity/revision. The backend does not yet realize retained-image composition records. Browser geometry transport currently exports position XYZ only; CPU-side normals, UVs, and colors are not part of this transport contract, and this is not a complete material or lighting system. The host still owns device/context lifecycle, configuration, resize, and device-loss recovery. The Visualize frame envelope carries source revision, entity/part identity, logical resource IDs/revisions, observer position, and matrices. A consuming experience must not silently claim support for unsupported command types.

## Ownership

- **FSM_UserIO** owns reusable semantic interaction contracts and source mappings. Its C# first-person sample remains a compile-verified host example, not a browser device driver.
- **Experience host** owns browser event capture, permissions, focus/visibility lifecycle, authoritative visitor state, viewport dimensions, camera pose/projection matrices, accessibility, and device/context lifecycle.
- **Visualize** owns browser-side frame validation, logical resource realization, WebGPU backend execution, and draw diagnostics.
- **Renderer** owns observer-relative representation policy and neutral frame semantics.
- **Physics** owns collision, contact, and physical locomotion. The current bounded navigation envelope is not collision-aware locomotion.
- **SingularitySFX** owns synthesis, instrument response, DSP, analysis, and audio artifacts.
- **StoryBuilder** owns canonical destination/place, route, scene/revision/beat, map placement, and return-passage identities.

## Tests

Run locally:

```sh
node --check site/assets/signal-foundry-navigation.mjs
node --check site/assets/signal-foundry-view.mjs
node --test tests/browser/signal-foundry-navigation.test.mjs tests/browser/signal-foundry-view.test.mjs
```

Both .NET CI and Pages artifact validation execute these browser contract tests. Pages validation also checks local routes/assets/fragments.

## Remaining integration gates

1. Compose an SFX-owned instrument/station scene into a real Visualizer frame and export it through the Visualize C# exporter. Do not hand-author a fake claim of live Renderer output.
2. Host that frame with Visualize's browser backend, preserving exact source/revision and entity/part/resource identities in diagnostics.
3. Expand Visualize's backend to the required draw/depth/composition capabilities before presenting a multi-object campus as complete.
4. Connect actual browser input sources to the host semantic boundary, including focus loss/cancel/lost-capture handling and accessibility alternatives.
5. Add host-owned pointer ray/hit testing and Physics-owned collision/reachability before treating station inspection as a real in-world interaction.
6. Consume StoryBuilder's selected, revision-pinned authored-scene-beat manifest after canonical Signal Foundry identities are assigned. No local canonical IDs are minted here.

This is a tested navigation and camera handoff foundation, not yet a walkable 3D scene, complete WebGPU renderer, device/VR adapter, collision solver, production input runtime, or public Pages deployment.
