const stages = {
  source: {
    kicker: "SOURCE GENERATION", title: "Begin with an explicit source.",
    description: "Sine, additive harmonic, seeded uniform-noise, and linear swept-sine renderers create bounded offline mono float32 signals from explicit requests.",
    status: "IMPLEMENTED · TESTED", owner: "SINGULARITYSFX CORE",
    note: "A swept sine is an excitation stimulus—not an acoustic measurement. Seeded noise is repeatable, not cryptographic."
  },
  shape: {
    kicker: "AMPLITUDE & MODULATION", title: "Give the signal a contour.",
    description: "The current processor set includes a linear ADSR envelope, linear gain, and deterministic sinusoidal tremolo. Each transforms an existing signal without mutating its input.",
    status: "IMPLEMENTED · TESTED", owner: "SINGULARITYSFX CORE",
    note: "These are bounded offline transforms. They are not a real-time automation lane, modulation matrix, or performance scheduler."
  },
  filter: {
    kicker: "FREQUENCY SHAPING", title: "Choose what passes through.",
    description: "Four second-order biquad processors provide low-pass, high-pass, band-pass, and notch responses with explicit frequency and Q constraints.",
    status: "IMPLEMENTED · TESTED", owner: "SINGULARITYSFX CORE",
    note: "A tested starter set—not a complete DSP suite. Filter behavior is verified with focused response and validation tests."
  },
  pipeline: {
    kicker: "ORDERED PROCESSING", title: "Order is part of the sound.",
    description: "SignalProcessorPipeline snapshots named stages and executes them in order, preserving sample rate, channel count, and frame count while identifying a failing stage.",
    status: "IMPLEMENTED · TESTED", owner: "SINGULARITYSFX CORE",
    note: "This is an immutable offline sequence, not a live graph editor, plug-in host, or real-time scheduler."
  },
  encode: {
    kicker: "FINALIZED ARTIFACT", title: "Make the result portable.",
    description: "Pcm16WaveEncoder emits a mono PCM16 RIFF/WAVE artifact with canonical little-endian headers and a SHA-256 content digest.",
    status: "IMPLEMENTED · TESTED", owner: "SFX → CREATORNETWORK HANDOFF",
    note: "CreatorNetwork's pinned integration test verifies byte/digest read-back and immutable project-revision handoff. The test host is not production authorization or public media hosting."
  }
};

const buttons = [...document.querySelectorAll("[data-stage]")];
const fields = {
  kicker: document.querySelector("#stage-kicker"),
  title: document.querySelector("#stage-title"),
  description: document.querySelector("#stage-description"),
  status: document.querySelector("#stage-status"),
  owner: document.querySelector("#stage-owner"),
  note: document.querySelector("#stage-note")
};

function selectStage(key) {
  const stage = stages[key];
  if (!stage) return;
  for (const button of buttons) {
    const selected = button.dataset.stage === key;
    button.classList.toggle("active", selected);
    button.setAttribute("aria-pressed", String(selected));
  }
  for (const [field, value] of Object.entries(stage)) fields[field].textContent = value;
}

for (const button of buttons) {
  button.addEventListener("click", () => selectStage(button.dataset.stage));
}
