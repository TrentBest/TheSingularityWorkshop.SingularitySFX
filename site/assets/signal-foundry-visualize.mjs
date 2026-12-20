import { parseVisualizerBrowserSubmission } from "../vendor/visualize/browser-submission.mjs";
import { createVisualizerWebGpuBackend } from "../vendor/visualize/browser-webgpu-backend.mjs";

const canvas = document.querySelector("#sfx-visualize-surface");
const renderButton = document.querySelector("#render-dotnet-spectrum");
const status = document.querySelector("#visualize-spectrum-status");
const sourceLink = document.querySelector("#visualize-spectrum-source");
let device = null;
let context = null;
let backend = null;
let submission = null;
let disposed = false;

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
    report("Host WebGPU device lost: " + info.message + ". Reload to create a new device.");
  });
}

async function loadSubmission() {
  const response = await fetch("./assets/singularitysfx-spectrum.visualize.json", { cache: "no-store" });
  if (!response.ok) throw new Error("The Pages artifact does not contain the generated .NET Visualize frame (" + response.status + ").");
  const json = await response.text();
  submission = parseVisualizerBrowserSubmission(json);
  if (submission.source.sourceId !== "singularitysfx.spectrum-analysis" ||
      submission.source.sourceRevision !== 2 ||
      submission.commands.length !== 4 ||
      submission.geometries.length !== 4) {
    throw new Error("The generated frame does not match the expected SFX spectrum specimen contract.");
  }
  sourceLink.href = "https://github.com/TrentBest/TheSingularityWorkshop.SingularitySFX/blob/development/samples/VisualizeSpectrumBridge/Program.cs";
  sourceLink.hidden = false;
  return submission;
}

renderButton.addEventListener("click", async () => {
  renderButton.disabled = true;
  try {
    report("Loading the .NET-generated SFX spectrum frame…");
    const frame = submission ?? await loadSubmission();
    await initializeHost();
    const result = backend.render(frame);
    report(
      "PIXEL SUBMISSION SENT TO HOST WEBGPU QUEUE\n" +
      "source: " + result.sourceId + " @ revision " + result.sourceRevision + "\n" +
      "draw calls: " + result.drawCalls + " · indices: " + result.indexCount + "\n" +
      "geometry uploads: " + result.geometryUploadCount + "\n" +
      "This is the actual .NET SpectrumAnalyzer → Visualize C# exporter frame: one spectrum mesh plus three distinct station markers. The host owns the device and canvas; this is not yet a walkable campus or physical-GPU performance claim."
    );
  } catch (error) {
    report("SFX frame render unavailable: " + (error?.stack ?? error?.message ?? String(error)));
  } finally {
    renderButton.disabled = false;
  }
});

function disposeHost() {
  if (disposed) return;
  disposed = true;
  backend?.dispose();
  backend = null;
  context?.unconfigure();
  context = null;
  device?.destroy();
  device = null;
}
window.addEventListener("pagehide", disposeHost, { once: true });
