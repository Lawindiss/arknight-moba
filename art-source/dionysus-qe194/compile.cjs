'use strict';
// Measure the retained original circular prison mesh through its real source
// Transform/Animator hierarchy. No radius is guessed from a texture or UI ring.
const fs=require('node:fs'),path=require('node:path'),vm=require('node:vm'),assert=require('node:assert/strict'),crypto=require('node:crypto');
const ROOT=path.resolve(__dirname,'../..'),sha=b=>crypto.createHash('sha256').update(b).digest('hex');
function compile(){
 const db=require('../vfx194/support/ordinary/compile.cjs').compile().db,key='dionysus|phatm2_skill_03_prison_01',effect=db.effects[key];assert(effect);
 const THREE=require(path.join(ROOT,'game/assets/72c8a8302444fb39cb8e04be1f556b2fdca798e606a99b4b37c8cfe3e3ee3272.js'));
 const source=fs.readFileSync(path.join(ROOT,'art-source/vfx194/melee/ordinary/scene.js'),'utf8'),c={THREE,NATIVE10:{clock:0}};vm.createContext(c);vm.runInContext(source+'\nthis.make=createMeleeOrdinaryScene194;',c);
 const scene=c.make({db,materials:{make(mesh){mesh.material=new THREE.MeshBasicMaterial();return{props:{}};},bind(){},release(mesh){mesh.material.dispose();},clear(){}},foreground:()=>null});
 const root=new THREE.Group(),h=scene.attach({root,phase:'loop'},key,{born:0,factor:1}),reference=h.rows.find(r=>r.source.name==='ground_ring_01');assert(reference&&reference.source.enabled);
 let peak=null,sourceFloorZMax=-Infinity;const span=Math.max(...effect.animations.map(a=>a.stopTime));assert(span>0&&span<2);
 // Include the exact clip endpoint as well as sixty-Hz samples. The source
 // circle itself is static; this also asserts its Animator does not grow past
 // the measured rule surface during the retained start/hold animation.
 const times=[...Array.from({length:Math.ceil(span*60)+1},(_,i)=>Math.min(span,i/60)),span];
 for(const time of times){scene.animate(h,time);root.updateMatrixWorld(true);const vertices=[],box=new THREE.Box2(),positions=reference.mesh.geometry.attributes.position;
  for(let i=0;i<positions.count;i++){const v=new THREE.Vector3().fromBufferAttribute(positions,i).applyMatrix4(reference.mesh.matrixWorld);vertices.push(v);box.expandByPoint(new THREE.Vector2(v.x,v.y));sourceFloorZMax=Math.max(sourceFloorZMax,v.z);}
  const center=box.getCenter(new THREE.Vector2()),radius=Math.max(...vertices.map(v=>Math.hypot(v.x-center.x,v.y-center.y)));
  if(!peak||radius>peak.radius)peak={time,center:[center.x,center.y],radius};
 }
 assert(peak.radius>.1&&peak.radius<2);scene.clear();
 return{key,effect:effect.effect,reference:reference.source.name,source:reference.source.source,mesh:reference.source.mesh,sourceRadius:peak.radius,sourceCenter:peak.center,sourceFloorZMax,peakNativeTime:peak.time,clipSpan:span,calibration:'Original mesh vertex XY radius after original Transform and Animator; maximum over sixty-Hz samples plus exact endpoint',heightPolicy:'Preserve existing R group scale for native Z height; place original reference circle wholly above the floor',geometrySHA256:sha(JSON.stringify(db.meshes[reference.source.mesh])),sceneSourceSHA256:sha(source)};
}
module.exports={compile};
