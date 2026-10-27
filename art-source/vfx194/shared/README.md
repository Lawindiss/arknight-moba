# Native particle behavior adapter 194

This module changes no hero registration or combat values and adopts no systems
by default. `patch.js` is a pure, idempotent runtime adapter. It changes the
original generic `nTick10` locally; dedicated renderers such as Mlynar32 retain
their own behavior until explicitly adapted.

```js
const api = window.__NATIVE_PARTICLE194;
api.adopt(sys, {
  hero: sys.c.hero,
  sourceKey: originalPrefabAndParticlePath,
  simulation: { mode: 'native', speed: sys.r.sim },
  emission: true,
  noise: true,
  trail: { materialFactory: (sys, { geometry, native }) => ({ material, owned: true }) }
});
```

Use `simulation.mode: 'already-applied'` when an owner already applied the
original simulationSpeed. An owner's synchronization to combat windup is not
automatically the native per-system speed: inspect each owner. The original
global `NATIVE10.clock`, authoritative events, and AnimationClips keep wall time.
The system-local delta advances particle birth, age, emission, and physics.
Adopted shaders' `clock10` uses `NATIVE10.clock`, preserving Unity's global
shader `_Time` without multiplying texture flow by particle simulationSpeed.
Unregistered systems retain their previous shader clock.
`api.span(rows)` computes source spans including native simulationSpeed; use it
only for rows adopted in native mode. Source rows and simulationSpeed stay intact.

`emission: true` requires a complete `nativeEmission194` record: enabled,
rateOverTime and rateOverDistance as MinMaxCurves, plus normalized bursts with
time/count/cycleCount/repeatInterval/probability. Original rate curves are
integrated over each system-local delta. This fixes the old exporter's zero
rateOverTime value and avoids the generic renderer's artificial initial particle.
Native burst enabled state, count curve, probability and repeats are respected.
For an owner that compresses every source time by a uniform factor, use
`emission: { timeScale: factor }` to retain the original emission count. The
source's original peak rate must still be reflected in `r.rate` for the existing
particle reservation budget. RateOverDistance is retained as evidence and
explicitly diagnosed when nonzero; it is not misrepresented as a time rate.
An owner that restores the real emitter/weapon location can declare
`emission: { distanceMode: 'already-applied' }`; distance births then remain
entirely with that owner and are never duplicated by the shared factory.

`restoreExternalTime: true` is only for owners that assign snapshot wall age to
`sys.t`. Before the first real tick, `seek(sys, wallAge)` rebuilds that system
using the original spawn/motion functions, source bursts/rate and native speed.
It advances no Match/global time, events or foreign groups. Reconstruction is
bounded to 30 seconds. Historical animated-owner transforms require a separate
owner audit; this helper does not invent past target or weapon positions.

`api.position(sys, particle, out)` returns particle-local position plus a
nonaccumulating noise offset. It never overwrites the particle's physics state.
The generic matrix writes already call it. Owners that write their own instance
matrices must call it too, before applying their native transform chain.

Noise requires a complete `r.nativeNoise194` export (including remapEnabled,
separate axes, position/rotation/size amounts and the full scroll-speed curve).
Legacy incomplete `r.noise` is explicitly rejected. Position noise uses a
deterministic coherent Perlin field. Unity's internal noise field and random
sequence are not public; this is a motion approximation, **not** a claim of
pixel-identical Unity simulation. Nonzero noise rotation/size is reported as
unsupported rather than silently ignored.

Trails require complete `r.nativeTrail194` fields plus an explicitly resolved
original trail material. There is no white fallback material and no blend-mode
guess. Current support is unlit particle mode with stretch UV or local-space
tile UV. Other modes
are reported as unsupported. The caller's factory receives position, UV and RGBA
color geometry; it must use a non-instanced shader compatible with those streams.
It owns its shader uniforms/textures. The module owns the trail geometry, and
disposes the material only when the factory returns `owned: true`. Shared
textures and shared materials are never disposed. A dead particle's tail obeys
the original dieWithParticles flag and per-vertex lifetime. Each system is capped
to its existing particle budget, at most 36 trails and 48 points per trail.

`state(sys)` and `status()` expose adoption and concrete unsupported reasons.
Seventeen CPU checks run the actual generic factory/tick using the shipped Three r150,
the eight original Obsidian noise exports, native-clock negative controls and
twenty actual resource-clear cycles. Trail fixtures verify capability/lifetime;
they are not a hero visual acceptance. GPU normal-view and source-owner audits
remain required before final integration.

References: Unity's [Noise module](https://docs.unity.com/en-us/engine/6000.3/manual/visual-effects/particle-systems/particle-system-modules/part-sys-noise-module)
and [Trails module](https://docs.unity.cn/6000.7/Documentation/Manual/PartSysTrailsModule.html).


