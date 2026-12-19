import test from "node:test";
import assert from "node:assert/strict";
import { analyzeSpectrum } from "../../site/assets/signal-foundry-spectrum.mjs";

test("spectrum reference reports a bin-centered tone with corrected peak amplitude", () => {
  const sampleRateHz = 48_000;
  const frameCount = 1_024;
  const frequencyHz = 750;
  const amplitude = 0.6;
  const samples = Float32Array.from(
    { length: frameCount },
    (_, frame) => amplitude * Math.sin(2 * Math.PI * frequencyHz * frame / sampleRateHz)
  );

  const result = analyzeSpectrum(samples, sampleRateHz);
  const peak = result.bins[16];

  assert.equal(result.transformSize, frameCount);
  assert.equal(result.bins.length, frameCount / 2 + 1);
  assert.equal(peak.frequencyHz, frequencyHz);
  assert.ok(Math.abs(peak.peakAmplitude - amplitude) < 0.001);
  assert.equal(result.bins.at(-1).frequencyHz, sampleRateHz / 2);
  assert.equal(Object.isFrozen(result), true);
  assert.equal(Object.isFrozen(result.bins), true);
});

test("spectrum reference zero pads while preserving source frame count", () => {
  const samples = Float32Array.from({ length: 1_025 }, (_, i) => Math.sin(i));
  const result = analyzeSpectrum(samples, 48_000, 2_048);

  assert.equal(result.frameCount, 1_025);
  assert.equal(result.transformSize, 2_048);
  assert.equal(result.bins.length, 1_025);
  assert.equal(result.frequencyResolutionHz, 48_000 / 2_048);
});

test("spectrum reference rejects invalid sample and transform contracts", () => {
  assert.throws(() => analyzeSpectrum([1, 2], 48_000), RangeError);
  assert.throws(() => analyzeSpectrum([0, 1, 0], 0), RangeError);
  assert.throws(() => analyzeSpectrum([0, Number.NaN, 0], 48_000), TypeError);
  assert.throws(() => analyzeSpectrum([0, 1, 0], 48_000, 4), RangeError);
  assert.throws(() => analyzeSpectrum([0, 1, 0], 48_000, 3), RangeError);
});
