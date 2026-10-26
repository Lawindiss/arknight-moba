Nearl2 original ordinary geometry, v1.9.4

This source supplements the existing native particle owners with the missing
18 original MeshRenderer layers in six actually played prefabs:

- normal attack: `nearl2_attack_01_start` (4)
- Q start/buff: `nearl2_skill_01_start` (3), `nearl2_skill_01_buff` (2)
- R arrival/buff: `nearl2_skill_02_start` (4), `nearl2_skill_02_buff` (3)
- E start: `nearl2_skill_03_start` (2)

`mesh-renderers-source.json` retains the original CAB, object hashes, complete
transform hierarchy, Mesh/UV/COLOR, material texture bindings/pass state, five
AnimatorController/AnimationClip sources and their decoded channels. Native
particle records remain evidence only and are not instantiated a second time.
Only textures actually referenced by the 18 ordinary layers are installed.

`compile.cjs` is self-contained and reads no AB directory or ignored report.
`compile()` returns the standard `{db, assets}` interface. The preferred
integration merges this DB into the existing Support ordinary owner, using its
resource readiness, native group lifetime, source animation, UV drivers and
clear routines. `patch.cjs.extendMaterialsSource()` adds the precise L2D shader
hash to that owner's existing whitelist before its usual name substitutions.

The alternative standalone `patchRuntime()`/client is an independent reference
for CPU lifecycle tests. Do not install it together with the merged Support
owner; that would create duplicate ordinary objects.

The L2D Dissolve Add shader was read from the original shader bundle. Its D3D11
vertex and fragment instructions are exactly equal to the already decoded
ordinary Dissolve Add programs. Both original assemblies and hashes are in
`shader-proof/l2d-dissolve-equivalence.json`; the L2D material keeps its own pass.
There is no guessed shader-name alias, RGB recoloring, added brightness, proxy
particle, damage/range change or synthetic cast.

`patch.cjs.patchRoutes()` also connects the existing real `eCast` event to its
retained `eStart` source once. The old event played only Skill_3 and sound, leaving
17 original particle layers and two ordinary meshes unreachable. This route
keeps the existing .55 FX scale, .65-second Skill_3 pose, slot and sound. It is a
pure, byte-idempotent, uniquely guarded source replacement; it does not issue a
new ability command or change the original E rules.

CPU checks cover geometry/source bytes, all native materials, original R
material alpha tracks, 2.5-second loop rotation, independent UV drivers,
20 nonempty clears, missing source rejection and owner isolation. Actual
PC/mobile candidate screenshots are still required for visual acceptance. The
original R loop is a small, translucent lower-body ring, with native tint alpha
.314/.284 on its two bright materials. Its subtle contrast on this map must not
be described as a large, bright gameplay boundary or inferred from layer counts.
