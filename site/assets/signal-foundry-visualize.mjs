import { parseVisualizerBrowserSubmission } from "../vendor/visualize/browser-submission.mjs";
import { createVisualizerWebGpuBackend } from "../vendor/visualize/browser-webgpu-backend.mjs";
import {
  applyFoundryNavigationIntent,
  createFoundryInspectIntent,
  createFoundryLookIntent,
  createFoundryMoveIntent,
  createFoundryNavigationState,
  createFoundrySourceReleaseIntent
} from "./signal-foundry-navigation.mjs";
import { createFoundryVisualizerView } from "./signal-foundry-view.mjs";

const canvas = document.querySelector("#sfx-visualize-surface");
const renderButton = document.querySelector("#render-dotnet-spectrum");
const status = document.querySelector("#visualize-spectrum-status");
const sourceLink = document.querySelector("#visualize-spectrum-source");
let device = null;
let context = null;
let backend = null;
let submission = null;
let rawEnvelope = null;
let disposed = false;
let navigation = createFoundryNavigationState([0, 1.65, 5], 0, 0);
const pressed = new Set();
let animationFrame = 0;
let previousFrameTime = 0;
let pointer = null;

canvas.tabIndex = 0;
canvas.setAttribute("aria-label", "First-person Signal Foundry room with a .NET spectrum display and three instrument workstations. Click to focus, use WASD or arrow keys to move, and drag to look.");

function report(message) {
  status.textContent = message;
}

async function initializeHost() {
  if (backend) return;
  if (!navigator.gpu) throw new Error("WebGPU is unavailable. Use a compatible browser over HTTPS or localhost.");
  const adapter = await navigator.gpu.requestAdapter();
  if (!adapter) throw new Error("No compatible WebGPU adapter was found.");
  device = await adapter.requestDevice();
  context = canvas.getContext("webgpu");
  if (!context) throw new Error("Could not acquire the host canvas WebGPU context.");
  const format = navigator.gpu.getPreferredCanvasFormat();
  context.configure({ device, format, alphaMode: "opaque" });
  backend = createVisualizerWebGpuBackend({ device, context, format });
  device.lost.then(info => {
    backend?.dispose();
    backend = null;
    context?.unconfigure();
    context = null;
    device = null;
    pressed.clear();
    report("Host WebGPU device lost: " + info.message + ". Reload to create a new device.");
  });
}

async function loadSubmission() {
  const response = await fetch("./assets/singularitysfx-spectrum.visualize.json", { cache: "no-store" });
  if (!response.ok) throw new Error("The Pages artifact does not contain the generated .NET Visualize frame (" + response.status + ").");
  const json = await response.text();
  rawEnvelope = JSON.parse(json);
  submission = parseVisualizerBrowserSubmission(json);
  if (submission.source.sourceId !== "singularitysfx.spectrum-analysis" ||
      submission.source.sourceRevision !== 3 ||
      submission.commands.length !== 8 ||
      submission.geometries.length !== 8) {
    throw new Error("The generated frame does not match the expected SFX first-person room specimen contract.");
  }
  sourceLink.href = "https://github.com/TrentBest/TheSingularityWorkshop.SingularitySFX/blob/development/samples/VisualizeSpectrumBridge/Program.cs";
  sourceLink.hidden = false;
  return submission;
}

function currentFrame() {
  const view = createFoundryVisualizerView(navigation, {
    width: canvas.width,
    height: canvas.height
  });
  // Visualize intentionally brands validated immutable snapshots. Re-parse the
  // updated host view rather than spreading the branded object and bypassing validation.
  const envelope = {
    ...rawEnvelope,
    view: {
      ...rawEnvelope.view,
      observerPosition: view.observerPosition,
      viewMatrix: view.viewMatrix,
      projectionMatrix: view.projectionMatrix
    }
  };
  return parseVisualizerBrowserSubmission(JSON.stringify(envelope));
}

function drawScene() {
  if (!backend || !submission) return null;
  const result = backend.render(currentFrame());
  report(
    "SIGNAL FOUNDRY ROOM / HOST WEBGPU\n" +
    "source: " + result.sourceId + " @ revision " + result.sourceRevision + "\n" +
    "draw calls: " + result.drawCalls + " · indices: " + result.indexCount + "\n" +
    "geometry uploads: " + result.geometryUploadCount + "\n" +
    "observer: " + navigation.position.map(value => value.toFixed(2)).join(", ") +
    " · yaw " + navigation.yawDegrees.toFixed(1) + "° · pitch " + navigation.pitchDegrees.toFixed(1) + "°\n" +
    "WASD / arrows move · drag to look · click canvas to focus. Presentation bounds only; collision is not yet connected to Physics."
  );
  return result;
}

const workstationStations = Object.freeze({
  "synthesis-bench": Object.freeze({ position: Object.freeze([-3.5, 0.58, -3.2]), title: "Synthesis bench" }),
  "instrument-response-bench": Object.freeze({ position: Object.freeze([0, 0.58, -3.2]), title: "Instrument response bench" }),
  "acoustic-analysis-bench": Object.freeze({ position: Object.freeze([3.5, 0.58, -3.2]), title: "Acoustic analysis bench" })
});

