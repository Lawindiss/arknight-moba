# Combat feedback 194

`patch.js` is a pure source adapter consumed by the release composer. It does not
write `game/`, replace maps, alter collision, or edit the frozen 193 authors.

- Trial chest AI ignores concealed heroes in its nearby-threat gate. Ordinary
  visible targeting and the 193 blocked-cell recovery remain in place.
- Structures recognize native special-shield absorption as a landed attack.
  Config extends tower heat from three to six; initial damage, the first three
  heat levels, attack interval and three-second disengagement reset are retained.
- Existing enemy fountain regions defend themselves through their own living
  base and normal `damage`/shield/invulnerability/death pipelines. The first
  observed entry waits 0.2 seconds, then pulses every 0.5 seconds for 200 plus
  30/40/50/60 percent of current maximum HP as true damage. Leaving stops damage;
  re-entry within three seconds retains heat. Friendly actors are unaffected.
- Mon3tr native basic-attack pending closures retain the actual mode in audio
  metadata. Damage events keep their original `slot:null`. Only audio copies use
  the medical or meltdown sound-map slot. Only genuine Mon3tr basic events enter
  a small managed playback graph; Q/E/R and other actors retain the prior route.
  The graph uses the existing shared AudioContext and PCM buffers. Reset epochs
  reject late loads; clear/start/select/hidden/death/rewind stop and disconnect
  its own sources and gains.

`native-audio.json` records four already-shipped PCM WAVs verified against the
original native AudioClips and the playable char_4179_monstr signal table. No
sound files, sample-rate changes, pitch changes or other heroes' clips are added.
`verify_native_audio.py` regenerates this audit from the installed client banks.

Verification:

```
node --no-opt tools/test-combat194.cjs --installed --game=PATH --out=REPORT.json
node tools/test-combat194-browser.cjs --game=PATH --expected-sha=RUNTIME_SHA256 --out=REPORT_DIR
```

Browser verification uses real D3D11 and real WebAudio with speakers muted,
desktop and mobile emulation, actual buffer identities, cancellation, native
mode switches, continuous attacks, and twenty source/gain clear cycles per view.
This does not replace a physical Android device test or a natural-gameplay FPS
benchmark. `measure-defense194.cjs` includes an intentionally extreme target
continuously healed through native `heal` to stress legal lifesteal. Surviving
that artificial target does not establish survival against an ordinary player.
