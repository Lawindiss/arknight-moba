# Original ordinary VFX entities

This source adapter restores the ordinary MeshRenderer portion of effects
observed during legal Chen Q/R, Ascalon E/R, Ulpian AA/Q/E/R, Zuo Le E,
Bagpipe Q/R and Mlynar AA/Q/E/R playback. The
older generic export retained ParticleSystems but omitted these source meshes.

- 29 observed prefabs retain 130 original ordinary renderers, original geometry,
  semantic UV0, original normalized COLOR when present, material properties,
  shader provenance, original sorting order, and complete Transform hierarchy.
- Transform IDs, rather than names, retain both same-name Ascalon smoke nodes.
- AnimationClip streamed cubic coefficients, dense values and constants are
  retained in the source JSON. `compile.cjs` resolves each original Animator's
  relative path CRC separately. A shared Chen clip therefore binds to each
  actual slash instance. Absent original targets remain ignored as in Unity.
- Dissolve AB/Add reuse the independently verified Mudrock material factory.
  Basic and macro-off CustomData families use the shared exact-program factory.
  Disturb Origin has a retained original D3D11 program and an independent shader.
- Original `Torappu.Fx.FxUVTweener` component provenance and fields are retained.
  Per-instance MainTex/DisturTex ST offsets use original speeds and initial
  offsets. Protected samples are verified Repeat samplers, where wrapping is
  equivalent modulo one. Shader time is not mistaken for component UV motion.
- Real Mesh objects use explicit `g.nativeOrdinaryHolders194` lifecycle holders.
  No fake ParticleSystem, particle or white proxy prolongs an effect. The holder
  survives only for its applicable original clip or existing native loop and is
  retired on stop, hidden/dead owner, clear, and expiry.
- Existing PS owners, command timing, damage, combat protocol and collision are
  unchanged. Existing Chen world capsules are copied only when that source
  owner already provides one; the ordinary vertex expression uses modelMatrix.

Two original Ulpian ordinary renderers enable the custom TEXCOORD macro while
their source Mesh has only UV0. The complete source channel descriptors are
retained. Their explicit **inferred** missing-channel policy follows Unity's
previous-valid UV behavior described in the [Unity discussion](https://discussions.unity.com/t/trying-to-understand-relationship-between-uv-sets-and-texcoords/944754).
The original D3D11 VS input confirms the consumed components; a float2 input
expands to Z=0, W=1. The material metadata marks this as an inference, rather
than an original-runtime GPU capture. No fake PS CustomData stream is created.

Mlynar's two source-matched authored billboard substitutes are removed when the
real curved meshes are present. The unmatched front `huan` supplement is retained
because its authored route does not resolve to an original observed prefab; it
is not relabeled as original geometry. This is not final visual acceptance.

`export_source.py` is a read-only CAB-scoped export tool; its output is restricted
to reports. The retained sources and PNGs were copied to this independent author
folder, and every asset hash is rechecked by `compile.cjs` and the CPU test.

Validation: `node tools/test-melee-ordinary194.cjs`. GPU normal-view approval is
required after the root compositor creates the next complete candidate.
