const NAVIGATION_SCHEMA = "fsm-userio.first-person-navigation.v1";
const INSPECT_SCHEMA = "fsm-userio.station-reference.v1";
const MOVE_INTENT = "workshop.navigation.move";
const LOOK_INTENT = "workshop.navigation.look";
const INSPECT_INTENT = "workshop.navigation.inspect";

const DEFAULT_BOUNDS = Object.freeze({ minX: -6, maxX: 6, minZ: -8, maxZ: 8 });
const finite = value => typeof value === "number" && Number.isFinite(value);
const clamp = (value, min, max) => Math.max(min, Math.min(max, value));
const freezeState = state => Object.freeze({
  position: Object.freeze([...state.position]),
  yawDegrees: state.yawDegrees,
  pitchDegrees: state.pitchDegrees
});

function validateState(state) {
  if (!state || !Array.isArray(state.position) || state.position.length !== 3 ||
      !state.position.every(finite) || !finite(state.yawDegrees) || !finite(state.pitchDegrees)) {
    throw new TypeError("Navigation state requires a finite three-dimensional position, yaw, and pitch.");
  }
}

function createInteraction(intent, source, expression, schema, payload, correlationId) {
  if (typeof source !== "string" || !source.trim()) throw new TypeError("An input source label is required.");
  if (typeof correlationId !== "string" || !correlationId.trim()) throw new TypeError("A correlation ID is required.");
  return Object.freeze({
    intent: Object.freeze({ name: intent }),
    context: Object.freeze({ correlationId }),
    observation: Object.freeze({ name: source + ".observation", source }),
    expression: Object.freeze({ name: expression, source }),
    payload: Object.freeze({
      mediaType: schema === INSPECT_SCHEMA ? "text/plain" : "application/json",
      schema,
      data: payload
    })
  });
}

/** Consumer-owned browser adapter envelope; it does not claim to instantiate the C# UserIO type. */
export function createFoundryMoveIntent(forward, strafe, source, correlationId) {
  if (!finite(forward) || !finite(strafe) || Math.abs(forward) > 1 || Math.abs(strafe) > 1) {
    throw new RangeError("Movement axes must be finite and within [-1, 1].");
  }
  return createInteraction(MOVE_INTENT, source, "move.axis", NAVIGATION_SCHEMA,
    Object.freeze({ forward, strafe, yawDegrees: 0, pitchDegrees: 0 }), correlationId);
}

export function createFoundryLookIntent(yawDeltaDegrees, pitchDeltaDegrees, source, correlationId) {
  if (!finite(yawDeltaDegrees) || !finite(pitchDeltaDegrees) ||
      Math.abs(yawDeltaDegrees) > 360 || Math.abs(pitchDeltaDegrees) > 180) {
    throw new RangeError("Look deltas must be finite and within their declared limits.");
  }
  return createInteraction(LOOK_INTENT, source, "look.delta", NAVIGATION_SCHEMA,
    Object.freeze({ forward: 0, strafe: 0, yawDegrees: yawDeltaDegrees, pitchDegrees: pitchDeltaDegrees }), correlationId);
}

export function createFoundryInspectIntent(stationId, source, correlationId) {
  if (typeof stationId !== "string" || !/^[A-Za-z0-9][A-Za-z0-9._:-]{0,127}$/.test(stationId)) {
    throw new TypeError("Station ID must be a stable identifier.");
  }
  return createInteraction(INSPECT_INTENT, source, "station.inspect", INSPECT_SCHEMA, stationId, correlationId);
}

export function createFoundryNavigationState(position = [0, 1.6, 0], yawDegrees = 0, pitchDegrees = 0) {
  const state = { position, yawDegrees, pitchDegrees };
  validateState(state);
  if (pitchDegrees < -80 || pitchDegrees > 80) throw new RangeError("Initial pitch must be within [-80, 80] degrees.");
  return freezeState(state);
}

/**
 * Applies source-neutral semantic intents to host-owned camera state.
 * This is bounded presentation navigation only: it is not collision, Physics locomotion, or device capture.
 */
