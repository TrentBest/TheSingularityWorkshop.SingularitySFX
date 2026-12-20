import assert from "node:assert/strict";
import { createServer } from "node:http";
import { readFile, mkdir, stat, writeFile } from "node:fs/promises";
import { extname, resolve, sep } from "node:path";
import { pathToFileURL } from "node:url";

const root = resolve(process.cwd());
const outputDirectory = resolve(process.env.SFX_VISUALIZE_BROWSER_PROOF_DIR ?? "./artifacts/sfx-visualize-browser-proof");
const playwrightEntry = process.env.PLAYWRIGHT_MODULE_PATH;
assert.ok(playwrightEntry, "PLAYWRIGHT_MODULE_PATH must point to the installed Playwright ESM entry.");
const { chromium } = await import(pathToFileURL(playwrightEntry).href);
await mkdir(outputDirectory, { recursive: true });

const mimeTypes = new Map([
  [".html", "text/html; charset=utf-8"],
  [".mjs", "text/javascript; charset=utf-8"],
  [".js", "text/javascript; charset=utf-8"],
  [".css", "text/css; charset=utf-8"],
  [".json", "application/json; charset=utf-8"],
  [".svg", "image/svg+xml"]
]);

const server = createServer(async (request, response) => {
  try {
    const pathname = decodeURIComponent(new URL(request.url, "http://localhost").pathname);
    const filePath = resolve(root, "." + pathname);
    if (filePath !== root && !filePath.startsWith(root + sep)) {
      response.writeHead(403).end("Forbidden");
      return;
    }
    const bytes = await readFile(filePath);
    response.writeHead(200, { "content-type": mimeTypes.get(extname(filePath)) ?? "application/octet-stream" });
    response.end(bytes);
  } catch {
    response.writeHead(404).end("Not found");
  }
});
await new Promise((resolveListen, reject) => {
  server.once("error", reject);
  server.listen(8766, "127.0.0.1", resolveListen);
});

let browser;
try {
  browser = await chromium.launch({
    headless: true,
    args: [
      "--enable-unsafe-webgpu",
      "--enable-unsafe-swiftshader",
      "--enable-features=Vulkan",
      "--enable-gpu",
      "--use-angle=swiftshader",
      "--use-vulkan=swiftshader",
      "--use-webgpu-adapter=swiftshader"
    ]
  });
  const page = await browser.newPage({ viewport: { width: 1440, height: 1200 }, deviceScaleFactor: 1 });
  const pageErrors = [];
  page.on("pageerror", error => pageErrors.push(error.message));
  await page.goto("http://127.0.0.1:8766/site/index.html#dotnet-visualize", { waitUntil: "networkidle" });

  const renderButton = page.getByRole("button", { name: "Enter Signal Foundry room" });
  assert.equal(await renderButton.isVisible(), true, "The Signal Foundry WebGPU station is missing.");
  await renderButton.click();
  await page.waitForFunction(() => {
    const status = document.querySelector("#visualize-spectrum-status")?.textContent ?? "";
    return status.startsWith("SIGNAL FOUNDRY ROOM / HOST WEBGPU") ||
      status.startsWith("SFX room render unavailable:");
  }, null, { timeout: 30000 });

  const renderStatus = await page.locator("#visualize-spectrum-status").textContent();
  assert.ok(renderStatus?.startsWith("SIGNAL FOUNDRY ROOM / HOST WEBGPU"),
    "SFX WebGPU rendering failed: " + renderStatus);
  assert.match(renderStatus, /source: singularitysfx\.spectrum-analysis @ revision 3/);
  assert.match(renderStatus, /draw calls: 8 · indices: 1788/);
  assert.match(renderStatus, /geometry uploads: 8/);
  await page.keyboard.down("w");
  await page.waitForTimeout(250);
  await page.keyboard.up("w");
  const movedStatus = await page.locator("#visualize-spectrum-status").textContent();
  const movedPosition = movedStatus.match(/observer: ([\d.-]+), ([\d.-]+), ([\d.-]+)/);
  assert.ok(movedPosition, "The host-owned camera position was not reported.");
  assert.ok(Number(movedPosition[3]) < 5,
    "WASD input did not move the host-owned camera into the room.");
  await page.keyboard.press("e");
  assert.match(await page.locator("#visualize-spectrum-status").textContent(), /Move closer to a workstation/,
    "A distant workstation inspection was not rejected.");
  await page.keyboard.down("w");
  await page.waitForTimeout(1900);
  await page.keyboard.up("w");
  await page.keyboard.press("e");
  assert.match(await page.locator("#visualize-spectrum-status").textContent(), /Instrument response bench selected/,
    "A nearby workstation inspection was not accepted.");
  const canvasBounds = await page.locator("#sfx-visualize-surface").boundingBox();
  assert.ok(canvasBounds, "The WebGPU room canvas has no visible bounds.");
  const pointerX = canvasBounds.x + canvasBounds.width / 2;
  const pointerY = canvasBounds.y + canvasBounds.height / 2;
  await page.mouse.move(pointerX, pointerY);
  await page.mouse.down();
  await page.mouse.move(pointerX + 40, pointerY, { steps: 3 });
  await page.mouse.up();
  assert.match(await page.locator("#visualize-spectrum-status").textContent(), /yaw 7\./,
    "Pointer drag did not update the host-owned camera yaw.");
  assert.deepEqual(pageErrors, [], "The Signal Foundry browser host raised an uncaught page error.");

  const canvas = page.locator("#sfx-visualize-surface");
  const screenshotPath = resolve(outputDirectory, "singularitysfx-dotnet-spectrum-webgpu.png");
  await canvas.screenshot({ path: screenshotPath });
  const screenshot = await stat(screenshotPath);
  assert.ok(screenshot.size > 1024, "The SFX WebGPU canvas screenshot is unexpectedly small.");

  const evidence = await page.evaluate(() => ({
    userAgent: navigator.userAgent,
    secureContext: isSecureContext,
    webGpuAvailable: Boolean(navigator.gpu),
    canvasWidth: document.querySelector("#sfx-visualize-surface").width,
    canvasHeight: document.querySelector("#sfx-visualize-surface").height,
    status: document.querySelector("#visualize-spectrum-status").textContent
  }));
  assert.equal(evidence.webGpuAvailable, true);
  assert.equal(evidence.canvasWidth, 1280);
  assert.equal(evidence.canvasHeight, 720);
  await writeFile(resolve(outputDirectory, "browser-proof.json"), JSON.stringify({
    schema: "singularitysfx.visualize-browser-webgpu-smoke.v1",
    source: "singularitysfx.spectrum-analysis@3",
    screenshot: "singularitysfx-dotnet-spectrum-webgpu.png",
    screenshotBytes: screenshot.size,
    evidenceClass: "HEADLESS_CHROMIUM_SWIFTSHADER_WEBGPU",
    physicalGpuClaim: false,
    ...evidence
  }, null, 2) + "\n");

  console.log("SFX_VISUALIZE_WEBGPU_PIXEL_CAPTURE=" + screenshotPath);
  console.log("SFX_VISUALIZE_WEBGPU_EVIDENCE=" + resolve(outputDirectory, "browser-proof.json"));
  console.log(evidence.status);
} finally {
  await browser?.close();
  await new Promise(resolveClose => server.close(resolveClose));
}
