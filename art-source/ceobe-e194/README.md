# Ceobe E cast-time magazine

The existing E cadence uses live attack speed divided by `base149k(p).as` (fallback .76). This adapter uses the same ratio when E is accepted: `clamp(floor(10 × ratio),10,20)`. Character attack-speed growth and equipment enter live `p.as`; E rank does not enter the formula. The tiny 1e-9 arithmetic tolerance only avoids losing an integer at an IEEE-754 boundary.

The cast locks `maxCharges` and the dictionary activation state. Changing attack speed during the eight-second buff affects cadence without replenishing ammunition. Volley start/end, knife-shot events, the visible snapshot, and the existing HUD denominator read that locked maximum. Dictionary retains its once-per-cast 30% refund (at most six); it may increase total shots over the initial magazine, while remaining charges never exceed that magazine. Damage bonus remains 15%; cooldown remains 22/21/20/19/18 from end. Native animation, VFX, projectile movement and damage resolution are unchanged.

`patchCore`, `patchRuntime`, `patchConfig` are pure and strict/idempotent. `assets()` is empty. Runtime changes are restricted to the embedded core and one bounded client metadata/config block. No generated game files are written by the adapter or focused test.
