'use strict';
// Six actually played native Nearl2 prefabs; ordinary geometry is independent
// of their existing PS rows. No game installation or local AB read occurs here.
const fs=require('node:fs'),path=require('node:path'),assert=require('node:assert/strict'),crypto=require('node:crypto');
const HERE=__dirname,ROOT=path.resolve(HERE,'../../../..'),sha=b=>crypto.createHash('sha256').update(b).digest('hex');
const EXPECTED={nearl2_attack_01_start:4,nearl2_skill_01_start:3,nearl2_skill_01_buff:2,nearl2_skill_02_start:4,nearl2_skill_02_buff:3,nearl2_skill_03_start:2};
function compile(){
 const bytes=fs.readFileSync(path.join(HERE,'mesh-renderers-source.json')),d=JSON.parse(bytes);assert.equal(d.hero,'nearl2');const effects={},meshes={},materials={},tex={},textureSettings={},assets=new Map();
 const proof=JSON.parse(fs.readFileSync(path.join(HERE,'shader-proof/l2d-dissolve-equivalence.json')));assert.equal(proof.l2dShaderRawSHA256,'77cf0e74f371bd38c5fe6abc90832dfeb872ac1b3f591bc8a15d43ba7c09228d');assert(proof.programs.length===2&&proof.programs.every(p=>p.instructionTextIdentical&&p.baseCode===p.l2dCode));
 for(const[effect,count]of Object.entries(EXPECTED)){
  const p=d.prefabs['nearl2:'+effect];assert(p&&p.renderers.length===count);const nodes=p.nodes.map(n=>({id:n.transformPathID,parent:n.parentTransformPathID,path:n.path,name:n.name,active:!!n.activeSelf,trs:{p:n.trs.p,r:n.trs.r,s:n.trs.s},source:{cab:n.cab,pathID:n.pathID,rawObjectSHA256:n.rawObjectSHA256}})),byPath=new Map();
  for(const n of nodes){assert(!byPath.has(n.path),'Native Nearl2 duplicate path requires explicit Animator resolution');byPath.set(n.path,n);}assert.equal(nodes.filter(n=>!nodes.some(p=>p.id===n.parent)).length,1);
  const renderers=p.renderers.map(r=>{assert(r.activeInHierarchy&&r.rendererEnabled);assert.equal(r.materials.length,1);return{id:r.rendererProvenance.pathID,node:r.transformPathID,path:r.path,name:r.name,mesh:r.mesh,material:r.materials[0],enabled:r.rendererEnabled,sorting:r.rawRenderer.m_SortingOrder||0,source:r.rendererProvenance};});
  const animations=[];let span=0;
  for(const a of p.animators){
   assert(a.raw.m_Enabled);const controller=d.controllers[a.controller];assert(controller);const machines=controller.raw.m_Controller.m_StateMachineArray;assert.equal(machines.length,1);const machine=machines[0].data;assert.equal(machine.m_DefaultState,0);assert.equal(machine.m_StateConstantArray.length,1);const state=machine.m_StateConstantArray[0].data;assert.equal(state.m_Speed,1);assert.equal(state.m_BlendTreeConstantArray.length,1);const blend=state.m_BlendTreeConstantArray[0].data.m_NodeArray;assert.equal(blend.length,1);assert.equal(blend[0].data.m_ChildIndices.length,0);const key=a.clips[blend[0].data.m_ClipID],c=d.animationClips[key];assert(c&&c.decoded);
   const bindings=c.decoded.bindings.map(b=>{assert([1,4,23,199].includes(b.typeID));if(b.typeID===199)return null;const n=byPath.get(b.pathString);assert(n,'Original Nearl2 ordinary Animator target not resolved');assert(b.property,'Unknown original Nearl2 animated property');assert(b.channels.length>0);return{node:n.id,path:n.path,type:b.typeID,sourceClassID:b.typeID,property:b.property,channels:b.channels};}).filter(Boolean);
   animations.push({source:{key,cab:c.cab,pathID:c.pathID,rawObjectSHA256:c.rawObjectSHA256},animatorPath:a.path,stopTime:c.decoded.stopTime,startTime:c.decoded.startTime,loop:c.decoded.loop,speed:1,bindings,ignored:[]});span=Math.max(span,c.decoded.stopTime);
  }
  assert.equal(animations.length,effect==='nearl2_skill_01_buff'?0:1);
  const uvDrivers=[];
  for(const v of p.drivers){const raw=v.raw;if(!raw.m_Enabled||raw.xspeed===undefined)continue;const node=p.nodes.find(n=>n.gameObjectPathID===raw.m_GameObject.m_PathID);assert(node);if(!renderers.some(r=>r.node===node.transformPathID))continue;const sc=v.script.raw;assert.equal(sc.m_Namespace,'Torappu.Fx');assert.equal(sc.m_ClassName,'FxUVTweener');assert.equal(v.script.rawObjectSHA256,'e51adde0753ed2c6b8bf6189d2f4c78230380c8de2327011abe833dbf3595a8f');
   uvDrivers.push({node:node.transformPathID,source:{cab:v.cab,pathID:v.pathID,rawObjectSHA256:v.rawObjectSHA256},script:{cab:v.script.cab,pathID:v.script.pathID,rawObjectSHA256:v.script.rawObjectSHA256},advanced:false,keepInitOffset:raw.keepInitOffset,xspeed:raw.xspeed,yspeed:raw.yspeed,useSecondMap:raw.useSecondMap,secondMapName:raw.secondMapName,secondXSpeed:raw.secondXSpeed,secondYSpeed:raw.secondYSpeed,protectMainUV:raw.protectMainUV,protectSecondUV:raw.protectSecondUV});
  }
  for(const r of renderers){
   const raw=d.meshes[r.mesh],mp=d.meshProvenance[r.mesh],mb=fs.readFileSync(path.join(ROOT,mp.file));assert.equal(sha(mb),mp.decodedSHA256);assert.deepEqual(JSON.parse(mb),raw);assert.equal(raw.v.length,raw.uv.length);if(raw.color)assert.equal(raw.color.length,raw.v.length);assert(raw.tri.every(i=>i>=0&&i<raw.v.length));meshes[r.mesh]=raw;
   const m=d.materials[r.material];assert(!m.validKeywords.includes('_HGCUSTOMVERTEXSTREAM_ON'));materials[r.material]={name:m.name,source:{cab:m.cab,pathID:m.pathID,rawObjectSHA256:m.rawObjectSHA256},shader:m.shader,shaderSource:m.shaderProvenance,state:m.shaderState,shaderState:m.shaderState,mflt:m.mflt,mcol:m.mcol,texenv:m.texenv,texenv_st:m.texenv_st,validKeywords:m.validKeywords};
   for(const k of Object.values(m.texenv).filter(Boolean)){tex[k]=d.tex[k];textureSettings[k]=d.textureSettings[k];const a=d.assets.find(a=>a.key===k);assert(a);const source=path.join(ROOT,a.path);assert.equal(sha(fs.readFileSync(source)),a.sha256);const prev=assets.get(a.file);if(prev)assert.equal(prev.sha256,a.sha256);else assets.set(a.file,{...a,source,mime:'image/png'});}
  }
  effects['nearl2|'+effect]={hero:'nearl2',effect,nodes,renderers,animations,endAnimations:[],uvDrivers,span,source:p.root,sourceRendererCount:count,excludedNativeGrid:[]};
 }
 assert.equal(Object.keys(d.prefabs).length,6);
 const db={schemaVersion:194,source:{file:'mesh-renderers-source.json',sha256:sha(bytes),exporter:d.provenance.exporterSHA256},effects,meshes,materials,tex,textureSettings,assets:[...assets.values()].map(({source,...a})=>a),pending:[]};return{db,assets:[...assets.values()]};
}
module.exports={compile,EXPECTED};
