const MAX_TRANSFORM_SIZE = 1_048_576;

/**
 * Browser-side reference spectrum. This mirrors the SFX analysis contract but
 * runs independently in JavaScript; it is not a call into the .NET assembly.
 */
export function analyzeSpectrum(samples, sampleRateHz, transformSize = 0) {
  if (!samples || !Number.isSafeInteger(samples.length) || samples.length < 3) {
    throw new RangeError("At least three source frames are required.");
  }
  if (!Number.isSafeInteger(sampleRateHz) || sampleRateHz <= 0) {
    throw new RangeError("Sample rate must be a positive safe integer.");
  }
  if (transformSize === 0) {
    transformSize = 1;
    while (transformSize < samples.length && transformSize < MAX_TRANSFORM_SIZE) {
      transformSize <<= 1;
    }
  }
  if (!Number.isSafeInteger(transformSize) || transformSize < samples.length ||
      transformSize > MAX_TRANSFORM_SIZE || (transformSize & (transformSize - 1)) !== 0) {
    throw new RangeError("Transform size must be a supported power of two containing every source frame.");
  }

  const real = new Float64Array(transformSize);
  const imaginary = new Float64Array(transformSize);
  let windowSum = 0;
  for (let i = 0; i < samples.length; i++) {
    const sample = Number(samples[i]);
    if (!Number.isFinite(sample)) throw new TypeError("Samples must be finite.");
    const window = 0.5 - 0.5 * Math.cos(2 * Math.PI * i / (samples.length - 1));
    windowSum += window;
    real[i] = sample * window;
  }

  for (let i = 1, reversed = 0; i < transformSize; i++) {
    let bit = transformSize >> 1;
    for (; (reversed & bit) !== 0; bit >>= 1) reversed ^= bit;
    reversed ^= bit;
    if (i < reversed) {
      [real[i], real[reversed]] = [real[reversed], real[i]];
      [imaginary[i], imaginary[reversed]] = [imaginary[reversed], imaginary[i]];
    }
  }

  for (let length = 2; length <= transformSize; length <<= 1) {
    const angle = -2 * Math.PI / length;
    const stepReal = Math.cos(angle), stepImaginary = Math.sin(angle);
    const half = length >> 1;
    for (let start = 0; start < transformSize; start += length) {
      let twiddleReal = 1, twiddleImaginary = 0;
      for (let offset = 0; offset < half; offset++) {
        const even = start + offset, odd = even + half;
        const oddReal = real[odd] * twiddleReal - imaginary[odd] * twiddleImaginary;
        const oddImaginary = real[odd] * twiddleImaginary + imaginary[odd] * twiddleReal;
        real[odd] = real[even] - oddReal;
        imaginary[odd] = imaginary[even] - oddImaginary;
        real[even] += oddReal;
        imaginary[even] += oddImaginary;
        const nextReal = twiddleReal * stepReal - twiddleImaginary * stepImaginary;
        twiddleImaginary = twiddleReal * stepImaginary + twiddleImaginary * stepReal;
        twiddleReal = nextReal;
      }
    }
    if (length === transformSize) break;
  }

  const bins = [];
  for (let index = 0; index <= transformSize / 2; index++) {
    const magnitude = Math.hypot(real[index], imaginary[index]);
    const dcOrNyquist = index === 0 || index === transformSize / 2;
    bins.push(Object.freeze({
      binIndex: index,
      frequencyHz: index * sampleRateHz / transformSize,
      peakAmplitude: magnitude * (dcOrNyquist ? 1 : 2) / windowSum
    }));
  }

  return Object.freeze({
    sampleRateHz,
    frameCount: samples.length,
    transformSize,
    frequencyResolutionHz: sampleRateHz / transformSize,
    bins: Object.freeze(bins)
  });
}
