import assert from "node:assert/strict";
import test from "node:test";
import { createFoundryNavigationState } from "../../site/assets/signal-foundry-navigation.mjs";
import { createFoundryVisualizerView } from "../../site/assets/signal-foundry-view.mjs";

const close = (actual, expected, epsilon = 1e-6) =>
  assert.ok(Math.abs(actual - expected) <= epsilon, `expected ${actual} to be within ${epsilon} of ${expected}`);

test("default pose exports a row-major view matrix facing negative Z", () => {
  const state = createFoundryNavigationState([0, 1.6, 0], 0, 0);
  const view = createFoundryVisualizerView(state, { width: 1280, height: 720 });
  assert.deepEqual(view.observerPosition, [0, 1.6, 0]);
  assert.deepEqual(view.viewMatrix, [
    1, 0, 0, 0,
    0, 1, 0, 0,
    0, 0, 1, 0,
    0, -1.6, 0, 1
  ]);
  assert.equal(view.viewMatrix.length, 16);
  assert.equal(view.projectionMatrix.length, 16);
});

test("yaw rotates the view independently of visitor translation", () => {
  const view = createFoundryVisualizerView(createFoundryNavigationState([2, 3, 4], 90, 0), { width: 800, height: 800 });
  close(view.viewMatrix[0], 0);
  close(view.viewMatrix[2], -1);
  close(view.viewMatrix[8], 1);
  close(view.viewMatrix[10], 0);
  assert.deepEqual(view.observerPosition, [2, 3, 4]);
});

test("pitch changes view orientation while preserving observer position", () => {
  const level = createFoundryVisualizerView(createFoundryNavigationState([0, 1.6, 0], 0, 0), { width: 800, height: 600 });
  const raised = createFoundryVisualizerView(createFoundryNavigationState([0, 1.6, 0], 0, 30), { width: 800, height: 600 });
  assert.notDeepEqual(raised.viewMatrix, level.viewMatrix);
  assert.deepEqual(raised.observerPosition, level.observerPosition);
});

test("projection encodes viewport aspect and right-handed WebGPU depth", () => {
  const wide = createFoundryVisualizerView(createFoundryNavigationState(), { width: 1600, height: 900 });
  const square = createFoundryVisualizerView(createFoundryNavigationState(), { width: 900, height: 900 });
  close(wide.projectionMatrix[0] / square.projectionMatrix[0], 900 / 1600);
  assert.equal(wide.projectionMatrix[11], -1);
  assert.ok(wide.projectionMatrix[10] < -1);
  assert.ok(wide.projectionMatrix[14] < 0);
});

test("returned Visualize view snapshot is immutable", () => {
  const view = createFoundryVisualizerView(createFoundryNavigationState(), { width: 1280, height: 720 });
  assert.ok(Object.isFrozen(view));
  assert.ok(Object.isFrozen(view.observerPosition));
  assert.ok(Object.isFrozen(view.viewMatrix));
  assert.ok(Object.isFrozen(view.projectionMatrix));
});

test("rejects invalid pose, viewport, and projection parameters", () => {
  assert.throws(() => createFoundryVisualizerView(null, { width: 1, height: 1 }), /navigation state/);
  assert.throws(() => createFoundryVisualizerView({ position: [0, NaN, 0], yawDegrees: 0, pitchDegrees: 0 }, { width: 1, height: 1 }), /finite numbers/);
  assert.throws(() => createFoundryVisualizerView(createFoundryNavigationState(), { width: 0, height: 1 }), /positive safe integers/);
  assert.throws(() => createFoundryVisualizerView(createFoundryNavigationState(), { width: 1, height: 1 }, { near: 0 }), /0 < near < far/);
  assert.throws(() => createFoundryVisualizerView(createFoundryNavigationState(), { width: 1, height: 1 }, { verticalFieldOfViewRadians: 3 }), /field of view/);
  assert.throws(() => createFoundryVisualizerView({ position: [0, 0, 0], yawDegrees: 0, pitchDegrees: 81 }, { width: 1, height: 1 }), /pitch/);
});
