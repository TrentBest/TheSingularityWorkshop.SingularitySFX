# CreatorNetwork integration evidence

**Status date:** 2026-12-16 (latest verified run: 2026-12-17 UTC)  
**SingularitySFX source revision consumed by CreatorNetwork:** [`2e674684e48077dd13b3d0d6b6371cebe42811e45b434e41b6ed6c50f33d1cb3`](https://github.com/TrentBest/TheSingularityWorkshop.SingularitySFX/commit/2e674684e48077dd13b3d0d6b6371cebe42811e45b434e41b6ed6c50f33d1cb3)  
**CreatorNetwork integration source checkpoint:** [`587e56230d1469a606b0a83db80065c371e08b87`](https://github.com/TrentBest/TheSingularityWorkshop.CreatorNetwork/commit/587e56230d1469a606b0a83db80065c371e08b87)

## Verified vertical slice

CreatorNetwork's integration test invokes the actual SingularitySFX implementation and exercises this complete local authoring handoff:

```text
SineToneRenderer
  → LinearAdsrEnvelopeProcessor
  → LinearGainProcessor
  → Pcm16WaveEncoder
  → finalized mono PCM16 RIFF/WAVE artifact
  → Creator Node media upload
  → independent download and byte/SHA-256 verification
  → immutable CreatorProjectRevision with specialist operation/version lineage
  → idempotent commit replay and project-history read-back
```

The integration test is [SfxToCreatorProjectRevisionTests.cs](https://github.com/TrentBest/TheSingularityWorkshop.CreatorNetwork/blob/development/tests/CreatorNetwork.SingularitySFX.Integration.Tests/SfxToCreatorProjectRevisionTests.cs). It asserts the exact source revision in the operation lineage, verifies the finalized artifact metadata and digest, retries the same commit, and downloads the stored bytes through a fresh consumer read.

## Verification

- [SingularitySFX CI #49970587142](https://github.com/TrentBest/TheSingularityWorkshop.SingularitySFX/actions/runs/49970587142) — passed against the pinned source revision.
- [SingularitySFX Sith Policy #49970587152](https://github.com/TrentBest/TheSingularityWorkshop.SingularitySFX/actions/runs/49970587152) — passed.
- [CreatorNetwork CI #49971409728](https://github.com/TrentBest/TheSingularityWorkshop.CreatorNetwork/actions/runs/49971409728) — passed at the integration checkpoint, including the pinned SFX tests and the real integration test.
- [CreatorNetwork Pages artifact #49971410316](https://github.com/TrentBest/TheSingularityWorkshop.CreatorNetwork/actions/runs/49971410316) — artifact validation/upload passed; the separate deployment job was skipped by its manual gate.

These are checkpoint-specific results. They do not validate later commits automatically.

## Trust and ownership boundary

This proof is deliberately local and bounded:

- The CreatorNetwork test host replaces the access policy with a permissive **test fixture** and supplies a test owner scope. Neither is production authentication or authorization.
- CreatorNetwork owns creator projects, immutable revisions, publication, provenance, and the finalized-media handoff.
- SingularitySFX owns sound synthesis, envelope processing, gain processing, and audio encoding.
- The SHA-256 digest establishes byte integrity only. It does not establish creator identity, ownership, license, redistribution permission, or audience authorization.
- No recording/capture, live playback, real-time scheduling, production device adapter, remote Creator Node, public hosting, or independent-provider federation is demonstrated.

## Next domain increments

The `development` branch contains separately tested `TremoloProcessor`, `LowPassFilterProcessor`, `HighPassFilterProcessor`, and `BandPassFilterProcessor` implementations. The low-pass and high-pass processors use second-order biquads with cutoff in hertz and dimensionless Q (default Butterworth Q = 1/√2), validate cutoff below Nyquist and Q in (0, 20], preserve frame count/sample rate, reject non-finite output, and do not mutate input. Low-pass exact-head CI and Sith policy both passed on development head `f99dd8495697d5ee87a96c2fdb3ed714263169521773e92c7aef126d80dbac66` ([CI #49973684901](https://github.com/TrentBest/TheSingularityWorkshop.SingularitySFX/actions/runs/49973684901), [Sith #49973684904](https://github.com/TrentBest/TheSingularityWorkshop.SingularitySFX/actions/runs/49973684904)). The high-pass implementation subsequently passed exact-head CI and Sith policy on development head `6eabe0ca8c30f680e84fff1d47877b6ca39186d64db5649818d181cf9e69c4e1` ([CI #49973951918](https://github.com/TrentBest/TheSingularityWorkshop.SingularitySFX/actions/runs/49973951918), [Sith #49973951895](https://github.com/TrentBest/TheSingularityWorkshop.SingularitySFX/actions/runs/49973951895)). The band-pass implementation subsequently passed exact-head CI and Sith policy on development head `7ad00c2911736ac6c92b84fdf7ea18b74abbdfb320cdcaea76a1aadc7f649a4d` ([CI #49978219595](https://github.com/TrentBest/TheSingularityWorkshop.SingularitySFX/actions/runs/49978219595), [Sith #49978219623](https://github.com/TrentBest/TheSingularityWorkshop.SingularitySFX/actions/runs/49978219623)). The later notch-filter increment is now on the active development branch and its exact-head checks are running; it is not yet included in CreatorNetwork's immutable `2e674684` source pin. CreatorNetwork must not claim to consume any of these newer processors until a later explicit pin update and exact-head integration verification.

1. Keep expanding the offline signal-processing vocabulary through small, composable, unit-tested operations with explicit parameter units and bounded inputs.
2. Extend filter coverage with explicit response/phase behavior and establish processor composition before advertising a general DSP graph. Low-pass, high-pass, and constant-0-dB-peak-gain band-pass biquads now exist on development; band-pass exact-head validation is pending.
3. Define channel-layout and sample-format metadata before adding multichannel or alternate encoders.
4. Keep recording/device I/O and scheduling behind host-owned adapters.
5. Build venue profiles from attributable, licensed measurement data; do not describe a profile as validated room simulation until source/receiver propagation and measured-response comparisons exist.
6. Extend the CreatorNetwork handoff only through a separately reviewed trusted-host authentication/authorization contract. Do not move creator revision or publication ownership into SingularitySFX.

StoryBuilder owns the canonical Creator Exchange destination and visitor journey. The current coordination request asks StoryBuilder to assign or explicitly defer the destination, route/place, scene/beat identities, map placement, and return passage in its destination register and Repository Experience Roster. Consume StoryBuilder's canonical IDs; do not mint parallel narrative canon. See [StoryBuilder issue #21](https://github.com/TrentBest/StoryBuilder/issues/21).
