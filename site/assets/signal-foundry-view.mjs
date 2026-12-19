const finite = value => typeof value === "number" && Number.isFinite(value);

function vector3(value, name) {
  if (!Array.isArray(value) || value.length !== 3 || !value.every(finite)) {
    throw new TypeError(name + " must contain three finite numbers.");
  }
  return value.map(Number);
}

function normalize(value, name) {
  const length = Math.hypot(...value);
  if (!finite(length) || length < 1e-8) throw new RangeError(name + " must be non-zero.");
  return value.map(component => component / length);
}

function cross(a, b) {
  return [
    a[1] * b[2] - a[2] * b[1],
    a[2] * b[0] - a[0] * b[2],
    a[0] * b[1] - a[1] * b[0]
  ];
}

function dot(a, b) {
  return a[0] * b[0] + a[1] * b[1] + a[2] * b[2];
}

/**
 * Adapt the host-owned Signal Foundry visitor pose to VisualizerFrame's
 * System.Numerics-compatible row-major view/projection matrix contract.
 *
 * This produces camera matrices only. It does not render, own a WebGPU
 * device/context, perform collision, or implement pointer-ray interaction.
 */
export function createFoundryVisualizerView(state, viewport, options = {}) {
  if (!state || !Array.isArray(state.position) ||
      !finite(state.yawDegrees) || !finite(state.pitchDegrees)) {
    throw new TypeError("A valid host-owned navigation state is required.");
  }
  const eye = vector3(state.position, "state.position");
  if (state.pitchDegrees < -80 || state.pitchDegrees > 80) {
    throw new RangeError("Visitor pitch must be within [-80, 80] degrees.");
  }
  if (!viewport || !Number.isSafeInteger(viewport.width) || viewport.width <= 0 ||
      !Number.isSafeInteger(viewport.height) || viewport.height <= 0) {
    throw new RangeError("Viewport width and height must be positive safe integers.");
  }

  const fov = options.verticalFieldOfViewRadians ?? 0.86;
  const near = options.near ?? 0.1;
  const far = options.far ?? 1000;
  if (!finite(fov) || fov <= 0.1 || fov >= 2.8) {
    throw new RangeError("Vertical field of view must be finite and within (0.1, 2.8) radians.");
  }
  if (!finite(near) || !finite(far) || near <= 0 || far <= near) {
    throw new RangeError("Projection clipping planes must satisfy 0 < near < far.");
  }

  const yaw = state.yawDegrees * Math.PI / 180;
  const pitch = state.pitchDegrees * Math.PI / 180;
  const forward = [
    Math.sin(yaw) * Math.cos(pitch),
    Math.sin(pitch),
    -Math.cos(yaw) * Math.cos(pitch)
  ];
  const zAxis = normalize(forward.map(value => -value), "camera backward axis");
  const xAxis = normalize(cross([0, 1, 0], zAxis), "camera right axis");
  const yAxis = cross(zAxis, xAxis);

  // System.Numerics row-vector view matrix, serialized M11..M44.
  const viewMatrix = [
    xAxis[0], yAxis[0], zAxis[0], 0,
    xAxis[1], yAxis[1], zAxis[1], 0,
    xAxis[2], yAxis[2], zAxis[2], 0,
    -dot(xAxis, eye), -dot(yAxis, eye), -dot(zAxis, eye), 1
  ];

  // Right-handed perspective matrix with WebGPU's [0, 1] clip-depth range.
  const aspect = viewport.width / viewport.height;
  const scale = 1 / Math.tan(fov / 2);
  const projectionMatrix = [
    scale / aspect, 0, 0, 0,
    0, scale, 0, 0,
    0, 0, far / (near - far), -1,
    0, 0, near * far / (near - far), 0
  ];

  // Canonicalize IEEE-754 negative zero at the serialization boundary so
  // equivalent identity transforms have stable, language-neutral snapshots.
  const canonicalizeZero = values => values.map(value => Object.is(value, -0) ? 0 : value);
  const canonicalViewMatrix = canonicalizeZero(viewMatrix);
  const canonicalProjectionMatrix = canonicalizeZero(projectionMatrix);

  return Object.freeze({
    observerPosition: Object.freeze(eye),
    viewMatrix: Object.freeze(canonicalViewMatrix),
    projectionMatrix: Object.freeze(canonicalProjectionMatrix)
  });
}
