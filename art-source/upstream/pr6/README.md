# PR6 minion body and lane update

Upstream: `origin/pr-6`, head `eb25978e59416a2064f6ac17eedd14866fa5f555`, base recorded in `provenance.json`. Original core, complete core/runtime diffs, original tests and exact bounded anchors are retained here. The adapter does not access GitHub or write game files.

`patchCore` imports only the original `P.minionTick170`, `MINION_BODIES189` and `LANE_NAVIGATION176` sections. Stripping the two explicitly labelled local metadata blocks from the transformed base reproduces the upstream server core byte for byte. Server and embedded pre-update formatting each have exact anchors; unknown edited sections are rejected. `patchRuntime` changes only CORE23. Against the stated upstream base, every byte outside CORE23 is identical: PR6 does **not** add a separate client selection-volume change.

The original solver has two movement allowances. Normal walking retains its existing budget. A separate correction may move a minion by up to `4 * min(0.1, dt)` world units per invocation. This is additional displacement and is deliberately reported as such. At dt 0.05, the explicit test measures 0.25 ordinary walking plus 0.20 correction; the net displacement is about 0.330. Terrain and the complete actual-tick segment are checked separately. No hero movement, skill, damage statistic, map or collision source is changed by the adapter.

`minions194/separation.js` recognizes the actual PR6 source and then installs compatibility metadata only. Its previous steering helper and per-minion repulse wrapper are absent. The old 194 independent behavior remains available on sources without PR6, including its no-extra-walk-budget reference tests. The six SK194 models and compact health bars keep their separate existing client adapter.

Apply the legacy 193 installers before PR6; the old endpoint installer must not overwrite the integrated lane revision. The PR6 adapter can follow an already installed old 194 formation because it removes that exact known block first. Calling the 194 separation adapter afterward is safe and byte-idempotent. Other 194 adapters can retain their normal order.

`unpatchCore` is an explicit reference helper: it removes PR6 and compatibility metadata, restores the canonical server-format prior bounded sections, and does not silently restore 194 steering. Reapplying the adapter reconstructs the candidate. It preserves unrelated modules; it is not a release downgrade tool.

Verification commands (Node 22):

```
node tools/test-upstream-pr6.cjs
node tools/tests/minion-bodies.test.cjs --candidate --engine=server
node tools/tests/minion-bodies.test.cjs --candidate --engine=CORE23
node tools/tests/player-commands.test.cjs
```

For a composed game, use `tools/test-upstream-pr6.cjs --installed --game=...` and run the minion suites without `--candidate`, with the same `--game`. The 46 behavioral assertions from upstream are retained; only their source/config loaders were adapted for those explicit modes. The original test bytes remain under `original-*`. The player-command wrapper is unchanged upstream code; the original two accompanying test-fixture/output fixes were also imported.

CPU results do not establish visual quality. Final installed PC/mobile captures of native waves, crowd release and the retained SK models remain required.
