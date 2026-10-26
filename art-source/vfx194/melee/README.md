# Melee native VFX audit 194

The source inventory covers Theresis' existing baked native flipbooks separately
and nine native particle/material owners: Jian, Chen, Zuo Le, Mlynar, Surtr,
Ulpianus, Ascalon, Bagpipe and Gladiia. It is evidence, not a claim that every
captured action is visually accepted.

`collect.cjs` inventories the installed asset literals without executing the
game. `inventory_effects.py` walks each original prefab's own CAB/PPtr hierarchy,
retaining raw object hashes and the full ParticleSystem/material trees.
`compile_bound_source.py` binds complete native hierarchy and actual decoded
texture RGBA; legacy rows with no path also require unambiguous original modules
and material identity. The seven Gladiia ordinary meshes with no main texture
instead verify their exact native shader and both original dissolve-map pixels.
No name-only texture matching or placeholder texture is used.

The current compiled evidence has 975 rows, 906 route keys and 337 materials.
Surtr's 46 and Gladiia's 69 ordinary MeshRenderer rows remain under their existing
node/animation lifetime owners. They are never adopted as ParticleSystems.
The original selected skins, mesh geometry and native Double/Origin shader
wrappers remain intact. The existing late wrapper already implements Gladiia's
two-mask dissolve correctly; inspecting only the older FS32 would miss it.

`patch.js` composes after `vfx194/shared/patch.js`, then installs the exact-source
factory wrapper. It restores original pass blend factors, per-PS simulationSpeed
and full rate-over-time/burst emission. Uniform owner retiming is preserved as an
independent rate scale. It updates Chen/Jian's existing source-span/budget helpers
and explicitly opts their late snapshot owners into bounded native rebuilding.
Jian/Mlynar's private instance writers call the shared nonaccumulating position
helper so they do not erase adopted position turbulence.

Only the two actual, active Ulpian E particle trails with local-space tiled UV
have a material factory enabled. Their second original material is Additive
`trail_34`, whose shipped PNG and native decoded pixels are retained. Surtr's
ribbon-mode trails and Bagpipe's default-inactive trail are not activated merely
because the module flag exists. Original hierarchy activation remains with the
existing clip owners; this adapter does not flatten default-inactive branches.

Noise uses the shared, explicitly labelled deterministic Perlin approximation;
it is not a claim of identical Unity internal random fields. Theresis is a baked
native-flipbook renderer rather than a missing particle layer list. His existing
authoritative hit geometry and audio are untouched.

`tools/test-melee-vfx194.cjs` checks exact-source resolution for every inventoried
row, source pass factors, ordinary-mesh scope, original emission/simulation,
selected trail material/pixels, and twenty resource clears, using the actual
generic native factory/tick. It also runs the seventeen shared behavior checks.
Normal-view PC/mobile AA/Q/E/R and persistent/recast phases still require the
candidate/stage GPU audit. Baseline captures do not count rejected skill commands
as evidence that the action was rendered; Chen R requires real maximum passive
stacks before its formal capture.


