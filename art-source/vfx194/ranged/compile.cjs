'use strict';
const fs=require('node:fs'),path=require('node:path'),assert=require('node:assert/strict'),crypto=require('node:crypto');
const root=path.resolve(__dirname,'../../..'),read=n=>JSON.parse(fs.readFileSync(path.join(__dirname,n),'utf8')),sha=b=>crypto.createHash('sha256').update(b).digest('hex');
const compact=v=>Array.isArray(v)?v.map(compact):v&&typeof v==='object'?Object.fromEntries(Object.entries(v).filter(([k])=>!['raw','rawSavedProperties','rawRenderState','properties','sources','notVisualAcceptance'].includes(k)).map(([k,x])=>[k,compact(x)])):v;
function compile(){
 const bound=read('bound-native-source.json'),mat=read('bound-materials-source.json'),fx=read('eyja/native-data.json'),mesh=read('eyja/mesh-renderers-source.json');
 const db={schemaVersion:1,heroes:Object.keys(bound.heroes),bindings:compact(bound.bindings),materials:compact(mat.materials),tex:{...mat.tex,...fx.tex,...mesh.tex},textureSettings:{...mat.textureSettings,...fx.textureSettings,...mesh.textureSettings},meshes:{...fx.meshes,...mesh.meshes},meshColors:compact(read('mesh-vertex-colors-source.json').entries),customData:compact(read('custom-data-source.json')),eyjaRig:read('eyja/rig-calibration.json'),eyjaEffects:{},nodes:{},renderers:{},trailRenderers:{},uvDrivers:{},animations:{},sourceReview:{runtimeSHA256:bound.sourceRuntimeSHA256,heroes:bound.heroes,visualAccepted:false}};
 db.bodyRendererTransforms=read('body-renderer-transforms.json');
 db.attachments=compact(read('attachments-source.json'));
 db.attachments.privateOwnerRules=read('private-owner-source.json').rules;
 db.nativePathIndex={};for(const[key,rows]of Object.entries(db.bindings))rows.forEach((r,i)=>{assert(r.nativePath);const nativeKey=[r.hero,r.effect||'',r.name,r.nativePath,r.tex].join('|');(db.nativePathIndex[nativeKey]||=[]).push({key,index:i});});
 Object.assign(db.materials,compact(mesh.materials));for(const[key,slots]of Object.entries(read('sampled-texture-defaults.json').sampledSlots)){assert(db.materials[key]);for(const[slot,r]of Object.entries(slots)){assert(!db.materials[key].texenv[slot]);assert.equal(db.materials[key].shader,r.shader);}db.materials[key].sampledTextureDefaults194=slots;}
 for(const[name,rows]of Object.entries(fx.effects)){
  const prefab=Object.values(mesh.prefabs).find(p=>p.name===name);assert(prefab,'Exact summer prefab hierarchy '+name);
  db.nodes[name]=prefab.nodes;db.renderers[name]=prefab.renderers;db.trailRenderers[name]=prefab.trailRenderers.filter(r=>r.rendererType==='TrailRenderer');db.uvDrivers[name]=[];db.animations[name]={};
  for(const a of prefab.animators)for(const key of a.clips){const clip=mesh.animationClips[key];db.animations[name][key]={name:clip.name,...clip.decoded,unboundNativePathCRC32:clip.unboundNativePathCRC32};}
  if(db.eyjaRig.appliesTo.includes(name))for(const driver of prefab.drivers.filter(d=>d.raw?.m_Enabled&&d.raw.xspeed!==undefined)){
   const d=driver.raw,node=prefab.nodes.find(n=>n.gameObjectPathID===d.m_GameObject.m_PathID);assert(node,'Exact native UV driver owner');assert.equal(d.keepInitOffset,1,'Only original keep-offset R drivers supported');
   assert(!Object.values(db.animations[name]).some(c=>c.bindings.some(b=>b.pathString===node.path&&b.property.includes('_ST'))),'UV scrolling must not replace native animated ST tracks');
   db.uvDrivers[name].push({path:node.path,source:{cab:driver.cab,pathID:driver.pathID,rawObjectSHA256:driver.rawObjectSHA256},keepInitOffset:d.keepInitOffset,protectMainUV:d.protectMainUV,xspeed:d.xspeed,yspeed:d.yspeed,useSecondMap:d.useSecondMap,protectSecondUV:d.protectSecondUV,secondMapName:d.secondMapName,secondXSpeed:d.secondXSpeed,secondYSpeed:d.secondYSpeed});
  }
  db.eyjaEffects[name]=rows.filter(r=>r.native.activeInHierarchy&&r.native.rendererEnabled).map(r=>{
   const material='ranged194eyjamesh:'+r.nativeMaterialKeys194[0],m=db.materials[material];assert(m,'Native summer particle material '+r.name);
   const nativePath=r.native.ancestry.slice(1).map(n=>n.name).join('/');
   return{...compact(r),path:nativePath,material,nativeMaterial194:material,tex:m.texenv._MainTex,texenv:m.texenv,texenv_st:m.texenv_st,mcol:m.mcol,mflt:{...m.mflt,_SrcBlend:m.shaderState.srcBlend,_DstBlend:m.shaderState.dstBlend},rangedSummer194:true};
  });
 }
 db.textureKeysByHero={};for(const h of db.heroes){const ms=h==='eyja'?new Set(Object.values(db.eyjaEffects).flat().map(r=>r.material).concat(Object.values(db.renderers).flat().flatMap(r=>r.materials),Object.values(db.trailRenderers).flat().flatMap(r=>r.materials))):new Set(Object.values(db.bindings).flat().filter(r=>r.hero===h).flatMap(r=>r.nativeMaterialKeys194));db.textureKeysByHero[h]=[...new Set([...ms].flatMap(k=>Object.values(db.materials[k]?.texenv||{})))];}
 // These reviewed ordinary body/aura meshes have no existing native owner.
 // Preserve their native transforms and actual per-prefab clip selection.
 const ordinarySources=['logos','exusiai'].map(h=>read('ordinary/'+h+'/mesh-renderers-source.json'));
 db.ordinary={heroes:['logos','exusiai'],rigScales:compact(read('ordinary/rig-scales.json')),meshProvenance:{},nodes:{},renderers:{},animations:{},phaseKeys:{logos:{'0:cast':'logos:logos_skill1_start_01','0:loop':'logos:logos_skill1_buff_01','1:loop':'logos:logos_skill2_buff_01','2:loop':'logos:logos_skill3_buff_01'},exusiai:{'0:loop':'exusiai:angel2_skill_1_buff_01','1:loop':'exusiai:angel2_skill_2_buff_02','2:loop':'exusiai:angel2_skill_3_buff_01'}}};
 for(const ordinary of ordinarySources){Object.assign(db.materials,compact(ordinary.materials));Object.assign(db.tex,ordinary.tex);Object.assign(db.textureSettings,ordinary.textureSettings);Object.assign(db.meshes,ordinary.meshes);Object.assign(db.ordinary.meshProvenance,ordinary.meshProvenance);
  for(const[key,p]of Object.entries(ordinary.prefabs)){db.ordinary.nodes[key]=compact(p.nodes);db.ordinary.renderers[key]=compact(p.renderers);db.ordinary.animations[key]={};for(const a of p.animators){assert(a.clips.length<=1,'Ordinary multi-state Animator needs explicit source state selection');for(const ck of a.clips){const c=ordinary.animationClips[ck];db.ordinary.animations[key][ck]={name:c.name,...compact(c.decoded)};}}}
  db.textureKeysByHero[ordinary.hero]=[...new Set([...db.textureKeysByHero[ordinary.hero],...Object.values(ordinary.materials).flatMap(m=>Object.values(m.texenv))])];
 }
 db.ordinary.sorting=read('ordinary/body-sort-classifications.json');
 assert.deepEqual(db.ordinary.sorting,require('./compile_body_sorting.cjs').compileBodySorting(read('ordinary/body-sorting-source.json'),db.bodyRendererTransforms,ordinarySources),'Native body sorting must be reproducible from checked-in original geometry, TRS, renderer and animation evidence');
 db.sourceReview.extraFX30=read('extra-fx30-source.json').source;
 const files=[...mat.assets,...mesh.assets,...read('eyja/native-assets.json').files,...ordinarySources.flatMap(s=>s.assets)],assets=new Map();
 for(const a of files){const p=path.resolve(root,a.path),bytes=fs.readFileSync(p);assert.equal(sha(bytes),a.sha256);assert.equal(bytes.length,a.bytes);const prev=assets.get(a.file);if(prev)assert.equal(prev.sha256,a.sha256);else assets.set(a.file,{...a,source:p});}
 return{db,assets:[...assets.values()]};
}
if(require.main===module){const {db,assets}=compile();console.log(JSON.stringify({heroes:db.heroes,bindings:Object.values(db.bindings).flat().length,materials:Object.keys(db.materials).length,textures:Object.keys(db.tex).length,eyjaEffects:Object.fromEntries(Object.entries(db.eyjaEffects).map(([k,v])=>[k,v.length])),meshes:Object.keys(db.meshes).length,files:assets.length,bytes:assets.reduce((n,a)=>n+a.bytes,0),runtimeDataBytes:Buffer.byteLength(JSON.stringify(db))},null,2));}
module.exports={compile};
