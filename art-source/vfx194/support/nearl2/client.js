// Nearl2 ordinary FX are requested by the existing native PS owner. No extra
// cast, proxy particle, field, gameplay command or second effect owner is made.
const nearlOrdinary194=(()=>{
 const db=NEARL_ORDINARY194,active=new Set(),pending=new Map(),owned=new Map(),disposed=new WeakSet(),unready=new Set();let seen=new WeakMap(),epoch=0,scene=null,materials=null,black=null,created=0,released=0;
 const keys=new Set(Object.values(db.materials).flatMap(m=>Object.values(m.texenv).filter(Boolean)));
 const texture=k=>{const t=NATIVE10.textures.get(k);return t?.image&&(t.image.complete===undefined||t.image.complete)&&(t.image.width||t.image.naturalWidth)?t:null;};
 const wrap=n=>n===1?THREE.ClampToEdgeWrapping:n===2?THREE.MirroredRepeatWrapping:THREE.RepeatWrapping;
 const dispose=t=>{if(!disposed.has(t)){disposed.add(t);t.dispose();}};
 function ensure(k){if(texture(k))return Promise.resolve();if(pending.has(k))return pending.get(k);const generation=epoch;let t;const promise=new Promise((resolve,reject)=>{t=new THREE.TextureLoader().load(db.tex[k],()=>{if(generation!==epoch)dispose(t);resolve();},undefined,()=>{if(NATIVE10.textures.get(k)===t)NATIVE10.textures.delete(k);if(owned.get(k)===t)owned.delete(k);dispose(t);reject(Error('Original Nearl2 ordinary texture failed '+k));});const s=db.textureSettings[k];t.wrapS=wrap(s.wrapU);t.wrapT=wrap(s.wrapV);t.magFilter=s.filter===0?THREE.NearestFilter:THREE.LinearFilter;t.minFilter=s.filter===0?THREE.NearestFilter:THREE.LinearMipmapLinearFilter;NATIVE10.textures.set(k,t);owned.set(k,t);}).finally(()=>{if(pending.get(k)===promise)pending.delete(k);});pending.set(k,promise);return promise;}
 const ready=()=>[...keys].every(k=>!!texture(k)),wait=h=>h==='nearl2'?Promise.all([...keys].map(ensure)):Promise.resolve();
 function factory(){if(scene)return scene;black=new THREE.DataTexture(new Uint8Array([0,0,0,255]),1,1);black.needsUpdate=true;materials=createNearlOrdinaryMaterials194({db,texture,white:FX3_WHITE,black});scene=createNearlOrdinaryScene194({db,materials,foreground:()=>window.__NATIVE_FOREGROUND193});return scene;}
 function ownerAlive(g){if(!LAN.active)return true;const id=g.c.ownerRef?.net?.id||g.c.ownerRef?.id;return !id||!!LAN.snapshot?.units.some(u=>u.id===id&&u.alive);}
 function retire(h){if(!active.has(h))return;scene.release(h);h.g.nativeOrdinaryHolders194?.delete(h);active.delete(h);released++;}
 function discover(g){if(g.c?.hero!=='nearl2'||g.stop)return;let known=seen.get(g);if(!known)seen.set(g,known=new Set());for(const sys of g.systems){const key='nearl2|'+(sys.r.effect||'').toLowerCase(),source=db.effects[key];if(!source||known.has(key))continue;if(!ready()){unready.add(key);wait('nearl2').catch(console.error);continue;}
   const age=window.__NATIVE_PARTICLE194.wallAge(sys),h=factory().attach(g,key,{born:NATIVE10.clock-age,factor:1});if(!h)continue;known.add(key);unready.delete(key);active.add(h);created++;if(!g.nativeOrdinaryHolders194)g.nativeOrdinaryHolders194=new Set();g.nativeOrdinaryHolders194.add(h);h.life=Math.max(source.span,.1,...g.systems.filter(s=>s.r.effect===sys.r.effect).map(s=>(Math.max(0,s.r.delay||0)+Math.max(.08,s.r.len||.4)+Math.max(.2,s.r.life?.max||1))/(s.r.sim||1)));
  }}
 function animate(){for(const h of [...active]){if(!NATIVE10.groups.includes(h.g)||h.g.stop||!nAllowed10(h.g.c)||!ownerAlive(h.g)||!h.loop&&NATIVE10.clock-h.born>=h.life){retire(h);continue;}scene.animate(h,NATIVE10.clock-h.born);}}
 const playBase=nPlay10;nPlay10=function(){const g=playBase.apply(this,arguments);if(g)discover(g);return g;};
 const tickBase=nTick10;nTick10=function(){for(const g of NATIVE10.groups)discover(g);animate();const out=tickBase.apply(this,arguments);for(const g of NATIVE10.groups)discover(g);animate();return out;};
 const stopBase=nStop10;nStop10=function(g){if(g)for(const h of [...active])if(h.g===g)retire(h);return stopBase.apply(this,arguments);};
 function clear(){epoch++;for(const h of [...active])retire(h);scene?.clear();scene=null;materials=null;black?.dispose();black=null;for(const[k,t]of owned){if(NATIVE10.textures.get(k)===t)NATIVE10.textures.delete(k);dispose(t);}owned.clear();pending.clear();seen=new WeakMap();unready.clear();}
 const clearBase=nClear10;nClear10=function(){clear();return clearBase.apply(this,arguments);};const combatBase=combatClear;combatClear=function(){clear();return combatBase.apply(this,arguments);};
 const loadBase=loadModels23;loadModels23=async function(){const out=await loadBase.apply(this,arguments);if(!MOBILE_BOOT177||MOBILE177.current==='nearl2')await wait('nearl2');return out;};
 const mobileBase=mobileLegacyHero177;mobileLegacyHero177=async function(h){const out=await mobileBase.apply(this,arguments);await wait(h);return out;};
 if(typeof mobilePrepareSnapshot177==='function'){const base=mobilePrepareSnapshot177;mobilePrepareSnapshot177=async function(snap){const out=await base.apply(this,arguments);if(snap?.units?.some(u=>u.hero==='nearl2'))await wait('nearl2');return out;};}
 const startBase=startLocal23;startLocal23=async function(){const out=await startBase.apply(this,arguments);if(local23?.players?.some(u=>u.hero==='nearl2'))await wait('nearl2');return out;};
 const selectBase=selectHero;selectHero=function(h){const out=selectBase.apply(this,arguments);if(h==='nearl2')wait(h).catch(console.error);return out;};
 const syncBase=lanSync;lanSync=function(snap){if([...(snap.roster||[]),...(snap.units||[])].some(u=>u.hero==='nearl2'))wait('nearl2').catch(console.error);return syncBase.apply(this,arguments);};
 return{wait,clear,status:()=>({created,released,active:active.size,pending:pending.size,textures:owned.size,unready:[...unready],sourceEffects:Object.keys(db.effects).length,scene:scene?.status()||null,materials:materials?.status()||null})};
})();
window.__NEARL_ORDINARY194=Object.freeze(nearlOrdinary194);
