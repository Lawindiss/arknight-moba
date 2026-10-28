'use strict';
// The existing native geometry/Animator compiler is reused with only an
// explicitly narrowed input directory/hero list. No generated game files.
const fs=require('node:fs'),path=require('node:path'),assert=require('node:assert/strict'),crypto=require('node:crypto');
const DIR=__dirname,ROOT=path.resolve(DIR,'../..'),sha=b=>crypto.createHash('sha256').update(b).digest('hex');
const compiler=path.join(ROOT,'art-source/vfx194/melee/ordinary/compile.cjs');
let source=fs.readFileSync(compiler,'utf8');
function once(old,next){assert.equal(source.split(old).length,2,old);source=source.replace(old,next);}
once("const HERE=__dirname,sha=", "const HERE="+JSON.stringify(path.join(DIR,'ordinary'))+",sha=");
once("['chen','ascln','ulpian','zuole','bagpipe','mlynar']", "['wisdel']");
fs.writeFileSync(path.join(DIR,'ordinary/live-ordinary-routes.json'),JSON.stringify({rows:[]}));
const compilerModule={exports:{}};new Function('require','__dirname','module','console',source)(require,path.dirname(compiler),compilerModule,console);
const db=JSON.parse(fs.readFileSync(path.join(DIR,'ordinary/runtime-data.json'),'utf8'));
const defaults=JSON.parse(fs.readFileSync(path.join(DIR,'texture-defaults-source.json'),'utf8'));for(const[k,m]of Object.entries(db.materials))m.sampledTextureDefaults194=defaults[k]||{};
const particle=JSON.parse(fs.readFileSync(path.join(DIR,'particles/native-data.json'),'utf8'));
const normalize=require('../vfx194/shared/native-custom-source.cjs');
const original=JSON.parse(fs.readFileSync(path.join(DIR,'ordinary/wisdel-ordinary-source.json'),'utf8'));
for(const [effect,p]of Object.entries(original.prefabs)){
 const e=db.effects['wisdel|'+effect];e.particleAnimations=[];
 for(const a of p.animators){for(const key of a.clips){const c=original.animationClips[key],byCRC=new Map();
  for(const n of e.nodes){if(a.path&&n.path!==a.path&&!n.path.startsWith(a.path+'/'))continue;const relative=a.path?n.path.slice(a.path.length).replace(/^\//,''):n.path;byCRC.set(compilerModule.exports.crc32(relative),n);}
  const bindings=[],ignored=[];for(const b of c.decoded.bindings){const n=byCRC.get(b.path);if(!n){ignored.push({crc:b.path,type:b.typeID,property:b.property,reason:'Shared original controller path absent in this prefab; original engine ignores it'});continue;}if(b.typeID===120&&b.customType===29&&b.attribute===3982886636)b.property='m_Parameters.widthMultiplier';if([1,4,120,199].includes(b.typeID)&&b.property)bindings.push({node:n.id,path:n.path,type:b.typeID,property:b.property,channels:b.channels});}
  e.particleAnimations.push({source:{key,...c.rawObjectSHA256&&{rawObjectSHA256:c.rawObjectSHA256}},loop:c.decoded.loop,stopTime:c.decoded.stopTime,bindings,ignored});
 }}
}
const byName=new Map(Object.entries(db.materials).map(([k,v])=>[v.name,k]));
for(const [key,mesh]of Object.entries(particle.meshes))db.meshes[key]=mesh;
Object.assign(db.tex,particle.tex);Object.assign(db.textureSettings,particle.textureSettings);
const materialKeyById=new Map(Object.entries(db.materials).map(([k,v])=>[v.source.cab+':'+v.source.pathID,k]));
for(const [effect,rows]of Object.entries(particle.effects)){
 for(const row of rows){
  const raw=row.nativeRawPS194,renderer=row.nativeRenderer194;
  row.nativeCustomData194=normalize.normalizeCustomData194(raw.CustomDataModule,renderer);
  row.nativeStartColor194=normalize.gradient(raw.InitialModule.startColor);
  row.nativeColorOverLifetime194={enabled:raw.ColorModule.enabled,gradient:normalize.gradient(raw.ColorModule.gradient)};
  const materialSource=row.nativeMaterial195;assert(materialSource,'Exact CAB material identity required');
  row.materialKey194=materialKeyById.get(materialSource.cab+':'+materialSource.pathID);assert(row.materialKey194,'Actual material in ordinary source: '+row.mat);
  row.rendererSorting194=renderer.m_SortingOrder||0;
  row.transformId194=db.effects['wisdel|'+effect].nodes.find(n=>n.source.pathID===String(raw.m_GameObject.m_PathID))?.id;
  // Match the original Transform by GameObject identity, never by sibling name.
  const prefab=original.prefabs[effect];
  row.transformId194=prefab.nodes.find(n=>n.gameObjectPathID===String(raw.m_GameObject.m_PathID))?.transformPathID;assert(row.transformId194);
  delete row.nativeRawPS194;delete row.nativeRenderer194;
 }
}
db.particleEffects=particle.effects;
db.exportProof=JSON.parse(fs.readFileSync(path.join(DIR,'export-proof.json'),'utf8'));
db.skin={};const rawSkin=JSON.parse(fs.readFileSync(path.join(DIR,'skin-source.json'),'utf8'));for(const[k,v]of Object.entries(rawSkin)){db.skin[k]={};for(const side of ['front','back']){const a=v[side];if(!a)continue;const bone=a.muzzle.chain.flatMap(n=>n.components).find(c=>c.raw.boneName)?.raw.boneName;db.skin[k][side]={source:v.source,spineScale:v.spineScale,renderer:a.renderer.chain.slice(1).map(n=>({source:{cab:n.cab,pathID:n.pathID,rawSHA256:n.rawSHA256},p:Object.values(n.p),r:Object.values(n.r),s:Object.values(n.s)})),assetScale:a.renderer.assetScale,muzzleBone:bone,skeletonText:a.renderer.skeletonText};assert(bone);}}
db.skinIdentity=JSON.parse(fs.readFileSync(path.join(DIR,'skin-identity-source.json'),'utf8'));
db.sourceManifest={ordinarySHA256:sha(fs.readFileSync(path.join(DIR,'ordinary/wisdel-ordinary-source.json'))),particlesSHA256:sha(fs.readFileSync(path.join(DIR,'particles/native-data.json'))),compiler:{file:'art-source/vfx194/melee/ordinary/compile.cjs',sha256:sha(fs.readFileSync(compiler)),selectedExecutedSourceSHA256:sha(source)}};
const files=new Map();
for(const a of db.assets){const source=path.resolve(DIR,'ordinary',a.source);files.set(a.file,{file:a.file,source:path.relative(DIR,source).replaceAll('\\','/'),bytes:fs.statSync(source).size,sha256:a.sha256,mime:'image/png'});}
for(const a of JSON.parse(fs.readFileSync(path.join(DIR,'particles/native-assets.json'),'utf8')).files){const source=path.join(DIR,'particles/textures',a.file);const b=fs.readFileSync(source);assert.equal(sha(b),a.sha256);files.set(a.file,{file:a.file,source:path.relative(DIR,source).replaceAll('\\','/'),bytes:b.length,sha256:a.sha256,mime:'image/png'});}
db.assets=[...files.values()];
db.lines={};for(const[name,p]of Object.entries(original.prefabs)){db.lines[name]=p.trailRenderers.filter(r=>['LineRenderer','TrailRenderer'].includes(r.rendererType)&&r.activeInHierarchy&&r.rendererEnabled).map(r=>({...r,sourceNodeID:r.transformPathID}));db.effects['wisdel|'+name].drivers=p.drivers;}
const output=path.join(DIR,'runtime-data.json');fs.writeFileSync(output,JSON.stringify(db));
console.log(JSON.stringify({file:output,sha256:sha(fs.readFileSync(output)),effects:Object.keys(db.effects).length,ordinary:Object.values(db.effects).reduce((n,x)=>n+x.renderers.length,0),particles:Object.values(db.particleEffects).flat().length,assets:db.assets.length}));
