'use strict';
// Original ordinary meshes only. CRC targets were resolved during extraction
// for each Animator instance using Transform ancestry, not unique path names.
const fs=require('node:fs'),path=require('node:path'),assert=require('node:assert/strict'),crypto=require('node:crypto');
const HERE=__dirname,ROOT=path.resolve(HERE,'../../../..'),sha=b=>crypto.createHash('sha256').update(b).digest('hex');
function compile(){
 const sources={},effects={},meshes={},materials={},tex={},textureSettings={},assets=new Map(),ignored=[],pending=[],frameSources=new Map();
 for(const hero of ['saria','swire2','dionysus','hsguma','silence2','cqbw']){
  const file=hero==='cqbw'?'../cqbw/source.json':hero+'-ordinary-source.json',bytes=fs.readFileSync(path.join(HERE,file)),d=JSON.parse(bytes);assert.equal(d.hero,hero);sources[hero]={file,sha256:sha(bytes),exporter:d.provenance.exporterSHA256};
  for(const [effect,p]of Object.entries(d.prefabs)){
   const nodes=p.nodes.map(n=>({id:n.transformPathID,parent:n.parentTransformPathID,path:n.path,name:n.name,trs:{p:n.trs.p,r:n.trs.r,s:n.trs.s},active:n.activeSelf,source:{cab:n.cab,pathID:n.pathID,rawObjectSHA256:n.rawObjectSHA256}})),byID=new Map(nodes.map(n=>[n.id,n]));assert.equal(byID.size,nodes.length);assert.equal(nodes.filter(n=>!byID.has(n.parent)).length,1);
   const allRenderers=p.renderers.map(r=>{assert.equal(r.materials.length,1);return{id:r.rendererProvenance.pathID,node:r.transformPathID,path:r.path,name:r.name,material:r.materials[0],mesh:r.mesh,enabled:r.rendererEnabled,sorting:r.rawRenderer.m_SortingOrder||0,source:r.rendererProvenance,rendererType:r.rendererType,...(r.skin?{skin:r.skin}:{} )};}),gridNames=new Set(effect==='phatm2_skill_03_range_01'?['ground_black_line (1)','wall_black_line','wall_line_stay','wall_line_01','wall_01','outline_ab_01','bg_points_02','bg_01']:[]),excludedNativeGrid=allRenderers.filter(r=>gridNames.has(r.name)).map(r=>({name:r.name,node:r.node,path:r.path,source:r.source,reason:'Arknights stepped grid-range contour/background is not the authoritative circular MOBA field; retained unchanged in original source archive'})),renderers=allRenderers.filter(r=>!gridNames.has(r.name)),ancestors=new Set(renderers.map(r=>r.node));assert.equal(excludedNativeGrid.length,gridNames.size);for(const r of renderers){let n=byID.get(r.node);while(n){ancestors.add(n.id);n=byID.get(n.parent);}}
   if(effect==='phatm2_skill_03_range_01'||effect==='demkni_skill_03_range'){const name=hero==='saria'?'fanweiquan_03':'ground_black_line (1)',r=allRenderers.find(r=>r.name===name);assert(r);frameSources.set(hero+'|'+effect,{r,geometry:d.meshes[r.mesh]});}
   const animations=[],endAnimations=[];let span=0;
   for(const a of p.animators){
    if(!a.raw.m_Enabled)continue;const controller=d.controllers[a.controller];assert(controller);const machines=controller.raw.m_Controller.m_StateMachineArray;assert.equal(machines.length,1);const machine=machines[0].data,states=machine.m_StateConstantArray;assert.equal(machine.m_DefaultState,0);assert([1,2].includes(states.length));
    if(states.length===2){assert.equal(effect,'phatm2_skill_03_range_01');const transition=states[0].data.m_TransitionConstantArray;assert.equal(transition.length,1);assert.equal(transition[0].data.m_DestinationState,1);assert.equal(transition[0].data.m_HasExitTime,false);assert.equal(transition[0].data.m_TransitionDuration,0);const cond=transition[0].data.m_ConditionConstantArray;assert.equal(cond.length,1);assert.equal(cond[0].data.m_EventID,8918262);assert.equal(cond[0].data.m_EventThreshold,1);assert(controller.raw.m_TOS.some(x=>x[0]===8918262&&x[1]==='OnEnd'));}
    for(let si=0;si<states.length;si++){
     const state=states[si].data;assert.equal(state.m_Speed,1);assert.equal(state.m_BlendTreeConstantArray.length,1);const bn=state.m_BlendTreeConstantArray[0].data.m_NodeArray;assert.equal(bn.length,1);assert.equal(bn[0].data.m_ChildIndices.length,0);const clipIndex=bn[0].data.m_ClipID,key=a.clips[clipIndex],c=d.animationClips[key];assert(c);const ai=c.animatorInstances.filter(x=>x.prefab===effect&&x.scopeTransformPathID===a.transformPathID&&x.animator===a.cab+':'+a.pathID);assert.equal(ai.length,1,'One actual Animator instance per clip');assert.equal(ai[0].bindings.length,c.decoded.bindings.length);
     const bindings=[],skipped=[];for(let bi=0;bi<c.decoded.bindings.length;bi++){
      const b=c.decoded.bindings[bi],target=ai[0].bindings[bi];assert.equal(target.bindingIndex,bi);assert.equal(target.pathCRC32,b.path);assert.equal(target.classID,b.typeID);
      if(![1,4,23,137].includes(b.typeID)){skipped.push({index:bi,type:b.typeID,reason:'Source particle/non-ordinary channel is owned by its existing renderer',rawTarget:target});continue;}
      // These two original W prefabs share a controller with a larger prefab.
      // Unity has no target for the absent paths. Retain the exact binding as
      // ignored evidence instead of assigning it to a similarly named node.
      if(hero==='cqbw'&&['cqbw_skill_02_hit_01','cqbw_skill_02_buff'].includes(effect)&&target.status==='absent-in-this-Animator-subtree'){
       assert.equal(target.rawCandidates.length,0);assert.equal(target.targets.length,0);skipped.push({index:bi,type:b.typeID,reason:'Original shared Animator path absent in this prefab',rawTarget:target});continue;
      }
      assert.equal(target.status,'unique','Ambiguous original ordinary Animator binding '+hero+' '+effect+' '+bi);const n=byID.get(target.targetTransformPathID);assert(n);assert.equal(n.path,target.pathString);if(!ancestors.has(n.id))continue;assert(b.property,'Original ordinary property must be decoded');bindings.push({node:n.id,path:n.path,type:b.typeID===137?23:b.typeID,sourceClassID:b.typeID,property:b.property,channels:b.channels});
     }
     const row={source:{key,cab:c.cab,pathID:c.pathID,rawObjectSHA256:c.rawObjectSHA256},animatorNode:a.pathID,animatorPath:a.path,stopTime:c.decoded.stopTime,startTime:c.decoded.startTime,loop:c.decoded.loop,speed:state.m_Speed,bindings,ignored:skipped};if(si===0){animations.push(row);span=Math.max(span,c.decoded.stopTime);}else endAnimations.push(row);
    }
   }
   for(const a of p.legacyAnimations||[]){if(!a.raw.m_Enabled||!a.raw.m_PlayAutomatically)continue;assert.equal(a.clips.length,1);assert.equal(a.clips[0],a.defaultClip);const c=d.animationClips[a.defaultClip];assert(c.decoded.legacy);assert.equal(c.decoded.wrapMode,2);const instances=c.legacyInstances.filter(i=>i.prefab===effect&&i.animation===a.cab+':'+a.pathID&&i.scopeTransformPathID===a.transformPathID);assert.equal(instances.length,1);for(const b of instances[0].bindings){assert(byID.has(b.node));assert.equal(byID.get(b.node).path,b.path);assert.equal(b.type,4);assert(b.channels.every(ch=>ch.kind==='legacy-hermite'&&ch.keys.every(k=>k.weightedMode===0)));}animations.push({source:{key:a.defaultClip,cab:c.cab,pathID:c.pathID,rawObjectSHA256:c.rawObjectSHA256},animatorNode:a.transformPathID,animatorPath:a.path,stopTime:c.decoded.stopTime,startTime:0,loop:true,speed:1,legacy:true,bindings:instances[0].bindings.map(({raw,...b})=>b),ignored:[]});span=Math.max(span,c.decoded.stopTime);}
   const uvDrivers=[];for(const driver of p.drivers){const raw=driver.raw;if(!raw.m_Enabled||raw.xspeed===undefined)continue;const node=p.nodes.find(n=>n.gameObjectPathID===raw.m_GameObject.m_PathID);assert(node);if(!renderers.some(r=>r.node===node.transformPathID))continue;const advanced=driver.script.raw.m_ClassName==='FxUVTweenerAdvance';assert.equal(driver.script.raw.m_Namespace,'Torappu.Fx');assert.equal(driver.script.raw.m_ClassName,advanced?'FxUVTweenerAdvance':'FxUVTweener');assert.equal(driver.script.rawObjectSHA256,advanced?'56232af3c97d0a973b66906f024d71469adff28ef29d71c234b21879f747778a':'e51adde0753ed2c6b8bf6189d2f4c78230380c8de2327011abe833dbf3595a8f');if(advanced){assert.equal(raw.tweenRepeat,1);assert.equal(raw.tweenAnmTime,1);assert.equal(raw.extraMapSettings.length,0);assert.equal(raw.keepInitOffset,1);}else{assert.equal(hero,'hsguma');assert.equal(node.name,'Plane001');assert.equal(raw.keepInitOffset,0);assert.equal(raw.useSharedMaterial,1);}
    for(const r of renderers.filter(r=>r.node===node.transformPathID)){const m=d.materials[r.material];if(raw.protectMainUV&&m.texenv._MainTex){assert.equal(d.textureSettings[m.texenv._MainTex].wrapU,0);assert.equal(d.textureSettings[m.texenv._MainTex].wrapV,0);}if(raw.protectSecondUV&&m.texenv[raw.secondMapName]){assert.equal(d.textureSettings[m.texenv[raw.secondMapName]].wrapU,0);assert.equal(d.textureSettings[m.texenv[raw.secondMapName]].wrapV,0);}}
    uvDrivers.push({node:node.transformPathID,source:{cab:driver.cab,pathID:driver.pathID,rawObjectSHA256:driver.rawObjectSHA256},script:{cab:driver.script.cab,pathID:driver.script.pathID,rawObjectSHA256:driver.script.rawObjectSHA256},advanced,tweenRepeat:raw.tweenRepeat,tweenAnmTime:raw.tweenAnmTime,keepInitOffset:raw.keepInitOffset,xspeed:raw.xspeed,yspeed:raw.yspeed,useSecondMap:raw.useSecondMap,secondMapName:raw.secondMapName,secondXSpeed:raw.secondXSpeed,secondYSpeed:raw.secondYSpeed,protectMainUV:raw.protectMainUV,protectSecondUV:raw.protectSecondUV});}
   for(const r of renderers){
    const raw=d.meshes[r.mesh],mp=d.meshProvenance[r.mesh],mb=fs.readFileSync(path.join(HERE,mp.file));assert.equal(sha(mb),mp.decodedSHA256);assert.deepEqual(JSON.parse(mb),raw);assert.equal(raw.v.length,raw.uv.length);if(raw.color)assert.equal(raw.color.length,raw.v.length);assert(raw.tri.every(i=>i>=0&&i<raw.v.length));if(meshes[r.mesh])assert.deepEqual(meshes[r.mesh],raw);else meshes[r.mesh]=raw;
    const m=d.materials[r.material],material={name:m.name,source:{cab:m.cab,pathID:m.pathID,rawObjectSHA256:m.rawObjectSHA256},shader:m.shader,shaderSource:m.shaderProvenance,state:m.shaderState,shaderState:m.shaderState,mflt:m.mflt,mcol:m.mcol,texenv:m.texenv,texenv_st:m.texenv_st,validKeywords:m.validKeywords};assert(!m.validKeywords.includes('_HGCUSTOMVERTEXSTREAM_ON'),'Selected original ordinary source is macro-OFF, never substitute PS custom streams');if(materials[r.material])assert.deepEqual(materials[r.material],material);else materials[r.material]=material;
    for(const k of Object.values(m.texenv).filter(Boolean)){tex[k]=d.tex[k];textureSettings[k]=d.textureSettings[k];const a=d.assets.find(x=>x.key===k);assert(a);const file=path.join(HERE,a.path);assert.equal(sha(fs.readFileSync(file)),a.sha256);const prior=assets.get(a.file);if(prior)assert.equal(prior.sha256,a.sha256);else assets.set(a.file,{...a,source:file,mime:'image/png'});}
   }
   effects[hero+'|'+effect]={hero,effect,nodes,renderers,animations,endAnimations,uvDrivers,span,source:p.root,sourceRendererCount:allRenderers.length,excludedNativeGrid};
  }
 }
 // Both range prefabs are animated world-space surfaces, not a static UI
 // frame. Native XY is the ground plane, native negative Z is elevation.
 const THREE=require(path.join(ROOT,'game/assets/72c8a8302444fb39cb8e04be1f556b2fdca798e606a99b4b37c8cfe3e3ee3272.js'));
 for(const key of ['saria|demkni_skill_03_range','dionysus|phatm2_skill_03_range_01']){
  const e=effects[key],nodeByID=new Map(e.nodes.map(n=>[n.id,n])),matrices=new Map();function matrix(id){if(matrices.has(id))return matrices.get(id);const n=nodeByID.get(id),local=new THREE.Matrix4().compose(new THREE.Vector3(...n.trs.p),new THREE.Quaternion(...n.trs.r),new THREE.Vector3(...n.trs.s)),m=nodeByID.has(n.parent)?matrix(n.parent).clone().multiply(local):local;matrices.set(id,m);return m;}
  const {r,geometry}=frameSources.get(key);const box=new THREE.Box3();for(const v of geometry.v)box.expandByPoint(new THREE.Vector3(...v).applyMatrix4(matrix(r.node)));const size=box.getSize(new THREE.Vector3()),center=box.getCenter(new THREE.Vector3());assert(size.x>1&&size.y>1);e.worldFrame={reference:r.name,center:center.toArray(),diameter:Math.max(size.x,size.y),plane:'native-XY',heightSign:-1,groundY:.18,fitAuthoritativeField:e.hero==='dionysus',mobaRuleBoundary:true,boundaryDisclosure:'Independent hollow MOBA rule circle; not an original Arknights grid-range asset',...(e.hero==='saria'?{nativeReach:16,radiusSource:'Current Match calcium healing/debuff loop uses reach(16); same client reach scale'}:{})};
 }
 // Nearl's six complete original prefabs share this one owner/lifecycle.
 // Keep the independent native compiler's output exact; never layer a second
 // adapter over the same groups or substitute short-lived particle proxies.
 const nearl=require('../nearl2/compile.cjs').compile();
 for(const name of ['effects','meshes','materials','tex','textureSettings']){
  const target={effects,meshes,materials,tex,textureSettings}[name];
  for(const[k,v]of Object.entries(nearl.db[name])){if(Object.hasOwn(target,k))assert.deepEqual(target[k],v);else target[k]=v;}
 }
 sources.nearl2={...nearl.db.source,file:'../nearl2/mesh-renderers-source.json'};
 assert.equal(nearl.db.pending.length,0);
 for(const a of nearl.assets){const previous=assets.get(a.file);if(previous)assert.equal(previous.sha256,a.sha256);else assets.set(a.file,a);}
 const remaining=require('../remaining/compile.cjs').compile();
 for(const name of ['effects','meshes','materials','tex','textureSettings']){
  const target={effects,meshes,materials,tex,textureSettings}[name];
  for(const[k,v]of Object.entries(remaining.db[name])){if(Object.hasOwn(target,k))assert.deepEqual(target[k],v);else target[k]=v;}
 }
 sources.remaining=remaining.db.sources;assert.equal(remaining.db.pending.length,0);
 for(const a of remaining.assets){const previous=assets.get(a.file);if(previous)assert.equal(previous.sha256,a.sha256);else assets.set(a.file,a);}
 // Local source paths belong to the installer's read/verify contract only.
 // Serializing them into the runtime makes an identical checkout elsewhere
 // fail its strict installed-author comparison on both Windows and Linux CI.
 const runtimeAssets=[...assets.values()].map(({source,...stable})=>stable);
 const db={schemaVersion:194,sources,effects,meshes,materials,tex,textureSettings,assets:runtimeAssets,pending,ignored};return{db,assets:[...assets.values()]};
}
module.exports={compile};
if(require.main===module){const {db,assets}=compile();fs.writeFileSync(path.join(HERE,'runtime-data.json'),JSON.stringify(db));fs.writeFileSync(path.join(HERE,'source-proof.json'),JSON.stringify({sources:db.sources,counts:{effects:Object.keys(db.effects).length,renderers:Object.values(db.effects).reduce((n,e)=>n+e.renderers.length,0),meshes:Object.keys(db.meshes).length,materials:Object.keys(db.materials).length,textures:assets.length},runtimeSHA256:sha(Buffer.from(JSON.stringify(db))),notVisualAcceptance:true},null,2));console.log(JSON.stringify({effects:Object.keys(db.effects).length,renderers:Object.values(db.effects).reduce((n,e)=>n+e.renderers.length,0),assets:assets.length}));}
