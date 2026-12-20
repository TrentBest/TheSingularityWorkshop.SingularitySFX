# Music Shop Pages experience

**Status:** development preview on the `development` branch.

The Signal Foundry now links to a separate first-person-inspired Music Shop experience at `site/music-shop.html`. The opening uses original CSS-built shop scenery and motion rather than a stock video or third-party 3D framework. Visitors can skip the arrival and enter the shop directly.

## Current browser interactions

- Electric-guitar string buttons trigger short, decaying browser-generated tones.
- Piano keys trigger simple pitched tones.
- Drum pads synthesize kick, snare, hi-hat, and tom-like starter sounds.
- Synth keys use a sawtooth oscillator and visitor-controlled low-pass cutoff.
- Audio starts only after a visitor activates an instrument control.
- The recording booth requests microphone permission only after the visitor selects Record. It uses the browser MediaRecorder API, provides local playback, and offers an explicit download of the captured take.
- A visitor can experiment without an account.

## Truth and ownership boundaries

This is a browser-side interaction prototype, not a claim that the .NET SFX core is a live audio-device engine. The initial playable instrument sounds are lightweight Web Audio reference implementations; they are not yet routed through the .NET instrument renderers or the Workshop's eventual host/device adapters.

Microphone acquisition and permission lifecycle remain host/application responsibilities. The browser recording mix captures microphone input plus the page's synthesized instrument output while recording. It does not stream audio to a remote service or upload recordings to a server. The visitor can download the local take; the page does not retain it after the browser session ends.

CreatorNetwork remains the owner of creator identity, project revisions, attribution, rights/provenance declarations, and publication. The Music Shop currently links to the Creator Exchange but does not claim authenticated upload or publication integration. The next integration should reuse CreatorNetwork's existing media ingest and portable delivery contracts rather than introduce a second media store or duplicate creator project lifecycle.

Hermit is presented as the shop steward and creative guide. The current guide copy is static; a live Hermit conversational/action integration is future work. Hermit may help explain, suggest, and guide, but must not claim publication or grant rights/host authority.

## Next gates

1. Replace browser reference tones with instrument interactions routed through the supported Workshop host and SFX contracts as those capabilities become available.
2. Add a capture adapter with explicit source selection, cancellation, format metadata, bounded streaming, and failure handling.
3. Connect finalized recordings to CreatorNetwork's existing media ingest, immutable project revision, rights/provenance, and explicit publish-confirmation path.
4. Coordinate Hermit's guide role and canonical scene/beat continuity with Hermit and StoryBuilder.
5. Add browser tests for instrument interaction, permission denial, recorder lifecycle, download, accessibility, and reduced-motion behavior.

No NuGet package is published or changed by this Pages increment.

## Player-controlled mood lighting

The Music Shop includes a lighting console with a custom color picker, continuous intensity control, and five named atmosphere presets (After Hours, Blue Note, Velvet, Neon Rose, and Daylight). The selected color and intensity drive the shop's ambient wash, cinematic backdrop, instrument displays, and console preview. This is a browser-side lighting treatment; it does not yet represent physically based lights in the Workshop 3D renderer.

