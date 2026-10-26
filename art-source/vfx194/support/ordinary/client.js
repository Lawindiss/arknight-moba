// Attach only a retained ordinary prefab that the real owner has requested.
// No synthetic particle is inserted to hold an ordinary mesh group alive.
const supportOrdinary194=(()=>{
 const db=SUPPORT_ORDINARY194,groups=new Set(),pending=new Map(),owned=new Map(),unready=new Set(),disposedTextures=new WeakSet();let seen=new WeakMap(),epoch=0,materials=null,scene=null,rules=null,black=null,created=0,released=0;
 const keysByHero={};for(const e of Object.values(db.effects)){const keys=keysByHero[e.hero]||(keysByHero[e.hero]=new Set());for(const r of e.renderers)for(const k of Object.values(db.materials[r.material].texenv))if(k)keys.add(k);}
 const texture=k=>{const t=NATIVE10.textures.get(k);return t?.image&&(t.image.complete===undefined||t.image.complete)&&(t.image.width||t.image.naturalWidth)?t:null;};
 const wrap=n=>n===1?THREE.ClampToEdgeWrapping:n===2?THREE.MirroredRepeatWrapping:THREE.RepeatWrapping;
 function disposeTexture(t){if(!disposedTextures.has(t)){disposedTextures.add(t);t.dispose();}}
 function ensure(k){if(texture(k))return Promise.resolve();if(pending.has(k))return pending.get(k);const generation=epoch;let t;const p=new Promise((resolve,reject)=>{t=new THREE.TextureLoader().load(db.tex[k],()=>{if(epoch!==generation)disposeTexture(t);resolve();},undefined,()=>{if(NATIVE10.textures.get(k)===t)NATIVE10.textures.delete(k);if(owned.get(k)===t)owned.delete(k);disposeTexture(t);reject(Error('Original Support ordinary texture failed '+k));});const s=db.textureSettings[k];t.wrapS=wrap(s.wrapU);t.wrapT=wrap(s.wrapV);t.magFilter=s.filter===0?THREE.NearestFilter:THREE.LinearFilter;t.minFilter=s.filter===0?THREE.NearestFilter:THREE.LinearMipmapLinearFilter;NATIVE10.textures.set(k,t);owned.set(k,t);}).finally(()=>{if(pending.get(k)===p)pending.delete(k);});pending.set(k,p);return p;}
 const wait=hero=>Promise.all([...(keysByHero[hero]||[])].map(ensure)),ready=hero=>[...(keysByHero[hero]||[])].every(k=>!!texture(k));
 function factory(){if(scene)return scene;black=new THREE.DataTexture(new Uint8Array([0,0,0,255]),1,1);black.needsUpdate=true;materials=createSupportOrdinaryMaterials194({db,texture,white:FX3_WHITE,black});scene=createSupportSkinnedScene194({db,materials,foreground:()=>window.__NATIVE_FOREGROUND193});rules=createSupportRuleBoundary194();return scene;}
 function retire(h){if(!groups.has(h))return;rules?.release(h);scene.release(h);h.g.nativeOrdinaryHolders194?.delete(h);groups.delete(h);released++;}
 // Mon3tr's protocol intentionally removes the generic buff slot. Select its
 // retained weapon meshes from the real mode through this same ordinary owner.
 // The default native SpecialPoint3 follows F_Weapon_UR_A2, not the foot point.
 function monAnchor(u,definition){
  const local=u.id===LAN.id,model=local?battle:LAN.views.get(u.id),visual=local?{x:charX,z:charZ,face,sizeMul:hero.sizeMul}:LAN.views.get(u.id),skeleton=model?.skeleton;
  if(!model||!visual||!skeleton)return null;
  poseSkeleton(model,visual.x,visual.z,visual.face||u.face||1,(visual.sizeMul||u.sizeMul||HEROES.mon3tr.sizeMul||1)*CHAR_SCALE);
  const bone=skeleton.findBone(definition.bone),unit=Math.abs(skeleton.scaleY);if(!bone||!Number.isFinite(unit)||unit<1e-8)return null;
  const sx=Math.hypot(bone.a,bone.c)/unit,sy=Math.hypot(bone.b,bone.d)/unit,det=bone.a*bone.d-bone.b*bone.c;
  if(![sx,sy,det].every(Number.isFinite)||sx<1e-8||sy<1e-8)return null;
  const depth=new THREE.Vector3(visual.x,0,visual.z).project(camera).z,p=new THREE.Vector3(bone.worldX/(fxCanvas.width*.5),bone.worldY/(fxCanvas.height*.5),depth).unproject(camera);
  // FollowMountPoint keepOriginRotation=0 and the original BoneFollower's
  // followBoneRotation=1 remain independent of ParticleEffect.rotateNONE.
  return{x:p.x,y:p.y,z:p.z,scaleX:sx,scaleY:det<0?-sy:sy,rotationZ:Math.atan2(bone.c,bone.a),bone:bone.data.name,owner:u.id};
 }
 function monRelease(h){if(!h)return;retire(h);if(h.ownedRemainingRoot194){h.g.root.removeFromParent();const at=NATIVE10.groups.indexOf(h.g);if(at>=0)NATIVE10.groups.splice(at,1);}}
 function monPlace(h,{owner,pose}){if(!groups.has(h)||!nAllowed10(h.g.c))return false;h.g.root.position.set(pose.x,pose.y,pose.z);h.g.root.quaternion.copy(camera.quaternion).multiply(new THREE.Quaternion().setFromAxisAngle(new THREE.Vector3(0,0,1),pose.rotationZ));h.g.root.scale.set(4.6*pose.scaleX,4.6*pose.scaleY,4.6);h.g.point={x:owner.x,z:owner.z};h.nativeWeaponFrame194={owner:owner.id,bone:pose.bone,point:[pose.x,pose.y,pose.z],scale:[pose.scaleX,pose.scaleY],rotationZ:pose.rotationZ};return true;}
 const monOwners=createSupportRemainingOwners194({anchor:monAnchor,release:monRelease,update:monPlace,acquire({definition,owner,pose,born,snapshot}){
  if(!ready('mon3tr')){wait('mon3tr').catch(console.error);return null;}
  // context30 deliberately derives net.id from owner.id. A remote visual has
  // only net.id, so retain the authoritative unit identity instead of passing
  // that visual object and silently erasing the actual remote owner.
  const visual=owner.id===LAN.id?{x:charX,z:charZ,face}:LAN.views.get(owner.id),actor={...owner,x:visual?.x??owner.x,z:visual?.z??owner.z,face:visual?.face||owner.face||1},c=context30('mon3tr',2,{from:owner.id,hero:'mon3tr',team:owner.team,slot:2,x:owner.x,z:owner.z,ox:owner.x,oz:owner.z},actor);if(!c||!nAllowed10(c))return null;
  const root=new THREE.Group();root.name='support194-native-mon3tr-special3';fxArena.add(root);const g={root,c,phase:'loop',systems:[],scale:1,point:{x:owner.x,z:owner.z},stop:false,nativeOrdinaryHolders194:new Set()};NATIVE10.groups.push(g);
  const age=Math.max(0,(snapshot.time??snapshot.t)-born),h=factory().attach(g,definition.key,{born:NATIVE10.clock-age,factor:1});if(!h){root.removeFromParent();NATIVE10.groups.splice(NATIVE10.groups.indexOf(g),1);return null;}h.life=Infinity;h.ownedRemainingRoot194=true;groups.add(h);g.nativeOrdinaryHolders194.add(h);created++;monPlace(h,{owner,pose});return h;
 }});
 function ownerAlive(g){if(!LAN.active)return true;const id=g.c.ownerRef?.net?.id||g.c.ownerRef?.id;return !id||!!LAN.snapshot?.units.some(u=>u.id===id&&u.alive);}
 function fieldRadius(h){const f=db.effects[h.key].worldFrame;if(f.nativeReach)return reach(f.nativeReach);if(!f.fitAuthoritativeField)return null;const id=h.g.c.ownerRef?.net?.id||h.g.c.ownerRef?.id,point=h.g.point,rows=(LAN.snapshot?.fields23||[]).filter(v=>v.owner===id&&v.i===h.g.c.slot);const field=rows.sort((a,b)=>Math.hypot(a.x-point.x,a.z-point.z)-Math.hypot(b.x-point.x,b.z-point.z))[0];return field?.r>0?field.r:null;}
 function place(h){const f=h.source.worldFrame;if(!f)return;h.g.root.updateMatrixWorld(true);const radius=fieldRadius(h),scale=radius?radius*2/f.diameter:Math.abs(h.g.root.scale.y),p=h.g.root.getWorldPosition(new THREE.Vector3());p.y=f.groundY;p.x-=f.center[0]*scale;p.z-=f.center[1]*scale;const world=new THREE.Matrix4().makeBasis(new THREE.Vector3(1,0,0),new THREE.Vector3(0,0,1),new THREE.Vector3(0,-1,0));world.scale(new THREE.Vector3(scale,scale,scale)).setPosition(p);h.branch.matrixAutoUpdate=false;h.branch.matrix.copy(h.g.root.matrixWorld).invert().multiply(world);h.branch.matrixWorldNeedsUpdate=true;h.branch.updateMatrixWorld(true);h.worldFrame194={radius:radius||null,scale,groundY:f.groundY,sourceDiameter:f.diameter};}
 function discover(){if(LAN.active&&Number.isFinite(LAN.snapshot?.time??LAN.snapshot?.t))monOwners.sync(LAN.snapshot);else monOwners.clear();for(const g of NATIVE10.groups){if(!keysByHero[g.c?.hero]||g.stop)continue;let known=seen.get(g);if(!known)seen.set(g,known=new Set());for(const s of g.systems){const key=g.c.hero+'|'+(s.r.effect||'').toLowerCase(),source=db.effects[key];if(!source||known.has(key))continue;if(!ready(g.c.hero)){unready.add(key);wait(g.c.hero).catch(console.error);continue;}
   const age=window.__NATIVE_PARTICLE194.wallAge(s),h=factory().attach(g,key,{born:NATIVE10.clock-age,factor:1});known.add(key);if(!h)continue;groups.add(h);if(!g.nativeOrdinaryHolders194)g.nativeOrdinaryHolders194=new Set();g.nativeOrdinaryHolders194.add(h);created++;
   h.life=Math.max(source.span,.1,...g.systems.filter(v=>v.r.effect===s.r.effect).map(v=>(Math.max(0,v.r.delay||0)+Math.max(.08,v.r.len||.4)+Math.max(.2,v.r.life?.max||1))/(v.r.sim||1)));if(source.worldFrame)for(const r of h.rows)window.__NATIVE_FOREGROUND193?.release(r.mesh);place(h);rules.attach(h);
  }}}
 function animate(){for(const h of [...groups]){if(!NATIVE10.groups.includes(h.g)||!nAllowed10(h.g.c)||!ownerAlive(h.g)||h.g.stop&&!h.ending194||!h.loop&&NATIVE10.clock-h.born>=h.life){retire(h);continue;}scene.animate(h,NATIVE10.clock-h.born);place(h);if(!h.g.stop)rules?.attach(h);}}
 const tickBase=nTick10;nTick10=function(){discover();animate();const out=tickBase.apply(this,arguments);discover();animate();return out;};
 const stopBase=nStop10;nStop10=function(g){if(g)for(const h of [...groups].filter(h=>h.g===g)){rules?.release(h);if(h.loop&&h.source.endAnimations?.length&&nAllowed10(g.c)&&ownerAlive(g)){h.source={...h.source,animations:h.source.endAnimations};h.born=NATIVE10.clock;h.life=Math.max(...h.source.animations.map(a=>a.stopTime));h.loop=false;h.ending194=true;}else retire(h);}return stopBase.apply(this,arguments);};
 function clear(){epoch++;monOwners.clear();for(const h of [...groups])retire(h);rules?.clear();rules=null;scene?.clear();scene=null;materials=null;black?.dispose();black=null;for(const[k,t]of owned){if(NATIVE10.textures.get(k)===t)NATIVE10.textures.delete(k);disposeTexture(t);}owned.clear();pending.clear();seen=new WeakMap();unready.clear();}
 const clearBase=nClear10;nClear10=function(){clear();return clearBase.apply(this,arguments);};const combatBase=combatClear;combatClear=function(){clear();return combatBase.apply(this,arguments);};
 const loadBase=loadModels23;loadModels23=async function(){const out=await loadBase.apply(this,arguments);await Promise.all((MOBILE_BOOT177?[MOBILE177.current]:Object.keys(keysByHero)).map(wait));return out;};
 const mobileBase=mobileLegacyHero177;mobileLegacyHero177=async function(h){const out=await mobileBase.apply(this,arguments);await wait(h);return out;};
 if(typeof mobilePrepareSnapshot177==='function'){const base=mobilePrepareSnapshot177;mobilePrepareSnapshot177=async function(snap){const out=await base.apply(this,arguments);await Promise.all([...new Set((snap?.units||[]).filter(u=>u.kind==='hero').map(u=>u.hero))].map(wait));return out;};}
 const startBase=startLocal23;startLocal23=async function(){const out=await startBase.apply(this,arguments);await Promise.all([...new Set((local23?.players||[]).map(u=>u.hero))].map(wait));return out;};
 const selectBase=selectHero;selectHero=function(h){const out=selectBase.apply(this,arguments);if(keysByHero[h])wait(h).catch(console.error);return out;};
 const syncBase=lanSync;lanSync=function(snap){for(const h of new Set([...(snap.roster||[]),...(snap.units||[])].map(u=>u.hero)))if(keysByHero[h])wait(h).catch(console.error);return syncBase.apply(this,arguments);};
 return{wait,clear,status:()=>({created,released,active:groups.size,textures:owned.size,pending:pending.size,unready:[...unready],sourceEffects:Object.keys(db.effects).length,scene:scene?.status()||null,materials:materials?.status()||null,ruleBoundaries:rules?.status()||null,remainingOwners:monOwners.status(),weaponFrames:[...groups].filter(h=>h.nativeWeaponFrame194).map(h=>({key:h.key,...h.nativeWeaponFrame194})),frames:[...groups].filter(h=>h.worldFrame194).map(h=>({key:h.key,...h.worldFrame194})),endPhases:[...groups].filter(h=>h.ending194).map(h=>h.key)})};
})();
window.__SUPPORT_ORDINARY194=Object.freeze(supportOrdinary194);
