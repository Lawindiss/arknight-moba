# Ranged original-source audit and scoped adapter

Owners: Eyjafjalla, Logos, Typhon, Wiš'adel, Schwarz, Ceobe, Goldenglow, Dusk,
Wang, Exusiai the New Covenant. Exusiai is **char_1041_angel2**, never char_103.
Eyja's existing battle/build rig bytes exactly match the summer#5 native skin.

`inventory_native.py` follows the installed game's actual manifest dependencies,
and matches raw Spine TextAsset bytes to the linked game model SHA. It records
CAB-scoped original 64-bit PathIDs as decimal strings. `inventory_effects.py`
uses actual container paths (manifest-normalized case), native renderer/material
references, original shader pass constants, and decoded texture pixel hashes.
Neither treats a particle count as visual acceptance.

`compile_bound_source.py` identifies 878 imported phase/extra source rows. Original
ordinary meshes are matched to the actual MeshFilter ID; same-name particle
branches use source transforms and color/module fields. The final Wang189
specialized renderer and other subsequent wrappers remain separate live-review
requirements. Raw source evidence lives in the ignored `reports/vfx194/ranged/`.

`export_summer_eyja.py` and `export_summer_eyja_meshes.py` independently export the
actual selected skin's 10 replacement prefabs, 92 active particle rows, real
ordinary meshes and original streamed/dense/constant AnimationClip channels.
No screenshot extraction, recolouring or invented alpha is used. The separate
native Disturb Origin D3D11 programs are retained in `material-diagnostic/`.

`patch.js` is a pure `patchRuntime(source)` adapter; install the shared particle
behavior factory first. `assets()` returns original content-addressed image
bytes. The adapter owns these ten heroes only and preserves already specialized
`shader32`/static-mesh factories. Unknown CustomData shaders retain their current
renderer and are explicitly reported rather than being passed through an
unrelated shader family. Shared simulation/noise/emission behavior is opt-in.

The native texture readiness barrier runs in production load/roster/start hooks,
including mobile preparation. New materials refuse to draw while any required
original image is missing. Clear releases active scenes and owned materials;
the existing native texture cache retains its original bounded ownership.

`node tools/test-vfx-ranged194.cjs` checks source identity, raw module
completeness, original assets, pure/idempotent installation and unchanged game
files. This is **not** a visual acceptance. The old 0caaf baseline had guarded
secondary-walk-state frame errors and is retained only as diagnostic evidence.
Clean final installed PC/mobile local/remote AA/Q/E/R, special prerequisites,
projectiles, visibility, and repeated clear/reload are still required.

The reviewed Logos and New Covenant ordinary sources are separate from their ParticleSystems:
Logos Q start and Q/E/R bodies, plus New Covenant Q/E/R sustained bodies, preserve MeshFilter identity,
original UV/COLOR, enabled hierarchy, source sorting and the actual cast clip.
The displayed body's scale is divided by its independently resolved native
SkeletonDataAsset scale. The ordinary scene does not alter battle positions,
particle budgets or collision, and is released when its original group stops.
Two original Logos E materials enable custom streams while their native mesh contains
only UV0. Their additional input follows the shared, explicitly **inferred**
Unity previous-valid UV policy and D3D zero/w-one component expansion. The raw
source channel descriptors remain archived; this is not an original-runtime
GPU capture. No unverified all-zero stream is substituted.

`extra-fx30-source.json` preserves the twelve actual New Covenant R strengthened
attack rows from the later `EXTRA_FX30`, each matched to the original CAB-local
PS and material. It changes bindings only, leaving attack and hit rules intact.
`test-ranged-ordinary194.cjs` covers this join, native body units, material and
cast curves, documented UV inference, stopping and twenty repeated clears.


The later `ASSETS147` Exusiai rows preserve full original hierarchy paths while
older rows omit that key and the outer prefab root transform. The compiled
native-path index retains actual CAB-local source paths and transforms. A rich
row must match the original effect, name, texture, exact hierarchy and numeric
source fields; changing a path or transform is rejected. It is not a fuzzy-name
fallback. The 91 actual later base rows have a dedicated CPU regression.

`custom-materials.js` explicitly registers Logos / Wisdel / new-covenant
Exusiai with the shared verified CustomData material factory. The 86 unique PS
registrations retain actual Renderer stream order, native keyword state and
original Shader byte hashes; disabled modules retain their original defaults.
`tools/compile-ranged-custom-source194.cjs --write-author` regenerates the
CAB-scoped source join. Wang's existing specialized owner remains independent.

Summer projectiles use the real water PS prefabs and separate native
TrailRenderer components (AA 2 active, E 2 active of 3 original, R 4 active).
Their source gradient and width run along normalized trail length; the native
world dimensions convert through the selected model's actual unit scale. The
original shot object controls motion and hit timing. Original R mesh scale and
root projection use the same body normalization / foot projection as
`poseSkeleton`, rather than the generic FX30 lift and style multiplier.

Four actually sampled null dissolve slots retain their original Shader's
white default, with per-factory ownership and clear. Native material RGB and
independent alpha blend factors are retained separately. The latter describe
the original Unity target; browser transparent-canvas display adaptation is a
separate reviewed contract, not permission to recolor or lower opacity.

