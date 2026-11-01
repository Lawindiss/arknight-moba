'use strict';
// Retire only per-camp ring generations. Shared facility/model/texture caches
// and the original object/range teardown stay under their existing owners.
const assert=require('node:assert/strict');
const BEGIN='/* CAMP_RING_RESOURCE1955_BEGIN */',END='/* CAMP_RING_RESOURCE1955_END */';
const original='function clearMapObjs(){for(const o of MAP_OBJS){if(o.mesh)scene.remove(o.mesh);if(o.rangeVisual){scene.remove(o.rangeVisual);o.rangeVisual.geometry.dispose();o.rangeVisual.material.dispose()}}MAP_OBJS.length=0;for(let i=enemies.length-1;i>=0;i--){if(enemies[i].isObj)enemies.splice(i,1)}}';
const replacement=BEGIN+`
function retireCampRings1955(rings){
 if(!rings.length)return;
 const geometries=new Set(),materials=new Set(),liveGeometry=new Set(),liveMaterial=new Set();
 const collect=(root,gs,ms)=>root.traverse(x=>{if(x.geometry)gs.add(x.geometry);for(const m of Array.isArray(x.material)?x.material:[x.material])if(m)ms.add(m);});
 for(const ring of rings)collect(ring,geometries,materials);
 // All retiring rings are already detached. Keep resources still referenced
 // by a surviving scene object or explicitly owned by a shared art cache.
 collect(scene,liveGeometry,liveMaterial);
 const shared=r=>!!(r.userData?.heroShared179||r.userData?.artShared180);
 for(const g of geometries)if(!shared(g)&&!liveGeometry.has(g))g.dispose?.();
 for(const m of materials)if(!shared(m)&&!liveMaterial.has(m))m.dispose?.();
 // Camp rings currently allocate no textures. Material maps always remain
 // with the texture cache; disposing a material does not dispose its maps.
 for(const ring of rings)ring.clear();
}
function clearMapObjs(){const rings1955=[];for(const o of MAP_OBJS){if(o.camp&&o.ring){o.ring.removeFromParent();rings1955.push(o.ring);o.ring=null;}if(o.mesh)scene.remove(o.mesh);if(o.rangeVisual){scene.remove(o.rangeVisual);o.rangeVisual.geometry.dispose();o.rangeVisual.material.dispose()}}retireCampRings1955(rings1955);MAP_OBJS.length=0;for(let i=enemies.length-1;i>=0;i--){if(enemies[i].isObj)enemies.splice(i,1)}}
`+END;
function count(s,term){return s.split(term).length-1;}
function stripRuntime(s){
 const starts=count(s,BEGIN),ends=count(s,END);assert.equal(starts,ends,'Incomplete camp-ring resource patch');assert(starts<=1,'Duplicate camp-ring resource patch');
 if(!starts)return s;
 const a=s.indexOf(BEGIN),b=s.indexOf(END,a)+END.length;
 assert.equal(s.slice(a,b),replacement,'Installed camp-ring cleanup differs from its author');
 return s.slice(0,a)+original+s.slice(b);
}
function patchRuntime(s){s=stripRuntime(s);assert.equal(count(s,original),1,'Exact clearMapObjs source anchor required');return s.replace(original,replacement);}
module.exports={BEGIN,END,original,replacement,patchRuntime,stripRuntime};
