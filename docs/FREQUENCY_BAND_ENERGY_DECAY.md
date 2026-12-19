# Frequency-band impulse-response energy decay

`FrequencyBandEnergyDecayAnalyzer` extends the mono offline impulse-response analysis with independently filtered energy-decay curves for caller-selected center frequencies.

For each requested center frequency, the analyzer derives lower and upper cutoffs from the selected fractional-octave bandwidth:

[
f_{low}=f_c 2^{-B/2}, \qquad f_{high}=f_c 2^{B/2}
]

where (B) is the bandwidth in octaves. The current implementation applies a second-order Butterworth high-pass section followed by a second-order Butterworth low-pass section, then computes the backward-integrated squared output and normalizes it to that band's total energy.

## Contract and bounds

- Input is one immutable, bounded mono `AcousticImpulseResponse`; no resampling or source mutation occurs.
- The caller supplies 1–12 unique, finite, positive center frequencies. The default bandwidth is one octave; any positive bandwidth up to two octaves is accepted.
- Each band's cutoffs must lie strictly below Nyquist and above zero.
- Analysis is capped at 1,048,576 response frames.
- Curves retain original frame indexes and time coordinates but are decimated to at most approximately 8,193 points per band. The stride is reported explicitly; it is not hidden interpolation.
- Each band's energy normalization is independent. Curves start at 0 dB and are non-increasing.
- The result reports center/cutoff frequencies, total filtered energy, source frame count, point stride, and immutable points.

## Interpretation limits

These are descriptive filter-bank decay curves, not RT60/EDT estimates and not a standards-certified octave or one-third-octave measurement system. The current Butterworth sections are implementation-defined analysis filters; no IEC/ANSI compliance, calibrated microphone chain, noise-floor compensation, regression-window selection, frequency-dependent room validation, multichannel processing, or venue fidelity is claimed. Filter transient behavior is part of the reported result.

A synthetic impulse verifies deterministic signal processing only. Real-venue comparisons require rights-cleared measurements, documented acquisition/calibration, and separate validation. Physics remains responsible for physical propagation; this analyzer does not create a room model.

## Verification

Tests cover multiple-band metadata, finite and monotonic decay curves, frame/time preservation under decimation, and invalid bandwidth, center-frequency, duplicate-band, and band-count rejection.
