'use strict';
// Original tokenView24 and wisShadow154 deliberately create a primary Spine
// rig only. The frame loop must treat a second walking state as optional.
// The primary state and every present secondary rig still use the exact
// original update/apply/world-transform calls. No exception is swallowed.
const assert=require('node:assert/strict'),U=require('../../../tools/jian186-patch-utils.cjs');
const ORIGINAL='if(e.wState!==e.state){e.wState.update(dt);e.wState.apply(e.wSkeleton);e.wSkeleton.updateWorldTransform()}';
const CORRECTED='if(e.wState&&e.wState!==e.state){e.wState.update(dt);e.wState.apply(e.wSkeleton);e.wSkeleton.updateWorldTransform()}';
function patchRuntime(source){if(source.includes(CORRECTED)){assert(!source.includes(ORIGINAL),'Mixed render contract');return source;}assert.equal(source.split(ORIGINAL).length,2,'Exactly one original optional secondary-state frame loop');return U.syntax(source.replace(ORIGINAL,CORRECTED),'render-contract194.js');}
module.exports={ORIGINAL,CORRECTED,patchRuntime,assets:()=>[]};
