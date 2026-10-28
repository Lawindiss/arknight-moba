# EW195 compact UI adapter

This author reads only the actual `LAN.me.ew195` snapshot. It never changes combat state, cooldowns, ammunition, shadows, movement, protocols or VFX.

The local player uses the existing `playerResources194` / `playerMobileResources194` containers. No EW status rows fall back above a character. Remote EW skill rows are suppressed. At most four compact rows cover a live counter, true Q charges, fractional R reserve / active magazine, and living same-life shadows. E / R duration and real cooldown remain on the existing skill buttons.

`compact195:true` authorizes precise display text in the shared existing HUD normalizer. Legacy rows preserve their exact previous normalized shape. PC details use the existing skill tooltip; mobile details expand inside the existing touch menu. The metadata lookup is cached per match and cleared on real combat cleanup.

Core snapshot contract is recorded in `contract.json`. `test.cjs` exercises the formatting, actual gates, previous-life filtering, no-write policy, exact source restoration and pure patch idempotence. GPU acceptance must use a root-provided installed runtime SHA; these source tests do not authorize a release.

```powershell
& 'D:/CodexBuild/node22-portable/node-v22.23.4-win-x64/node.exe' --max-old-space-size=4096 art-source/ew195-ui/test.cjs --game=<actual-stage-game> --expected-sha=<actual-runtime-sha> --out=<fresh-proof.json>
```
