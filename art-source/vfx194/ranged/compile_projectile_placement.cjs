'use strict';
const assert=require('node:assert/strict');
// The source prefabs were saved at scene-instance coordinates. The existing
// MOBA shot is the instance owner; only these three verified root placements
// are excluded from runtime clones. Never remove child offsets or animations.
const identity=t=>({...structuredClone(t),p:[0,0,0],r:[0,0,0,1],s:[1,1,1]});
function normalizeProjectilePlacement(proof,prefab,rows,clips){
 const p=proof.prefabs[prefab.name];
 if(!p)return{prefab,rows};
 const root=prefab.nodes.find(n=>n.path==='');
 assert(root,'Source projectile root is required');
 assert.equal(root.cab,p.cab);assert.equal(root.pathID,p.transformPathID);
 assert.equal(root.rawObjectSHA256,p.rawObjectSHA256);
 assert.equal(root.gameObjectPathID,p.gameObjectPathID);
 assert.equal(JSON.stringify({p:root.trs.p,r:root.trs.r,s:root.trs.s}),JSON.stringify(p.trs));
 for(const a of prefab.animators)for(const key of a.clips){
  assert(clips[key],'Exact original projectile clip is required');
  assert(!clips[key].decoded.bindings.some(b=>b.typeID===4&&b.pathString===''),'Animated instance root requires a separate transform policy');
 }
 const clone=structuredClone(prefab);
 for(const n of clone.nodes){
  assert.equal(n.transformChain[0].transformPathID,p.transformPathID);
  if(n.path==='')n.trs=identity(n.trs);
  n.transformChain[0]=identity(n.transformChain[0]);
 }
 const clonedRows=rows.map(r=>{
  assert.equal(r.effect,prefab.name);assert.equal(r.native.cab,p.cab);
  assert.equal(r.native.ancestry[0].pathID,p.gameObjectPathID);
  assert.equal(JSON.stringify(r.transformChain[0]),JSON.stringify(p.trs));
  const out=structuredClone(r);out.transformChain[0]=identity(out.transformChain[0]);return out;
 });
 return{prefab:clone,rows:clonedRows};
}
module.exports={normalizeProjectilePlacement};
