import test from "node:test";
import assert from "node:assert/strict";
import {
  applyFoundryNavigationIntent,
  createFoundryInspectIntent,
  createFoundryLookIntent,
  createFoundryMoveIntent,
  createFoundryNavigationState,
  createFoundrySourceReleaseIntent
} from "../../site/assets/signal-foundry-navigation.mjs";

test("keyboard and touch-style sources converge on one source-neutral movement intent", () => {
  const keyboard = createFoundryMoveIntent(1, 0, "keyboard", "move-1");
  const touch = createFoundryMoveIntent(1, 0, "touch", "move-2");
  assert.equal(keyboard.intent.name, "workshop.navigation.move");
  assert.equal(touch.intent.name, keyboard.intent.name);
  assert.deepEqual(keyboard.payload.data, touch.payload.data);
});

test("movement follows camera yaw and preserves vertical position", () => {
  const state = createFoundryNavigationState([0, 1.6, 0], 0, 0);
  const intent = createFoundryMoveIntent(1, 0, "keyboard", "move-forward");
  const result = applyFoundryNavigationIntent(state, intent, { deltaSeconds: 0.1 });
  assert.ok(result.state.position[2] < 0);
  assert.equal(result.state.position[1], 1.6);
});

test("diagonal movement is normalized and suspended-frame time is capped", () => {
  const state = createFoundryNavigationState();
  const diagonal = createFoundryMoveIntent(1, 1, "keyboard", "diagonal");
  const result = applyFoundryNavigationIntent(state, diagonal, { deltaSeconds: 4, speed: 2 });
  assert.ok(Math.abs(Math.hypot(result.state.position[0], result.state.position[2]) - 0.2) < 1e-9);
});

test("look rotates independently, wraps yaw, and clamps pitch", () => {
  const state = createFoundryNavigationState([0, 1.6, 0], 179, 75);
  const look = createFoundryLookIntent(5, 30, "pointer", "look-1");
  const result = applyFoundryNavigationIntent(state, look);
  assert.equal(result.state.yawDegrees, -176);
  assert.equal(result.state.pitchDegrees, 80);
  assert.deepEqual(result.state.position, state.position);
});

test("movement remains inside the authored presentation envelope", () => {
  const state = createFoundryNavigationState([5.99, 1.6, 0]);
  const intent = createFoundryMoveIntent(0, 1, "keyboard", "bound");
  const result = applyFoundryNavigationIntent(state, intent, {
    deltaSeconds: 0.1,
    bounds: { minX: -6, maxX: 6, minZ: -8, maxZ: 8 }
  });
  assert.equal(result.state.position[0], 6);
});

test("source release produces neutral movement", () => {
  const state = createFoundryNavigationState();
  const release = createFoundrySourceReleaseIntent("keyboard", "release-1");
  const result = applyFoundryNavigationIntent(state, release, { deltaSeconds: 0.1 });
  assert.deepEqual(result.state, state);
});

test("station inspection is a distinct proximity-gated semantic intent", () => {
  const state = createFoundryNavigationState([0, 1.6, 0]);
  const inspect = createFoundryInspectIntent("source-bench", "pointer", "inspect-1");
  const stations = { "source-bench": { position: [0, 1.6, -2] } };
  const accepted = applyFoundryNavigationIntent(state, inspect, { stations, inspectRadius: 2.5 });
  const rejected = applyFoundryNavigationIntent(state, inspect, {
    stations: { "source-bench": { position: [0, 1.6, -5] } },
    inspectRadius: 2.5
  });
  assert.equal(accepted.feedback.kind, "accepted");
  assert.equal(rejected.feedback.kind, "rejected");
});

test("invalid controls and unknown intent schemas fail closed", () => {
  assert.throws(() => createFoundryMoveIntent(Number.NaN, 0, "keyboard", "bad"), RangeError);
  const state = createFoundryNavigationState();
  const malformed = {
    intent: { name: "workshop.navigation.move" },
    payload: { mediaType: "application/json", schema: "unknown.v9", data: { forward: 1, strafe: 0, yawDegrees: 0, pitchDegrees: 0 } }
  };
  assert.throws(() => applyFoundryNavigationIntent(state, malformed, { deltaSeconds: 0.1 }), /unknown navigation payload/);
});
