# Impulse-response energy decay analysis

`ImpulseResponseEnergyDecayAnalyzer` computes a bounded, offline, mono, Schroeder-style backward-integrated energy decay curve from an existing `AcousticImpulseResponse`.

For response samples (h[n]), the total discrete energy is

[
E_0 = sum_{n=0}^{N-1} h[n]^2
]

and the remaining integrated energy at frame (k) is

[
E[k] = sum_{n=k}^{N-1} h[n]^2.
]

Each result point reports

[
L[k] = 10 log_{10}\left(\frac{E[k]}{E_0}\right)
]

relative to total response energy. Frame time is (k/f_s). The reported curve starts at 0 dB and is non-increasing. When the remaining energy is zero, the analyzer reports its finite floor of -120 dB rather than negative infinity.

## Contract

- Input is the existing immutable, bounded mono `AcousticImpulseResponse`; its sample rate and identity are retained.
- Output contains one immutable point per response frame, with frame index, time in seconds, and relative integrated-energy level in decibels.
- A response containing only zero samples is rejected because its relative energy curve is undefined.
- The analyzer does not mutate or normalize the response.
- Work is linear in response length and uses double-precision accumulation.

## Deliberate limits

This is a descriptive energy-decay curve, not an RT60 or EDT estimator. It does not perform octave/third-octave filtering, regression-window selection, noise-floor compensation, frequency-dependent decay analysis, multichannel analysis, microphone calibration, or venue validation. A synthetic response is a signal-processing fixture, not evidence about a real room. Measured venue claims still require rights-cleared measurement provenance and validation.

The capability complements `SpectrumAnalyzer`: the spectrum describes frequency-bin magnitudes, while this analyzer describes the time-domain decay of integrated response energy. Neither one turns an impulse response into a position-independent room model.

## Verification

Tests cover unit-impulse normalization, sample-time mapping, backward integration, monotonicity, finite floor behavior, null input, and zero-energy rejection.
