# W v1.9.5 rule adapter

`patch.js` provides pure, bounded, idempotent `patchCore`, `patchRuntime` and
`patchConfig` functions. It creates no assets and writes no game files. Use the
central compositor to install it in the server and embedded CORE23 together.

`core.js` owns the new Q souls, five-release counter, E volley and integer-quarter
R reserve. Legacy automatic souls, following, 8% coattacks and 30% reduction are
isolated. Good Gift retains its original damage/probability pipeline, with only
one delayed aftershock per entire E volley. The common attack188 windup and cancel
path remains authoritative. Owner equipment/critical-hit context follows the
actual released group; autonomous souls use their own source without equipment
triggers. Soul last hits credit the owner, including full last-hit experience;
existing allied nearby/assist rewards remain intact.

Q has two sequential charges, 14/13/12/11/10 seconds divided by haste, and costs
45 MP. E costs 70 MP, lasts ten seconds and fires three 60/65/70/75/80% AD packets
per group. R costs 100 MP, lasts at most fifteen seconds, spends four quarters per
actual release and starts its 8×initial-integer-round cooldown on ending. The
5/15/10-second lifecycle boundaries use the real Match clock. Reserved fractions
and unused rounds survive cancellation, expiry and death.

The renderer reads only authoritative `row.ew195` and visible
`snapshot.ewProjectiles195` records. Real `ew195` launch/hit/goodgiftHit events
carry owner, actor, life, group/shot IDs and impact coordinates. The original
compatibility attack/hit events are explicitly marked for bounded duplicate-FX
suppression. Live projectiles call an optional `Match.projectileFields195(q)`
hook returning `{ speedFactor, canExist }`; this adapter does not implement Logos.

`tools/test-ew195.cjs` evaluates the actual server and embedded engines. Candidate
mode composes in memory; `--installed --game=... --expected-sha=...` never patches
the tested game. Native camp fixtures shorten only the initial spawn wait, then
execute the unchanged spawn, damage, reward and charge pipelines. No GPU or
visual-quality approval is implied by these CPU tests.
