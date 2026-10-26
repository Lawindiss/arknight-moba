# Texas2 v1.9.4 feedback and audio

`feedback.js` exports pure `patchCore`, `patchConfig`, `patchRuntime`, and `assets`
adapters. It derives the bounded v1.9.3 Texas rules and presentation without
changing the original author files. The package composer must apply the feedback
runtime adapter after the original Texas visual installer and include its three
additional `assets()` entries. Audio remains the separate `audio.js` adapter using
the shared hero audio engine.

Feedback changes are limited to Q buffered movement (5 units), E/R legal blink
endpoints, matching E path contacts, the requested starting/recommended equipment,
ordinary-hero body height, genuine original walking animation, and native effect
cleanup through the existing `combatClear` chain. Collision, speed, ranges, damage,
CC, reset conditions, cooldowns, and resource costs otherwise stay unchanged.
Custom v1.7.1 item plans retain their items; Texas starting equipment uses the
requested two entries even when carrying Smite.

Walking uses `build_char_1028_texas2` from original
`chararts/char_1028_texas2.ab`, SHA-256
`02a7e9df7d3e1d81de2cad191f9acf3b7bff97220fc9dc0228e3facd1f9211c6`.
`walk-assets.json` records native object path IDs, source data hashes, decoded
pixel hashes, and final file hashes. Spine/atlas data is unchanged; the original
Texture2D is decoded to RGBA PNG without painting, generated frames, or image edits.
The 940 × 940 texture is within the existing mobile 1024 limit.

The battle model has no native Move clip. The independent original build rig has
the true 1.333333373-second Move animation. Both rigs are calibrated from visible
hair/ears to both foot soles, excluding weapons and effects, to the existing Chen
standard of 8.874898927834115 world units including the shared character scale.
Their colliders and skill bounds are not enlarged.

Validation tools support alternative `--game` folders. Browser tools require
`--expected-sha`; candidate overlays are explicitly reported as candidates and
never accepted as an installed build. Strict installed mode verifies that the
unmodified installed runtime equals the author composition. GPU runs use native
D3D11 and muted speakers. Mobile checks use an Android-sized touch viewport, not a
claim of physical Android hardware testing.

- `tools/test-texas194-feedback.cjs`: both actual game engines, new and old negative
  cases, original Move data, calibration, item IDs, idempotence and unchanged files.
- `tools/test-texas193.cjs`: all inherited 44 checks, with explicit 194 mobility
  expectations when its marker is present; v193 retains its original expectations.
- `tools/test-texas193-visuals.cjs`: all original 38 particles, 17 mesh renderers,
  material provenance and original clocks; can recompose an installed 194 runtime.
- `tools/test-texas194-feedback-browser.cjs`: actual local/remote Move, PC/mobile
  snapshots, rendered-map E/R crossing, repeated nonempty cleanup, genuine match
  exit and re-entry.
- `tools/test-texas194-audio-browser.cjs`: real input/snapshots, six original PCM
  clips, true contact IDs, hit/miss/interruption, replay, and voice cleanup. Native
  mobile model preparation is awaited before stepping or inspecting snapshots.

Only the top-level package composer writes the final game and manifest.