export function applyFoundryNavigationIntent(state, interaction, options = {}) {
  validateState(state);
  if (!interaction || typeof interaction !== "object" || !interaction.intent || !interaction.payload) {
    throw new TypeError("A semantic interaction envelope is required.");
  }
  const dt = options.deltaSeconds ?? 0;
  const speed = options.speed ?? 2.4;
  const bounds = options.bounds ?? DEFAULT_BOUNDS;
  if (!finite(dt) || dt < 0 || !finite(speed) || speed <= 0) throw new RangeError("Delta time and speed must be finite and non-negative/positive.");
  if (![bounds.minX, bounds.maxX, bounds.minZ, bounds.maxZ].every(finite) ||
      bounds.minX >= bounds.maxX || bounds.minZ >= bounds.maxZ) throw new RangeError("Navigation bounds are invalid.");

  const intent = interaction.intent.name;
  if (intent === MOVE_INTENT || intent === LOOK_INTENT) {
    if (interaction.payload.mediaType !== "application/json" || interaction.payload.schema !== NAVIGATION_SCHEMA) {
      throw new TypeError("Host rejected an unknown navigation payload contract.");
    }
    const delta = interaction.payload.data;
    if (!delta || ![delta.forward, delta.strafe, delta.yawDegrees, delta.pitchDegrees].every(finite) ||
        Math.abs(delta.forward) > 1 || Math.abs(delta.strafe) > 1 ||
        Math.abs(delta.yawDegrees) > 360 || Math.abs(delta.pitchDegrees) > 180) {
      throw new RangeError("Navigation payload contains invalid or out-of-range values.");
    }
    if (intent === LOOK_INTENT) {
      return Object.freeze({
        state: freezeState({
          ...state,
          yawDegrees: ((state.yawDegrees + delta.yawDegrees + 180) % 360 + 360) % 360 - 180,
          pitchDegrees: clamp(state.pitchDegrees + delta.pitchDegrees, -80, 80)
        }),
        feedback: Object.freeze({ kind: "accepted", message: "Look applied." })
      });
    }
    const radians = state.yawDegrees * Math.PI / 180;
    const forwardX = Math.sin(radians), forwardZ = -Math.cos(radians);
    const rightX = Math.cos(radians), rightZ = Math.sin(radians);
    let dx = forwardX * delta.forward + rightX * delta.strafe;
    let dz = forwardZ * delta.forward + rightZ * delta.strafe;
    const magnitude = Math.hypot(dx, dz);
    if (magnitude > 1) { dx /= magnitude; dz /= magnitude; }
    const elapsed = Math.min(dt, 0.1);
    return Object.freeze({
      state: freezeState({
        ...state,
        position: [
          clamp(state.position[0] + dx * speed * elapsed, bounds.minX, bounds.maxX),
          state.position[1],
          clamp(state.position[2] + dz * speed * elapsed, bounds.minZ, bounds.maxZ)
        ]
      }),
      feedback: Object.freeze({ kind: "accepted", message: "Movement applied." })
    });
  }

  if (intent === INSPECT_INTENT) {
    if (interaction.payload.mediaType !== "text/plain" || interaction.payload.schema !== INSPECT_SCHEMA ||
        typeof interaction.payload.data !== "string") {
      throw new TypeError("Host rejected an unknown station-inspection payload contract.");
    }
    const station = options.stations?.[interaction.payload.data];
    const radius = options.inspectRadius ?? 2.5;
    if (!station || !Array.isArray(station.position) || station.position.length !== 3 ||
        !station.position.every(finite) || !finite(radius) || radius <= 0) {
      return Object.freeze({ state, feedback: Object.freeze({ kind: "rejected", message: "Unknown station or invalid inspection policy." }) });
    }
    const distance = Math.hypot(
      state.position[0] - station.position[0],
      state.position[1] - station.position[1],
      state.position[2] - station.position[2]
    );
    const accepted = distance <= radius;
    return Object.freeze({
      state,
      feedback: Object.freeze({
        kind: accepted ? "accepted" : "rejected",
        message: accepted ? "Station inspection accepted." : "Station is outside inspection range."
      })
    });
  }

  throw new TypeError("Unsupported semantic navigation intent: " + String(intent));
}

/** Releasing or losing an input source emits neutral movement, preventing stuck motion. */
export function createFoundrySourceReleaseIntent(source, correlationId) {
  return createFoundryMoveIntent(0, 0, source, correlationId);
}
