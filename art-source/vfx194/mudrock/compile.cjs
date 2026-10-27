'use strict';
// Compiles only independently exported source records. Never writes game/.
const fs=require('node:fs'),path=require('node:path'),assert=require('node:assert/strict'),crypto=require('node:crypto');
const DIR=__dirname,REPO=path.resolve(DIR,'../../..'),read=n=>JSON.parse(fs.readFileSync(path.join(DIR,n),'utf8')),sha=b=>crypto.createHash('sha256').update(b).digest('hex');
function compile(){
 const particles=read('native-data.json'),pa=read('native-assets.json'),mesh=read('mesh-renderers-source.json');
 assert.equal(pa.model.characterModelChanged,false);assert.equal(pa.model.replacements.length,21);
 const materials={},effects={},profiles={},renderers={},animations={},nodes={},usedTex=new Set(),usedParticleMeshes=new Set(),usedMeshes=new Set();
 const assetsByHash=new Map(),textureSettings={...particles.textureSettings,...mesh.textureSettings},tex={...particles.tex,...mesh.tex};
 for(const a of [...pa.files,...mesh.assets]){const file=path.resolve(REPO,a.path||path.join('art-source/vfx194/mudrock/textures',a.file));assert(file.startsWith(DIR+path.sep));const b=fs.readFileSync(file);assert.equal(sha(b),a.sha256,'Original decoded texture hash: '+a.key);assert.equal(b.length,a.bytes);const prior=assetsByHash.get(a.sha256);if(prior)assert.equal(prior.bytes,a.bytes);else assetsByHash.set(a.sha256,{...a,path:path.relative(REPO,file).split(path.sep).join('/'),url:'assets/'+a.sha256+'.png'});}
 for(const pair of pa.model.replacements){
  const key=pair.fromEffect,prefab=mesh.prefabs[key],profile=pa.prefabs.find(p=>p.name===pair.toEffect);assert(prefab&&profile);
  const prs=prefab.trailRenderers.filter(r=>r.rendererType==='ParticleSystemRenderer'),rows=[];
  for(const source of particles.effects[pair.toEffect]){
   const relative=source.path.split('/').slice(1).join('/'),renderer=prs.find(r=>r.path===relative);assert(renderer,'Native PSRenderer: '+source.path);assert.equal(source.native.rendererEnabled,renderer.rendererEnabled);assert.equal(source.native.activeInHierarchy,renderer.activeInHierarchy);
   if(!renderer.rendererEnabled||!renderer.activeInHierarchy)continue;
   assert.equal(new Set(renderer.materials).size,1,'Native distinct PS materials require explicit submesh support');
   const mk=renderer.materials[0],material=mesh.materials[mk];assert(material&&material.shader);materials[mk]=material;
   const row={...source,path:relative,material:mk,tex:material.texenv._MainTex,shader:material.shader,mflt:material.mflt,mcol:material.mcol,texenv:material.texenv,texenv_st:material.texenv_st,shaderState:material.shaderState,transformChain:renderer.transformChain,uvrect:material.texenv_st._MainTex||{s:[1,1],o:[0,0]}};
   // This one native Anchor material intentionally leaves _MainTex null;
   // its source shader property declares the white default. The real torus
   // geometry, dissolve texture and alpha remain mandatory.
   if(!row.tex){assert(material.shader.endsWith('/Disturb Anchor'));assert.equal(material.rawSavedProperties.m_TexEnvs.find(([n])=>n==='_MainTex')[1].m_Texture.m_PathID,'0');row.nativeMainDefault='white';}
   for(const t of Object.values(material.texenv))usedTex.add(t);
   if(row.mesh)usedParticleMeshes.add(row.mesh);rows.push(row);
  }
  effects[key]=rows;renderers[key]=prefab.renderers.filter(r=>r.rendererEnabled&&r.activeInHierarchy);
  for(const r of renderers[key]){usedMeshes.add(r.mesh);for(const k of r.materials){materials[k]=mesh.materials[k];for(const t of Object.values(materials[k].texenv))usedTex.add(t);}}
  nodes[key]=prefab.nodes.map(n=>({path:n.path,trs:n.trs,activeSelf:n.activeSelf,activeInHierarchy:n.activeInHierarchy}));
  const clips={};for(const a of prefab.animators)for(const k of a.clips){assert(mesh.animationClips[k].decoded.bindings.every(b=>b.pathString!==undefined&&b.property),'No missing native animation binding');clips[k]={name:mesh.animationClips[k].name,...mesh.animationClips[k].decoded};}animations[key]=clips;
  profiles[key]={name:pair.toEffect,config:profile.config,sourceRoot:prefab.root,activeParticles:rows.length,activeMeshes:renderers[key].length};
 }
 const activeParticles=Object.values(effects).reduce((n,x)=>n+x.length,0),activeMeshes=Object.values(renderers).reduce((n,x)=>n+x.length,0);assert.equal(activeParticles,115);assert.equal(activeMeshes,25);
 for(const key of ['mudrok_skill_03_sleep','mudrok_skill_03_buff_02']){assert.equal(effects[key].length,0);assert.equal(renderers[key].length,0);}
 const activeShaders=[...new Set(Object.values(materials).map(m=>m.shader))].sort();assert.equal(activeShaders.length,9);
 for(const m of Object.values(materials)){assert.equal(m.shaderState.srcBlend,5);assert([1,10].includes(m.shaderState.dstBlend));assert.equal(m.shaderState.zWrite,0);assert([0,4].includes(m.shaderState.zTest));assert.equal(m.shaderState.cull,0);if(m.shader.includes('Disturb Anchor'))assert.deepEqual(m.validKeywords,[],'Obsidian native Anchor has no _WEIGHT_ON keyword');}
 const textures={};for(const k of usedTex){assert(tex[k],k);textures[k]=tex[k];}
 const urls=new Set(Object.values(textures)),assets=[...assetsByHash.values()].filter(a=>urls.has(a.url)).sort((a,b)=>a.sha256.localeCompare(b.sha256));assert.equal(urls.size,assets.length,'Every runtime texture resolves to exactly one content-addressed file');
 // Raw renderer/shader/gradient trees stay in their content-addressed source
 // evidence. They are not executable state and must not be parsed by every
 // phone at launch. Keep every parameter actually consumed by native playback.
 for(const rows of Object.values(effects))for(const r of rows){delete r.materials;delete r.chain;delete r.pos;delete r.trs;delete r.trailModule;if(r.nativeNoise194){delete r.nativeNoise194.raw;if(!r.enabled.noise)delete r.nativeNoise194;}const birth=r.nativeBirth194,sh=birth.shape;r.nativeBirth194={initial:{randomizeRotationDirection:birth.initial.randomizeRotationDirection,startColor:{minMaxState:birth.initial.startColor.minMaxState,minColor:birth.initial.startColor.minColor,maxColor:birth.initial.startColor.maxColor}},shape:sh.enabled?Object.fromEntries(['enabled','type','angle','radiusThickness','m_Position','m_Rotation','m_Scale','placementMode','m_UseMeshColors','radius','arc'].map(k=>[k,sh[k]])):{enabled:false}};if(sh.enabled){r.nativeBirth194.shape.radius={value:sh.radius.value,mode:sh.radius.mode};r.nativeBirth194.shape.arc={value:sh.arc.value,mode:sh.arc.mode};}assert([0,2].includes(birth.initial.startColor.minMaxState),'Enabled source start-color mode requires an exact implementation');}
 for(const[key,m]of Object.entries(materials))materials[key]=Object.fromEntries(['name','pathID','cab','rawObjectSHA256','shader','shaderProvenance','shaderState','mflt','mcol','texenv','texenv_st','validKeywords','invalidKeywords'].map(k=>[k,m[k]]));
 for(const[key,rows]of Object.entries(renderers))renderers[key]=rows.map(r=>Object.fromEntries(['name','path','mesh','materials'].map(k=>[k,r[k]])));
 for(const clips of Object.values(animations))for(const c of Object.values(clips))c.bindings=c.bindings.map(b=>({typeID:b.typeID,pathString:b.pathString,property:b.property,channels:b.channels}));
 const db={revision:194,hero:'mudrock',skin:'char_311_mudrok_ambienceSynesthesia#2',characterModelChanged:false,profiles,effects,renderers,nodes,animations,materials,particleMeshes:Object.fromEntries([...usedParticleMeshes].map(k=>[k,particles.meshes[k]])),meshes:Object.fromEntries([...usedMeshes].map(k=>[k,mesh.meshes[k]])),tex:textures,textureSettings:Object.fromEntries([...usedTex].map(k=>[k,textureSettings[k]])),source:{particleDataSHA256:sha(fs.readFileSync(path.join(DIR,'native-data.json'))),meshDataSHA256:sha(fs.readFileSync(path.join(DIR,'mesh-renderers-source.json'))),effectsBundleSHA256:pa.sources.find(s=>s.file==='battle/prefabs/effects/mudrok.ab').sha256,skinBundleSHA256:'d215d59a473cc5053b2954f3fde28c893f7d12bdf4832a93781af7097fa47a48'},totals:{profiles:21,activeParticles,activeMeshes,materials:Object.keys(materials).length,shaderFamilies:activeShaders.length,textures:assets.length}};
 return{db,assets};
}
if(require.main===module){const c=compile();fs.writeFileSync(path.join(DIR,'runtime-data.json'),JSON.stringify(c.db));fs.writeFileSync(path.join(DIR,'assets.json'),JSON.stringify(c.assets,null,2)+'\n');console.log(JSON.stringify({...c.db.totals,bytes:Buffer.byteLength(JSON.stringify(c.db))}));}
module.exports={compile};