function inspectNearestStation() {
  const nearest = Object.entries(workstationStations)
    .map(([id, station]) => ({
      id,
      station,
      distance: Math.hypot(
        navigation.position[0] - station.position[0],
        navigation.position[1] - station.position[1],
        navigation.position[2] - station.position[2]
      )
    }))
    .sort((a, b) => a.distance - b.distance)[0];
  const intent = createFoundryInspectIntent(nearest.id, "keyboard", "foundry-inspect");
  const result = applyFoundryNavigationIntent(navigation, intent, {
    stations: workstationStations,
    inspectRadius: 2.5
  });
  drawScene();
  report(status.textContent + "\n" + (result.feedback.kind === "accepted"
    ? nearest.station.title + " selected. This station is a scene interaction stub; its specialist tool is not yet wired."
    : "Move closer to a workstation before inspecting it."));
}

function stopMovement() {
  pressed.clear();
  if (animationFrame) cancelAnimationFrame(animationFrame);
  animationFrame = 0;
  previousFrameTime = 0;
  if (backend) {
    const neutral = createFoundrySourceReleaseIntent("keyboard", "foundry-input-release");
    navigation = applyFoundryNavigationIntent(navigation, neutral).state;
    drawScene();
  }
}

function movementTick(timestamp) {
  animationFrame = 0;
  if (!backend || pressed.size === 0) return;
  const deltaSeconds = previousFrameTime ? Math.min((timestamp - previousFrameTime) / 1000, 0.1) : 0;
  previousFrameTime = timestamp;
  const forward = Number(pressed.has("w") || pressed.has("arrowup")) -
    Number(pressed.has("s") || pressed.has("arrowdown"));
  const strafe = Number(pressed.has("d") || pressed.has("arrowright")) -
    Number(pressed.has("a") || pressed.has("arrowleft"));
  const intent = createFoundryMoveIntent(forward, strafe, "keyboard", "foundry-move");
  navigation = applyFoundryNavigationIntent(navigation, intent, {
    deltaSeconds,
    speed: 3.0,
    bounds: { minX: -5.2, maxX: 5.2, minZ: -10.2, maxZ: 4.5 }
  }).state;
  drawScene();
  animationFrame = requestAnimationFrame(movementTick);
}

function startMovement() {
  if (!animationFrame && pressed.size) {
    previousFrameTime = 0;
    animationFrame = requestAnimationFrame(movementTick);
  }
}

renderButton.addEventListener("click", async () => {
  renderButton.disabled = true;
  try {
    report("Loading the .NET-generated Signal Foundry room…");
    await (submission ? Promise.resolve(submission) : loadSubmission());
    await initializeHost();
    drawScene();
    canvas.focus();
  } catch (error) {
    report("SFX room render unavailable: " + (error?.stack ?? error?.message ?? String(error)));
  } finally {
    renderButton.disabled = false;
  }
});

canvas.addEventListener("keydown", event => {
  const key = event.key.toLowerCase();
  if (key === "e" && !event.repeat) {
    event.preventDefault();
    if (backend) inspectNearestStation();
    return;
  }
  if (!["w", "a", "s", "d", "arrowup", "arrowdown", "arrowleft", "arrowright"].includes(key)) return;
  event.preventDefault();
  pressed.add(key);
  startMovement();
});
canvas.addEventListener("keyup", event => {
  const wasPressed = pressed.delete(event.key.toLowerCase());
  if (wasPressed && pressed.size === 0) stopMovement();
});
canvas.addEventListener("blur", stopMovement);

canvas.addEventListener("pointerdown", event => {
  canvas.focus();
  pointer = { id: event.pointerId, x: event.clientX, y: event.clientY };
  canvas.setPointerCapture(event.pointerId);
});
canvas.addEventListener("pointermove", event => {
  if (!pointer || pointer.id !== event.pointerId) return;
  const dx = event.clientX - pointer.x;
  const dy = event.clientY - pointer.y;
  pointer.x = event.clientX;
  pointer.y = event.clientY;
  const look = createFoundryLookIntent(dx * 0.18, dy * -0.18, "pointer", "foundry-look");
  navigation = applyFoundryNavigationIntent(navigation, look).state;
  if (backend) drawScene();
});
function releasePointer(event) {
  if (pointer?.id === event.pointerId) pointer = null;
}
canvas.addEventListener("pointerup", releasePointer);
canvas.addEventListener("pointercancel", releasePointer);
canvas.addEventListener("lostpointercapture", () => { pointer = null; });
window.addEventListener("blur", stopMovement);

function disposeHost() {
  if (disposed) return;
  disposed = true;
  stopMovement();
  pointer = null;
  backend?.dispose();
  backend = null;
  context?.unconfigure();
  context = null;
  device?.destroy();
  device = null;
}
window.addEventListener("pagehide", disposeHost, { once: true });
