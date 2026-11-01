# Wisdel skill damage ranks

Only the three empowered basic-attack multipliers change: Q 1.8/1.95/2.1/2.25/2.4, E 1.35/1.45/1.55/1.65/1.75, R 2.8/3.2/3.6. Each multiplier reads its own skill rank at actual launch through the existing attack path. Rank indexing floors/clamps invalid inputs safely. Actor AD is untouched, so shadows and aftershocks retain their original AD-based damage.

Q+E and Q+R multiply each skill once. R starts with six rounds and lasts at most22seconds; existing once-per-activation dictionary refund is retained. Q8seconds, E10seconds/interval×.8, R interval+1.5seconds, shadow cap, talents, aftershocks, equipment/balance multipliers, targeting, ranges and cooldowns are unchanged.

Pure `patchCore`, `patchRuntime`, and `patchConfig` use strict bounded source anchors. The client block refers only to actual `HEROES` and `window.__EXPANSION.config`; server LAN uses the patched JSON config. No assets, generated game files, build metadata or release stages are written by this module.
