// Source-bound material repair only. Existing scheduling, authoritative shots,
// original matrices and the owners of unsupported shaders remain in place.
const supportCustom194=(()=>{
 const db=SUPPORT_MATERIAL194,pending=new Map(),ownedTextures=new Map(),queued=new Set();let generation=0,white=null,black=null;
 const wrap=n=>n===1?THREE.ClampToEdgeWrapping:n===2?THREE.MirroredRepeatWrapping:THREE.RepeatWrapping;
 function fallback(dark){let t=dark?black:white;if(!t){t=new THREE.DataTexture(new Uint8Array(dark?[0,0,0,255]:[255,255,255,255]),1,1);t.needsUpdate=true;if(dark)black=t;else white=t;}return t;}
 function ensure(key){if(pending.has(key))return pending.get(key);const current=NATIVE10.textures.get(key);if(current?.image)return Promise.resolve();let texture;const epoch=generation,promise=new Promise((resolve,reject)=>{texture=new THREE.TextureLoader().load(db.tex[key],()=>{if(epoch!==generation)texture.dispose();resolve();},undefined,()=>{if(NATIVE10.textures.get(key)===texture)NATIVE10.textures.delete(key);ownedTextures.delete(key);texture.dispose();reject(Error('Original support texture failed '+key));});const settings=db.textureSettings[key];texture.wrapS=wrap(settings.wrapU);texture.wrapT=wrap(settings.wrapV);NATIVE10.textures.set(key,texture);ownedTextures.set(key,texture);}).finally(()=>{if(pending.get(key)===promise)pending.delete(key);});pending.set(key,promise);return promise;}
 const wait=hero=>Promise.all((hero?db.keysByHero[hero]||[]:Object.keys(db.tex)).map(ensure));
 // Defaults are owned by this adapter and shared only within its factory.
 const defaults={get white(){return fallback(false);},get black(){return fallback(true);}};
 let materials=null;
 function factory(){return materials??=createNativeCustomMaterials194({texture:key=>NATIVE10.textures.get(key),white:defaults.white,black:defaults.black});}
 const ready=m=>Object.values(m.texenv).every(k=>{const t=NATIVE10.textures.get(k);return !!t?.image&&(t.image.complete===undefined||t.image.complete)&&!!(t.image.width||t.image.naturalWidth);});
 function attach(s,key){const binding=db.bindings[key];if(!binding)return false;if(s.mat.fragmentShader!==NATIVE_FS10&&!s.mat.userData.nativeCustom194)return false;const material=db.materials[binding.material],sourceKey=material.source.cab+':'+material.source.pathID;if(!ready(material)){if(!queued.has(s)){const epoch=generation;s.mesh.visible=false;queued.add(s);wait(s.c.hero).then(()=>{queued.delete(s);if(epoch===generation&&s.mesh.parent&&NATIVE10.systems.includes(s)&&!s.g.stop){s.mesh.visible=true;attach(s,key);}}).catch(console.error);}return false;}return factory().adopt(s,{sourceKey,material,shaderProof:material.source.shader.rawObjectSHA256,custom:binding.custom,startColor:binding.startColor,colorOverLifetime:binding.colorOverLifetime,meshVertexColors:binding.meshVertexColors});}
 function tick(){if(materials)for(const s of NATIVE10.systems)if(materials.state(s))materials.update(s);}
 function clear(){generation++;queued.clear();materials?.clear();materials=null;for(const[key,t]of ownedTextures){if(NATIVE10.textures.get(key)===t)NATIVE10.textures.delete(key);t.dispose();}ownedTextures.clear();pending.clear();white?.dispose();black?.dispose();white=black=null;}
 const tickBase=nTick10;nTick10=function(){const out=tickBase.apply(this,arguments);tick();return out;};
 const disposeBase=nDispose10;nDispose10=function(s){queued.delete(s);materials?.dispose(s);return disposeBase.apply(this,arguments);};
 const clearBase=nClear10;nClear10=function(){clear();return clearBase.apply(this,arguments);};const combatBase=combatClear;combatClear=function(){clear();return combatBase.apply(this,arguments);};
 const loadBase=loadModels23;loadModels23=async function(){await loadBase.apply(this,arguments);await wait(MOBILE_BOOT177?MOBILE177.current:null);};
 const mobileBase=mobileLegacyHero177;mobileLegacyHero177=async function(h){const out=await mobileBase.apply(this,arguments);await wait(h);return out;};
 const selectBase=selectHero;selectHero=function(h){if(db.keysByHero[h])wait(h).catch(console.error);return selectBase.apply(this,arguments);};
 const startBase=startLocal23;startLocal23=async function(){const out=await startBase.apply(this,arguments);await Promise.all([...new Set((local23?.players||[]).map(p=>p.hero))].map(wait));return out;};
 const syncBase=lanSync;lanSync=function(snapshot){for(const h of new Set([...(snapshot.roster||[]),...(snapshot.units||[])].map(u=>u.hero)))if(db.keysByHero[h])wait(h).catch(console.error);return syncBase.apply(this,arguments);};
 return{attach,clear,status:()=>({textures:ownedTextures.size,pending:pending.size,queued:queued.size,materials:materials?.status()||null,bindings:Object.keys(db.bindings).length})};
})();
