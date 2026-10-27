# Native Pathfinder minions, v1.9.4

`patch.js` exports pure `patchRuntime(source)` and `assets()`. It never writes to
`game/`. The unified 1.9.4 composer installs the returned 18 content-addressed
files (891,930 bytes). `separation.js` is the independently tested gameplay
formation fix; it is composed separately by the release tool.

| Existing role | Blue | Red | Native IDs |
| --- | --- | --- | --- |
| melee | SK1 | SK2 | `enemy_1212_mtrfol`, `_2` |
| ranged | SK3 | SK4 | `enemy_1213_mtrsnp`, `_2` |
| siege / heavy melee | SK9 | SK10 | `enemy_1216_cansld`, `_2` |

Identity comes from the installed client's actual `enemy_handbook_table`:
`native-assets.json.handbook` records each `enemyIndex` string's containing
FlatBuffer table, the adjacent `enemyId`, source bundle/CAB/object ID and hashes.
`export_native.py` re-reads these six original records and traverses the selected
prefabs through each object's own CAB references. Object IDs are strings so
JavaScript cannot round the native 64-bit identities.

Textures retain native RGB and native separate alpha, without repainting,
recoloring, resampling or using the user's screenshots as textures. Atlas UVs
and Spine 3.8.99 skeleton data remain native. The initial rejected 1238-family
selection is stored only under ignored `reports/minions194/rejected-1238/` and
is excluded from the final metadata and assets list.

All six use native Idle, Move and Die. Heavy units use the prefab's actual
`Attack_A` direct melee ability; the original `Attack_B` cannon animation is
retained in the resource but is not substituted for this game's existing melee
heavy-unit rules. Attack playback may finish after the short snapshot attack
flag, and its playback rate fits the existing attack cooldown. No attack
damage, range, wave, terrain collision or world-coordinate offsets are added by
the visual adapter.

Ordinary units are 5.148 world units tall; heavy units are 6.072. The visual-only
role scales are maintained in `patch.js` as `BODY_SCALE`: 0.78 for melee/ranged,
0.92 for heavy units. This increases the previous bodies by 21.875% and 21.053%
respectively; it does not change authoritative collision, hit or lane rules. Actual world
feet and original facing drive native screen projection. Minions are sorted by
camera depth, with narrow 3/4-pixel health bars and bounded local screen-space
bar avoidance. Bodies keep their true world position. The separate formation
fix addresses actual near-coincident minion positions.

Six shared texture atlases are retained between scenes to prevent first-wave
fallbacks. Every minion receives its own skeleton/state. Visible deaths create
at most 64 render-only corpses for the native one-second Die animation; these
never enter targeting, collision, gameplay entity or network arrays. Scene
reset removes these references. Full cache disposal is rejected during a live
native-minion scene and verifies deletion of the original GL texture handles
after leaving it.

Validation commands:

```text
node tools/test-minions194.cjs
node tools/test-minions194-browser.cjs --separation
node tools/test-minions194.cjs --installed --game=PATH
node tools/test-minions194-browser.cjs --installed --game=PATH --expected-sha=SHA256
```

GPU acceptance reports identify candidate versus installed resources and record
hardware renderer, source hashes, exact native model IDs/animations, natural
two-wave world distance distributions, screenshots, compact-bar overlaps,
one-second death and 20 actual scene resets. Screenshots do not establish a
hardware frame-rate benchmark.
