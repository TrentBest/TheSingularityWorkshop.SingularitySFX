# Offline spectrum analysis

`SpectrumAnalyzer` is the general-purpose frequency-bin analysis primitive in `SingularitySFX.Core.Analysis`. It complements `ModalProjectionAnalyzer`, which evaluates selected ideal-string mode frequencies only.

## Input and bounds

- Input is one `RenderedSignal`: mono float32 samples with an explicit sample rate.
- At least three frames are required so the Hann window is defined.
- Every input sample must be finite.
- A zero `transformSize` selects the smallest power of two that contains the source.
- An explicit transform size must be a power of two, must contain every source frame, and cannot exceed 1,048,576 samples.
- If the transform is larger than the source, the remaining FFT input is zero-padded. The reported `FrameCount` remains the original source length.

## Window and spectrum convention

For source frame `n` in a signal of `N` frames, the analyzer applies the symmetric Hann window:

$
w[n] = \\frac{1}{2}\\left(1-\\cos\\left(\\frac{2\\pi n}{N-1}\\right)\\right)
$

The windowed samples are transformed with a radix-2 Cooley-Tukey FFT. The one-sided result includes bins `k=0` through `k=M/2`, where `M` is the transform size.

$
\\Delta f = \\frac{f_s}{M}, \\qquad f_k = k\\Delta f
$

Each bin reports a window-sum-corrected sinusoidal peak-amplitude estimate:

$
A_k = \\frac{c_k |X[k]|}{\\sum_n w[n]}
$

where `c_k=1` for DC and Nyquist, and `c_k=2` for interior positive-frequency bins. This convention recovers the peak amplitude of a bin-centered sinusoid under the selected window; it is not a power spectral density or integrated-band energy.

## Result semantics

`SpectrumAnalysisResult` preserves the source sample rate and frame count, selected transform size, frequency resolution, Hann-window coefficient sum, and a read-only list of immutable `SpectrumBin` values. Each bin carries its zero-based index, center frequency in hertz, and peak-amplitude estimate in the source sample units.

## Deliberate limits

This is bounded offline mono analysis. It does not perform peak interpolation/tracking, spectral averaging, power or PSD estimation, time-frequency spectrograms, phase reconstruction, source separation, note transcription, sample-rate conversion, time alignment, or instrument/room calibration. Finite-window leakage and scalloping remain; the result is evidence about the supplied samples, not proof of a physical source or calibrated acoustic pressure.

The Signal Foundry browser preview contains an independent JavaScript reference implementation so visitors can inspect a spectrum generated from its own browser-side specimen. It is not a call into the .NET assembly, and browser/.NET floating-point results are not asserted to be byte-identical.

## Verification

`SpectrumAnalyzerTests` cover bin-centered amplitude recovery, frequency-bin spacing, DC-through-Nyquist shape, explicit zero padding, invalid transform sizes, too-short input, and null input. The browser reference has a separate Node test suite. Neither test suite establishes calibrated measurement accuracy.
