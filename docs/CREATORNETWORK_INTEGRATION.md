# CreatorNetwork integration evidence

**Status date:** 2026-12-16 (latest verified run: 2026-12-17 UTC)  
**SingularitySFX source revision consumed by CreatorNetwork:** [`758b9b02ae4a8de0add4924b2e19d55561a57b5d18d4f4e10f614416da7cd0df`](https://github.com/TrentBest/TheSingularityWorkshop.SingularitySFX/commit/758b9b02ae4a8de0add4924b2e19d55561a57b5d18d4f4e10f614416da7cd0df)  
**CreatorNetwork integration source checkpoint:** [`1585fe1fb27e8d5526d2f5a19df0550163f1bcd1`](https://github.com/TrentBest/TheSingularityWorkshop.CreatorNetwork/commit/1585fe1fb27e8d5526d2f5a19df0550163f1bcd1)

## Verified vertical slice

CreatorNetwork's integration test invokes the actual SingularitySFX implementation and exercises this complete local authoring handoff:

```text
SineToneRenderer
  → LinearAdsrEnvelopeProcessor
  → LinearGainProcessor
  → TremoloProcessor
  → LowPassFilterProcessor
  → HighPassFilterProcessor
  → BandPassFilterProcessor
  → NotchFilterProcessor
  → Pcm16WaveEncoder
  → finalized mono PCM16 RIFF/WAVE artifact
  → Creator Node media upload
  → independent download and byte/SHA-256 verification
  → immutable CreatorProjectRevision with specialist operation/version lineage
  → idempotent commit replay and project-history read-back
```

The integration test is [SfxToCreatorProjectRevisionTests.cs](https://github.com/TrentBest/TheSingularityWorkshop.CreatorNetwork/blob/development/tests/CreatorNetwork.SingularitySFX.Integration.Tests/SfxToCreatorProjectRevisionTests.cs). It asserts the exact source revision in the operation lineage, verifies the finalized artifact metadata and digest, retries the same commit, and downloads the stored bytes through a fresh consumer read.

## Verification

- [SingularitySFX CI #49978654327](https://github.com/TrentBest/TheSingularityWorkshop.SingularitySFX/actions/runs/49978654327) — passed on the exact pinned source revision, including the notch-filter response/validation tests.
- [SingularitySFX Sith Policy #49978654303](https://github.com/TrentBest/TheSingularityWorkshop.SingularitySFX/actions/runs/49978654303) — passed on the exact pinned source revision.
- [CreatorNetwork CI #49978708722](https://github.com/TrentBest/TheSingularityWorkshop.CreatorNetwork/actions/runs/49978708722) — passed on CreatorNetwork checkpoint `1585fe1`, including the pinned SingularitySFX core tests and the expanded real integration test. The workflow verified the exact SFX source pin before building and testing.
- [CreatorNetwork Pages artifact #49978881380](https://github.com/TrentBest/TheSingularityWorkshop.CreatorNetwork/actions/runs/49978881380) — artifact validation/upload passed; the separate deployment job was skipped by its manual gate.

These are checkpoint-specific results. They do not validate later commits automatically.

## Trust and ownership boundary

This proof is deliberately local and bounded:

- The CreatorNetwork test host replaces the access policy with a permissive **test fixture** and supplies a test owner scope. Neither is production authentication or authorization.
- CreatorNetwork owns creator projects, immutable revisions, publication, provenance, and the finalized-media handoff.
- SingularitySFX owns sound synthesis, envelope processing, gain, modulation, filtering, and audio encoding.
- The SHA-256 digest establishes byte integrity only. It does not establish creator identity, ownership, license, redistribution permission, or audience authorization.
- No recording/capture, live playback, real-time scheduling, production device adapter, remote Creator Node, public hosting, or independent-provider federation is demonstrated.

## Next domain increments

The pinned source revision `758b9b02ae4a8de0add4924b2e19d55561a57b5d18d4f4e10f614416da7cd0df` includes the separately tested `TremoloProcessor`, `LowPassFilterProcessor`, `HighPassFilterProcessor`, `BandPassFilterProcessor`, and `NotchFilterProcessor`. Low-pass and high-pass use second-order biquads with cutoff in hertz and dimensionless Q (default Butterworth Q = 1/√2); all filters validate their bounded frequency/Q contracts, preserve sample rate and frame count, reject non-finite output, and do not mutate input. The notch processor's exact-head CI and Sith checks passed in runs [#49978654327](https://github.com/TrentBest/TheSingularityWorkshop.SingularitySFX/actions/runs/49978654327) and [#49978654303](https://github.com/TrentBest/TheSingularityWorkshop.SingularitySFX/actions/runs/49978654303). CreatorNetwork now pins this exact source revision and its end-to-end test invokes all of these processors before PCM16 encoding; exact integration validation passed in [CreatorNetwork CI #49978708722](https://github.com/TrentBest/TheSingularityWorkshop.CreatorNetwork/actions/runs/49978708722).

1. Keep expanding the offline signal-processing vocabulary through small, composable, unit-tested operations with explicit parameter units and bounded inputs.
2. Establish explicit processor ordering and a composable offline processing graph before advertising general DSP graph capabilities; the current processors are individually composable but no general graph API is implemented.
3. Define channel-layout and sample-format metadata before adding multichannel or alternate encoders.
4. Keep recording/device I/O and scheduling behind host-owned adapters.
5. Build venue profiles from attributable, licensed measurement data; do not describe a profile as validated room simulation until source/receiver propagation and measured-response comparisons exist.
6. Extend the CreatorNetwork handoff only through a separately reviewed trusted-host authentication/authorization contract. Do not move creator revision or publication ownership into SingularitySFX.

StoryBuilder owns the canonical Creator Exchange destination and visitor journey. The current coordination request asks StoryBuilder to assign or explicitly defer the destination, route/place, scene/beat identities, map placement, and return passage in its destination register and Repository Experience Roster. Consume StoryBuilder's canonical IDs; do not mint parallel narrative canon. See [StoryBuilder issue #21](https://github.com/TrentBest/StoryBuilder/issues/21) and the [SingularitySFX Repository Experience Brief](STORYBUILDER_EXPERIENCE_BRIEF.md).
