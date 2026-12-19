# Signal Foundry first-person navigation boundary

**Status:** Implemented and tested as a browser-side, consumer-owned semantic navigation model. It is not yet wired to a 3D renderer or deployed visitor experience.

## Why this exists

The Signal Foundry needs a real first-person interaction contract before it can become a walkable Workshop scene. FSM_UserIO already demonstrates the intended semantic split in its compile-verified host sample:

- `workshop.navigation.move`
- `workshop.navigation.look`
- `workshop.navigation.inspect`

Keyboard and touch movement converge on one source-neutral intent. Pointer look remains independent. The host owns player/camera state, pitch limits, inspection proximity, and source-loss cleanup.

This repository now has a small browser consumer boundary at `site/assets/signal-foundry-navigation.mjs`. It deliberately mirrors the sample's semantic intent names and payload schema identifiers without pretending to instantiate the C# `SemanticInteraction` type or to replace FSM_UserIO.

## Implemented behavior

- Finite, bounded movement and look payload constructors with source labels and correlation IDs.
- Movement relative to the visitor's yaw, with diagonal normalization.
- Independent yaw and pitch updates; yaw wraps through a full revolution and pitch is clamped to ±80 degrees.
- Frame-delta capping at 100 ms so a suspended browser tab cannot teleport the visitor on resume.
- A bounded presentation-camera envelope; this is not collision detection or Physics locomotion.
- Distinct station inspection intents, accepted only when the host-supplied station identity and position fall within the declared inspection radius.
- Explicit neutral movement on input-source release/loss, preventing stuck movement.
- Fail-closed rejection of unknown payload schemas, malformed values, unsupported intents, and invalid bounds.
- Immutable returned state snapshots.

## Tests and CI

Run locally:

```sh
node --test tests/browser/signal-foundry-navigation.test.mjs
node --check site/assets/signal-foundry-navigation.mjs
```

The .NET CI and Pages artifact workflows both run this browser contract suite. Pages packaging also checks the module syntax and local route/asset integrity.

## Ownership and limitations

- **FSM_UserIO** owns the reusable semantic interaction contracts and source mappings. The current browser module is a consumer-side envelope adapter; it does not modify or duplicate FSM_UserIO core.
- **Host** owns actual input capture, permissions, lifecycle, authoritative visitor state, and device integration.
- **Visualize** owns the WebGPU presentation and observer application.
- **Renderer** owns observer-dependent representation policy.
- **Physics** owns collision, contact, and physical locomotion.
- **SingularitySFX** owns sound synthesis, instrument response, DSP, analysis, and audio artifacts. Navigation does not move those responsibilities into this repository.
- **StoryBuilder** owns canonical destination, route, scene/beat, map placement, and return-passage identities.

This is a tested navigation state model, not a 3D scene, pointer-ray hit test, camera-to-Visualize adapter, device driver, VR adapter, collision solver, or production input runtime. The next integration is to connect this state model through a real host-owned move/look/inspect adapter to Visualize's validated observer API, then add station hit testing and Physics-owned collision without bypassing the domain owners.
