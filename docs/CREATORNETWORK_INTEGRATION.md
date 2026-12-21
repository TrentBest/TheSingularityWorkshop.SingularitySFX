# CreatorNetwork integration evidence

**Status date:** 2026-12-18  
**Pinned SingularitySFX source revision:** [`60ee8490294638ee2ebbdf1e2bc25bb1442ea85217800234c9f691a08465a75a`](https://github.com/TrentBest/TheSingularityWorkshop.SingularitySFX/commit/60ee8490294638ee2ebbdf1e2bc25bb1442ea85217800234c9f691a08465a75a)  
**Verified CreatorNetwork source checkpoint:** [`7215f8fefc94154c3de4c5a3e53bbadc64068c5a`](https://github.com/TrentBest/TheSingularityWorkshop.CreatorNetwork/commit/7215f8fefc94154c3de4c5a3e53bbadc64068c5a)

## Verified vertical slice

CreatorNetwork's source-pinned integration test invokes the actual SingularitySFX implementation and exercises this local authoring handoff:

```text
SineToneRenderer
  → SignalProcessorPipeline (fixed ordered, named stages)
      → LinearAdsrEnvelopeProcessor
      → LinearGainProcessor
      → TremoloProcessor
      → LowPassFilterProcessor
      → HighPassFilterProcessor
      → BandPassFilterProcessor
      → NotchFilterProcessor
  → Pcm16WaveEncoder
  → finalized mono PCM16 RIFF/WAVE artifact
  → local Creator Node media upload
  → independent download and byte/SHA-256 verification
  → immutable CreatorProjectRevision with specialist operation/version lineage
  → idempotent commit replay and project-history read-back
```

The integration test is [SfxToCreatorProjectRevisionTests.cs](https://github.com/TrentBest/TheSingularityWorkshop.CreatorNetwork/blob/development/tests/CreatorNetwork.SingularitySFX.Integration.Tests/SfxToCreatorProjectRevisionTests.cs). It verifies the pinned source revision in operation lineage, artifact metadata/digest, idempotent commit replay, and independently downloaded stored bytes.

## Exact-head verification

At CreatorNetwork source checkpoint `7215f8fefc94154c3de4c5a3e53bbadc64068c5a`:

- [.NET 10 CI #50428628574](https://github.com/TrentBest/TheSingularityWorkshop.CreatorNetwork/actions/runs/50428628574) — passed.
- [Sith Policy #50428628559](https://github.com/TrentBest/TheSingularityWorkshop.CreatorNetwork/actions/runs/50428628559) — passed.
- [Pages artifact #50428628748](https://github.com/TrentBest/TheSingularityWorkshop.CreatorNetwork/actions/runs/50428628748) — passed.
- [CiAi evidence #50428628570](https://github.com/TrentBest/TheSingularityWorkshop.CreatorNetwork/actions/runs/50428628570) — passed.

The integration workflow pins SFX source revision `60ee8490294638ee2ebbdf1e2bc25bb1442ea85217800234c9f691a08465a75a`. Later documentation-only SFX commits do not change the source code at that pin. These results are checkpoint-specific and do not validate later CreatorNetwork commits automatically.

## Trust and ownership boundary

This proof is deliberately local and bounded:

- The CreatorNetwork test host replaces the access policy with a permissive **test fixture** and supplies a test owner scope. Neither is production authentication or authorization.
- CreatorNetwork owns creator projects, immutable revisions, publication, provenance, and finalized-media handoff.
- SingularitySFX owns sound synthesis, envelope processing, gain, modulation, filtering, and audio encoding.
- The SHA-256 digest establishes byte integrity only. It does not establish creator identity, ownership, license, redistribution permission, or audience authorization.
- The verified path is offline WAV → local Creator Node → immutable project revision → byte/digest read-back. It does not demonstrate ingestion of the new performance-control stream, MyVR/device capture, live playback, real-time scheduling, remote Creator Node, public hosting, or provider federation.

## Next domain increments

1. Extend the integration contract only when a concrete instrument-performance artifact is finalized and its metadata/provenance semantics are explicit; do not silently reinterpret raw controller or pose input as a media artifact.
2. Keep real-time capture, monitoring, playback, and scheduling behind host-owned adapters with explicit authorization and lifecycle contracts.
3. Extend channel-layout/sample-format metadata before adding multichannel or alternate encoders.
4. Extend the CreatorNetwork handoff only through a separately reviewed trusted-host authentication/authorization contract. Do not move creator revision or publication ownership into SingularitySFX.
5. Keep the verified local artifact-to-revision proof independent of any future public publishing workflow.

StoryBuilder owns canonical narrative destinations and visitor continuity. SingularitySFX proposes a distinct Signal Foundry destination; it is not assumed to be a room inside Creator Exchange. Canonical destination/place, route, scene/beat, map placement, and return-passage IDs remain StoryBuilder decisions. Consume assigned canonical IDs; do not mint parallel narrative canon. See [StoryBuilder issue #21](https://github.com/TrentBest/StoryBuilder/issues/21) and the [SingularitySFX Repository Experience Brief](STORYBUILDER_EXPERIENCE_BRIEF.md).

## Hermit's first-principles teaching handoff

Hermit's teaching workflow now consumes a machine-readable report from the CreatorNetwork integration proof:

- The report is emitted only after this integration test has rendered the WAV, committed the immutable CreatorNetwork project revision, replayed the same commit, and independently downloaded and byte-verified the stored asset. The Hermit workflow pins CreatorNetwork at `934e69f364e454faf0bfba188915adca2e65db62` and SingularitySFX at `60ee8490294638ee2ebbdf1e2bc25bb1442ea85217800234c9f691a08465a75a`.
- The report records the exact SFX source object ID, deterministic input descriptor and digest, ordered processing stages, WAV metadata and digest, CreatorNetwork project/revision identity, replay status, and independent read-back digest. It deliberately contains no media bytes, credentials, or public URL.
- Hermit validates the report and turns it into its existing immutable production journal and unpublished creator draft. The consuming workflow checks out this exact SFX source revision: `60ee8490294638ee2ebbdf1e2bc25bb1442ea85217800234c9f691a08465a75a`.
- See [Hermit's evidence adapter](https://github.com/TrentBest/TheSingularityWorkshop.Hermit/blob/development/src/hermit-sfx-first-principles-lesson.js), [cross-repository workflow](https://github.com/TrentBest/TheSingularityWorkshop.Hermit/blob/development/.github/workflows/creatornetwork-local-publication.yml), and [Hermit #13](https://github.com/TrentBest/TheSingularityWorkshop.Hermit/issues/13).

This handoff is a reproducible CI lesson, not a live audio capability in Hermit's browser or desktop host. SFX remains the sound-authoring authority; CreatorNetwork remains the project/media authority; Hermit narrates and preserves evidence. The lesson remains unpublished pending creator review, rights review, host authorization, and explicit publication approval.