CPU checks do not establish final GPU shader compilation, mobile readability,
shader-space fidelity, natural ending or resource-release acceptance. Current
candidate images remain diagnostic until their exact installed SHA is reviewed.

`mobile-ui.js` restores the existing phone layout for the actual Exusiai beacon
owner only. The legacy desktop beacon !important width/auxiliary-grid rules had
overridden mobile151, producing a 716px dock in a 740px viewport. Scoped phone
selectors restore the original 174px / small-screen 160px dock and hide only the
duplicate desktop auxiliary row. Actual HP/MP/XP and phone Beacon/skills/summons
remain live. Its geometry API is read-only; actual candidate PC/mobile review
is still required.

`body-space.js` uses the complete selected Skin-relative renderer matrix,
including the original FaceSwitcher .27 scale and (-.16Y,-.1Z) offset, rather
than dividing only by SkeletonDataAsset .01. Prefab instance placement is
excluded. Head/chest/weapon points from the actual original Idle/R Spine poses
map to the displayed skeleton for both directions and arbitrary actor/camera
translations. Body-attached meshes use the full matrix; moving water shots use
only the derived world unit and keep the real shot trajectory unchanged. This
body/aura calibration does not replace or resize MOBA cast/hit indicators.

`ordinary/body-sorting-source.json` records the actual selected Front
MeshRenderer, its original shader queue and source hashes. Equal native layer
and order zero do not imply a foreground overlay. `compile_body_sorting.cjs`
recomputes original vertex bounds through every native TRS, including cubic
position-animation extrema, relative to that Front plane. Exusiai R has 24
proven background renderers (all six guns included), which stay below the
body canvas. Two swords genuinely cross the plane and retain their previous
overlay ownership; Logos keeps its proven nonzero sorting and crossing ring.
No mesh size, material opacity or gameplay indicator changes disguise the
ordering fix. Same-name CI ornaments bind by native Transform ID so both
original sides keep their own transforms. CI recomputes this classification
from checked-in source without reading the installed Arknights game.

`attachments-source.json` binds original ParticleEffect SpawnLocation to the
exact currently selected Skin controller and its PPtr-resolved BoneFollowers.
The original metadata/native-type evidence distinguishes Effect MUZZLE_POINT
(3) from Entity MUZZLE (2), and MP_SPECIAL_0 (8) from FOOT_POINT (1).
`attachments.js` moves only the matching native PS child group to the actual
displayed pose's muzzle/special bone. Hold-zero effects capture the first ready
bone refresh, before testing whether delayed particles are drawable; held effects follow that bone. RotateType.NONE keeps
the existing effect orientation; no guessed bone rotation, particle rescale,
combat command, world-hit or ground-range change is introduced. Mixed prefabs
retain separate owners. Missing real bones produce a diagnostic and hide that
attachment until ready instead of silently drawing a flash at the feet.

Only these newly attached, source-proven World systems use `mount-world.js`:
each particle's birth emitter frame determines its final world position. The
native writer's current billboard basis is retained. Original particle/noise
positions and velocity are never rewritten; repeated renders do not apply a
second correction. Local systems stay attached, and clear releases both kinds.
This is a scoped position correction, not a claim to replace Unity's complete
particle simulation. New installed moving/attack/clear screenshots are required.

`private-owner-source.json` records the existing MOBA factories, exact code
hashes, all Gdglow/Dusk effect keys and the finite override rules. Gdglow's
normal/Q projectiles and R mark, Dusk's Q projectile and summon birth/aura,
and Schwarz's two reused E dash streaks retain their existing world owners.
Their exact private context, slot, effect, phase and anchor requirements are
checked; the same original prefab still attaches when actually hero-owned.
Explicit hit-phase effects remain at their real MOBA hit points. Source spawn
metadata alone never changes the current game's projectile/summon ownership.

Schwarz Q is an immediate independent MOBA projectile. Its actual slot-zero
shot event removes only the current Attack_Loop Idle crossfade before the
first ready muzzle refresh; it does not seek a future animation frame or
delay the arrow/damage. Other attacks keep their original transition.

`prefab-root-ledger-source.json` records all 123 selected original prefab
roots. A nonzero first legacy PS transform is often an actual descendant;
it is never sufficient evidence to remove that transform. Only three Eyja
summer projectile roots and four Ceobe weapon-trail roots are verified saved
instance placements. Their raw CAB/path/object hashes, child chains, actual
world-shot ownership and original root-Animator bindings are archived.

`compile_projectile_placement.cjs` excludes the three Eyja placements from
runtime-cloned scene roots and PS chains together. Original source JSON,
child TRS, material/animation, native TrailRenderer children and authoritative
shot position/speed stay unchanged. `projectile-placement.js` handles only the
ten exact Ceobe PS rows in private null-effect, anchored loop groups owned by
`ceobeLaunch149w`; body/cast/hit and main weapon sprites are untouched. The
three actual Ceobe root Animators have no root Transform animation bindings.
Source mismatches throw instead of applying a guessed offset. The standalone
`test-ranged-projectile-placement194.cjs` verifies source identity, child/module
preservation, scene/particle matrix agreement, finite-owner negative controls
and unchanged source archives. Actual installed PC/mobile travel, hit and tail
cleanup still need visual review; CPU success is not release acceptance.
