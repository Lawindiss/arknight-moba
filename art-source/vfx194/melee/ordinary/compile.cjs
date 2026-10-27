'use strict';
// Compile exact ordinary renderer sources. Animation CRCs are relative to each
// Animator instance, never a clip-global full path shared by Chen's ten hits.
const fs=require('node:fs'),path=require('node:path'),crypto=require('node:crypto'),assert=require('node:assert/strict');
const HERE=__dirname,sha=b=>crypto.createHash('sha256').update(b).digest('hex'),read=f=>JSON.parse(fs.readFileSync(path.join(HERE,f),'utf8'));
const table=Array.from({length:256},(_,n)=>{for(let i=0;i<8;i++)n=(n>>>1)^(n&1?0xedb88320:0);return n>>>0;});
function crc32(s){let n=0xffffffff;for(const x of Buffer.from(s))n=table[(n^x)&255]^(n>>>8);return(n^0xffffffff)>>>0;}
const materials={},meshes={},effects={},tex={},settings={},assets=new Map(),sources={},pending=[],inferred=[];
function original(m){return{cab:m.cab,pathID:m.pathID,rawObjectSHA256:m.rawObjectSHA256};}
for(const hero of ['chen','ascln','ulpian','zuole','bagpipe','mlynar']){
 const file=hero+'-ordinary-source.json',d=read(file);assert.equal(d.hero,hero);sources[hero]={file,sha256:sha(fs.readFileSync(path.join(HERE,file))),exporter:d.provenance.exporterSHA256};
 for(const [key,m]of Object.entries(d.meshes)){
  const p=d.meshProvenance[key],b=fs.readFileSync(path.join(HERE,'meshes',path.basename(p.file)));assert.equal(sha(b),p.decodedSHA256);assert.deepEqual(JSON.parse(b),m);assert.equal(m.v.length,m.uv.length);assert.ok(m.tri.every(i=>i>=0&&i<m.v.length));
  if(meshes[key])assert.deepEqual(meshes[key].geometry,m);else meshes[key]={geometry:m,source:p};
 }
 for(const [key,m]of Object.entries(d.materials)){
  const row={...m,source:original(m),shaderSource:m.shaderProvenance,state:m.shaderState};if(materials[key])assert.deepEqual(materials[key],row);else materials[key]=row;
 }
 Object.assign(tex,d.tex);Object.assign(settings,d.textureSettings);
 for(const a of d.assets){const p=path.join(HERE,'textures',a.file);assert.equal(sha(fs.readFileSync(p)),a.sha256);const prior=assets.get(a.file);if(prior)assert.equal(prior.sha256,a.sha256);else assets.set(a.file,{...a,source:path.relative(HERE,p).replaceAll('\\','/')});}
 for(const [effect,p]of Object.entries(d.prefabs)){
  const nodes=p.nodes.map(n=>({id:n.transformPathID,parent:n.parentTransformPathID,path:n.path,name:n.name,trs:{p:n.trs.p,r:n.trs.r,s:n.trs.s},active:n.activeSelf,source:original(n)})),byID=new Map(nodes.map(n=>[n.id,n]));
  assert.equal(byID.size,nodes.length);assert.equal(nodes.filter(n=>!byID.has(n.parent)).length,1);
  const renderers=p.renderers.map(r=>{assert.equal(r.materials.length,1);return{id:r.rendererProvenance.pathID,node:r.transformPathID,path:r.path,name:r.name,material:r.materials[0],mesh:r.mesh,enabled:r.rendererEnabled,sorting:r.rawRenderer.m_SortingOrder||0,source:r.rendererProvenance};});
  const animatedNodeIDs=new Set(renderers.map(r=>r.node));for(const r of renderers){let n=byID.get(r.node);while(n){animatedNodeIDs.add(n.id);n=byID.get(n.parent);}}
  const animations=[];let span=0;
  for(const a of p.animators){
   if(!a.raw.m_Enabled)continue;const prefix=a.path,controller=d.controllers[a.controller];assert.ok(controller,'Original controller must exist');
   const machines=controller.raw.m_Controller.m_StateMachineArray;assert.equal(machines.length,1,'Only actual single-state native controllers accepted');const machine=machines[0].data;assert.equal(machine.m_StateConstantArray.length,1);const state=machine.m_StateConstantArray[machine.m_DefaultState].data;assert.equal(state.m_TransitionConstantArray.length,0);assert.equal(a.clips.length,1);assert.equal(state.m_Speed,1);
   const index=new Map();for(const n of nodes){if(prefix&&n.path!==prefix&&!n.path.startsWith(prefix+'/'))continue;const relative=prefix?n.path.slice(prefix.length).replace(/^\//,''):n.path,k=crc32(relative);if(!index.has(k))index.set(k,[]);index.get(k).push(n);}
   for(const key of a.clips){const c=d.animationClips[key],bindings=[],ignored=[];
    for(const b of c.decoded.bindings){const hits=index.get(b.path)||[];if(!hits.length){ignored.push({crc:b.path,type:b.typeID,property:b.property||null,reason:'Original Animator has no object at this relative CRC; Unity ignores absent binding'});continue;}
     assert.equal(hits.length,1,'Ambiguous animated original sibling path '+effect+' '+b.path);const n=hits[0];if(!animatedNodeIDs.has(n.id))continue;
     const property=b.property;if(!property||![1,4,23].includes(b.typeID)){ignored.push({crc:b.path,type:b.typeID,node:n.id,property:property||null,reason:'Not an ordinary renderer/ancestor channel; preserved source raw'});continue;}
     bindings.push({node:n.id,path:n.path,type:b.typeID,property,channels:b.channels});
    }
    if(bindings.length){animations.push({source:{key,...original(c)},animatorNode:a.pathID,animatorPath:prefix,stopTime:c.decoded.stopTime,startTime:c.decoded.startTime,loop:c.decoded.loop,speed:state.m_Speed,bindings,ignored});span=Math.max(span,c.decoded.stopTime);}
   }
  }
  for(const r of renderers){const m=materials[r.material];if(m.validKeywords.includes('_HGCUSTOMVERTEXSTREAM_ON'))inferred.push({hero,effect,renderer:r.source,material:r.material,mesh:r.mesh,policy:'unity-previous-valid',componentPolicy:'d3d-zero-w-one',inferenceSource:'https://discussions.unity.com/t/trying-to-understand-relationship-between-uv-sets-and-texcoords/944754'});}
  const uvDrivers=[],rotations=[];for(const driver of p.drivers){const raw=driver.raw;if(!raw.m_Enabled)continue;const sourceNode=p.nodes.find(n=>n.gameObjectPathID===raw.m_GameObject.m_PathID);assert(sourceNode);const node=sourceNode.transformPathID;if(!renderers.some(r=>r.node===node))continue;
   if(driver.script?.raw.m_ClassName==='FxUVRotation'){assert.equal(driver.script.rawObjectSHA256,'e9fda5c045aa48a3fd866f2bb861af8a43e1a6b19c35775fcfc2656d723d4eb1');rotations.push({node,source:original(driver),property:raw._propertyName,angles:[raw._rotateTex1?raw.angle1:0,raw._rotateTex2?raw._angle2:0,raw._rotateTex3?raw._angle3:0,raw._rotateTex4?raw._angle4:0]});continue;}
   if(raw.xspeed===undefined)continue;const advanced=driver.script.raw.m_ClassName==='FxUVTweenerAdvance';assert.equal(driver.script.raw.m_Namespace,'Torappu.Fx');assert.equal(driver.script.rawObjectSHA256,advanced?'56232af3c97d0a973b66906f024d71469adff28ef29d71c234b21879f747778a':'e51adde0753ed2c6b8bf6189d2f4c78230380c8de2327011abe833dbf3595a8f');assert.equal(raw.keepInitOffset,1);if(advanced){assert.equal(raw.tweenRepeat,1);assert.equal(raw.tweenAnmTime,1);assert.equal(raw.extraMapSettings.length,0);}for(const r of renderers.filter(r=>r.node===node)){const m=materials[r.material];if(raw.protectMainUV&&m.texenv._MainTex){const t=settings[m.texenv._MainTex];assert.equal(t.wrapU,0);assert.equal(t.wrapV,0);}if(raw.protectSecondUV&&m.texenv[raw.secondMapName]){const t=settings[m.texenv[raw.secondMapName]];assert.equal(t.wrapU,0);assert.equal(t.wrapV,0);}}
   uvDrivers.push({node,source:original(driver),script:original(driver.script),advanced,tweenRepeat:raw.tweenRepeat,tweenAnmTime:raw.tweenAnmTime,keepInitOffset:raw.keepInitOffset,xspeed:raw.xspeed,yspeed:raw.yspeed,useSecondMap:raw.useSecondMap,secondMapName:raw.secondMapName,secondXSpeed:raw.secondXSpeed,secondYSpeed:raw.secondYSpeed,protectMainUV:raw.protectMainUV,protectSecondUV:raw.protectSecondUV});}
  effects[hero+'|'+effect.toLowerCase()]={hero,effect,nodes,renderers,animations,uvDrivers,rotations,span,source:p.root};
 }
}
// Runtime keeps native geometry and semantic source metadata; redundant editor
// trees and decoded mesh copies remain in the retained source documents.
const meshTexcoords={};for(const row of inferred){const m=meshes[row.mesh];meshTexcoords[row.mesh]={source:original(m.source),channels:Array.from({length:8},(_,i)=>{const values=i?m.geometry['uv'+i]:m.geometry.uv,dimension=m.source.channels[4+i]?.dimension||0;if(!dimension){assert(!values?.length);return null;}assert(values?.length===m.geometry.v.length);assert(values.every(v=>v.length===dimension));return{dimension,values};}),absentPolicy:'unity-previous-valid',componentPolicy:'d3d-zero-w-one',inferred:true};}
const legacyRoutes=read('live-ordinary-routes.json'),supersededPaths=[];for(const route of legacyRoutes.rows){const match=Object.values(effects).filter(e=>e.hero===route.hero).flatMap(e=>e.renderers.filter(r=>route.path===e.effect+'/'+r.path&&route.name==='authored-mesh:'+r.name&&route.shader===materials[r.material].shader).map(r=>({effect:e.effect,renderer:r.source})));assert(match.length<=1);if(match.length===1)supersededPaths.push(route.path);}
const runtime={schemaVersion:194,sources,effects,meshes:Object.fromEntries(Object.entries(meshes).map(([k,m])=>[k,m.geometry])),meshTexcoords,materials:Object.fromEntries(Object.entries(materials).map(([k,m])=>[k,{name:m.name,source:m.source,shader:m.shader,shaderSource:m.shaderSource,state:m.state,shaderState:m.shaderState,mflt:m.mflt,mcol:m.mcol,texenv:m.texenv,texenv_st:m.texenv_st,validKeywords:m.validKeywords}])),tex,textureSettings:settings,assets:[...assets.values()],pending,inferred,supersededPaths};
const out=path.join(HERE,'runtime-data.json');fs.writeFileSync(out,JSON.stringify(runtime));fs.writeFileSync(path.join(HERE,'source-proof.json'),JSON.stringify({sources,meshes:Object.fromEntries(Object.entries(meshes).map(([k,m])=>[k,m.source])),pending,counts:{effects:Object.keys(effects).length,renderers:Object.values(effects).reduce((n,e)=>n+e.renderers.length,0),meshCount:Object.keys(meshes).length,materialCount:Object.keys(materials).length,textures:assets.size},runtimeSHA256:sha(fs.readFileSync(out))},null,2));
console.log(JSON.stringify({out,bytes:fs.statSync(out).size,sha256:sha(fs.readFileSync(out)),effects:Object.keys(effects).length,renderers:Object.values(effects).reduce((n,e)=>n+e.renderers.length,0),pending:pending.length,animations:Object.values(effects).reduce((n,e)=>n+e.animations.length,0),bindings:Object.values(effects).reduce((n,e)=>n+e.animations.reduce((n,a)=>n+a.bindings.length,0),0)}));
module.exports={crc32};
