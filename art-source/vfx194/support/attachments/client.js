// Explicit native muzzle-position repair. No group-wide lift, pose, scale,
// rotation, ordinary mesh, material or particle-curve replacement.
const supportAnchors194=(()=>{
 const frames=new Set(),systemFrames=new WeakMap(),systemSpaces=new WeakMap(),worldBirths=new WeakMap(),trace=[];let created=0,released=0,missing=0,worldCreated=0;
 const record=x=>{trace.push(x);if(trace.length>64)trace.shift();};
 function owner(g){const id=g.c.ownerRef?.net?.id||g.c.ownerRef?.id||LAN.id,u=LAN.snapshot?.units?.find(u=>u.id===id);return u?.alive&&u.hero===g.c.hero?u:null;}
 function sample(g){
  const u=owner(g);if(!u)return null;const local=u.id===LAN.id,model=local?battle:LAN.views.get(u.id),visual=local?{x:charX,z:charZ,face,sizeMul:hero.sizeMul}:LAN.views.get(u.id),skeleton=model?.skeleton,source=SUPPORT_ANCHORS194.heroes[u.hero];if(!skeleton||!visual||!source)return null;
  // These effects use their current Front battle rig. The exact renderer pose
  // function also accounts for raw Spine bottom/center and current display size.
  poseSkeleton(model,visual.x,visual.z,visual.face||u.face||1,(visual.sizeMul||u.sizeMul||HEROES[u.hero].sizeMul||1)*CHAR_SCALE);
  const bone=skeleton.findBone(source.front.boneName);if(!bone)return null;
  const depth=new THREE.Vector3(visual.x,0,visual.z).project(camera).z,point=new THREE.Vector3(bone.worldX/(fxCanvas.width*.5),bone.worldY/(fxCanvas.height*.5),depth).unproject(camera);
  return{point,bone:bone.data.name,owner:u.id,screen:{x:(bone.worldX/fxCanvas.width+.5)*innerWidth,y:(.5-bone.worldY/fxCanvas.height)*innerHeight}};
 }
 function place(f){
  const anchor=f.definition.particleEffect.holdByOwner?sample(f.g):f.birth;if(!anchor){f.root.visible=false;missing++;return false;}
  f.g.root.updateWorldMatrix(true,false);const original=f.g.root.matrixWorld,target=original.clone().setPosition(anchor.point),local=original.clone().invert().multiply(target);
  f.root.matrix.copy(local);f.root.matrixAutoUpdate=false;f.root.matrixWorldNeedsUpdate=true;f.root.visible=true;f.root.updateMatrixWorld(true);f.last={owner:anchor.owner,bone:anchor.bone,point:anchor.point.toArray(),screen:anchor.screen};return true;
 }
 function release(f){if(!frames.delete(f))return;f.root.removeFromParent();f.g.supportAnchorFrames194?.delete(f.definition.effect);released++;}
 function attach(s){
  const key=s.c.hero+'|'+s.r.effect,definition=SUPPORT_ANCHORS194.effects[key];if(!definition)return false;
  const binding=SUPPORT_SOURCE194.bindings[s.c.hero+':'+(s.r.path||[s.r.effect,s.r.name,s.r.tex].join('#'))],renderer=binding&&definition.renderers.find(r=>r.source.cab+':'+r.source.pathID===binding.source);if(!renderer)return false;
  let f=s.g.supportAnchorFrames194?.get(definition.effect);if(!f){const birth=sample(s.g);if(!birth){s.mesh.visible=false;missing++;record({action:'missing-native-muzzle',hero:s.c.hero,effect:s.r.effect});return false;}const root=new THREE.Group();root.name='support194-native-muzzle:'+definition.effect;s.g.root.add(root);f={g:s.g,definition,root,birth,systems:new Set(),last:null};(s.g.supportAnchorFrames194??=new Map()).set(definition.effect,f);frames.add(f);created++;record({action:'native-muzzle-birth',hero:s.c.hero,effect:s.r.effect,owner:birth.owner,bone:birth.bone,point:birth.point.toArray(),screen:birth.screen,holdByOwner:definition.particleEffect.holdByOwner,clock:NATIVE10.clock});}
  // Native Local0 moves with this frame. The two exact CQBW World1 smoke rows
  // use per-particle birth matrices below; previous smoke is never dragged by
  // the current muzzle or camera. No other simulation-space policy is inferred.
  f.root.add(s.mesh);f.systems.add(s);systemFrames.set(s,f);systemSpaces.set(s,renderer.simulationSpace);place(f);return true;
 }
 function paintWorld(s){
  if(systemSpaces.get(s)!==1)return;s.mesh.updateWorldMatrix(true,false);const inverse=s.mesh.matrixWorld.clone().invert(),matrix=new THREE.Matrix4(),position=new THREE.Vector3();let count=0;
  for(let i=s.particles.length-1;i>=0;i--){const p=s.particles[i];if(p.age>=p.life)continue;const birth=worldBirths.get(p);if(!birth){missing++;continue;}window.__NATIVE_PARTICLE194.position(s,p,position).applyMatrix4(birth).applyMatrix4(inverse);s.mesh.getMatrixAt(count,matrix);matrix.setPosition(position);s.mesh.setMatrixAt(count,matrix);count++;}
  s.mesh.instanceMatrix.needsUpdate=true;
 }
 const spawnBase=nSpawnParticle10;nSpawnParticle10=function(s){const f=systemFrames.get(s);if(!f||systemSpaces.get(s)!==1)return spawnBase.apply(this,arguments);const anchor=sample(f.g);if(!anchor){missing++;return;}const group=f.g.root;group.updateWorldMatrix(true,false);
  // The generic tick refreshes the billboard quaternion after emitting. Use
  // that exact current-camera basis now, without mutating the shared group or
  // moving its ordinary children one phase early.
  const local=new THREE.Matrix4().compose(group.position,camera.quaternion,group.scale),birth=(group.parent?group.parent.matrixWorld.clone().multiply(local):local).setPosition(anchor.point).multiply(s.transform),n=s.particles.length,out=spawnBase.apply(this,arguments);if(s.particles.length>n){worldBirths.set(s.particles[s.particles.length-1],birth);worldCreated++;}return out;};
 const newBase=nNewSystem10;nNewSystem10=function(){const s=newBase.apply(this,arguments);if(s)attach(s);return s;};
 const playBase=nPlay10;nPlay10=function(){const g=playBase.apply(this,arguments);for(const f of g?.supportAnchorFrames194?.values()||[])place(f);return g;};
 const tickBase=nTick10;nTick10=function(){const out=tickBase.apply(this,arguments);for(const f of [...frames]){if(!NATIVE10.groups.includes(f.g)||!f.systems.size)release(f);else{place(f);for(const s of f.systems)paintWorld(s);}}return out;};
 const disposeBase=nDispose10;nDispose10=function(s){const f=systemFrames.get(s);try{return disposeBase.apply(this,arguments);}finally{if(f){systemFrames.delete(s);systemSpaces.delete(s);f.systems.delete(s);if(!f.systems.size)release(f);}}};
 const clearBase=nClear10;nClear10=function(){try{return clearBase.apply(this,arguments);}finally{for(const f of [...frames])release(f);}};
 return{status:()=>({created,released,active:frames.size,missing,worldCreated,frames:[...frames].map(f=>({hero:f.g.c.hero,effect:f.definition.effect,holdByOwner:f.definition.particleEffect.holdByOwner,systems:f.systems.size,worldSystems:[...f.systems].filter(s=>systemSpaces.get(s)===1).length,...f.last})),trace:trace.slice()})};
})();
window.__SUPPORT_ANCHORS194={status:supportAnchors194.status};
