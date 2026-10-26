// Read-only source keys select actual renderer materials and particle modules.
// This owner changes no combat values, map, hit timing or world coordinates.
const rangedOwners194=new Set(RANGED_NATIVE194.heroes),rangedSystems194=new Set(),rangedGroups194=new Set(),rangedStats194={bound:0,unbound:[],materials:0,preservedNative:0,unsupportedShaders:[],summerGroups:0,meshColorProvided:0,meshColorAbsent:0,meshColorMisses:[]};
Object.assign(ORIGINAL_FX10.tex,RANGED_NATIVE194.tex);Object.assign(ORIGINAL_FX10.meshes,RANGED_NATIVE194.meshes);
Object.assign(MLYNAR32.tex,RANGED_NATIVE194.tex);Object.assign(MLYNAR32.textureMeta,RANGED_NATIVE194.textureSettings);
function rangedTexture194(key){if(!key)return null;const t=nTexture10(key),s=RANGED_NATIVE194.textureSettings[key];if(t&&s&&!t.userData.ranged194Settings){t.wrapS=s.wrapU===0?THREE.RepeatWrapping:s.wrapU===2?THREE.MirroredRepeatWrapping:THREE.ClampToEdgeWrapping;t.wrapT=s.wrapV===0?THREE.RepeatWrapping:s.wrapV===2?THREE.MirroredRepeatWrapping:THREE.ClampToEdgeWrapping;t.magFilter=s.filter===0?THREE.NearestFilter:THREE.LinearFilter;t.minFilter=s.filter===0?THREE.NearestFilter:THREE.LinearFilter;t.generateMipmaps=false;t.userData.ranged194Settings=true;t.needsUpdate=true;}return t;}
const rangedMaterials194=createRangedMaterials194({db:RANGED_NATIVE194,texture:rangedTexture194});
const rangedScene194=createRangedScene194({db:RANGED_NATIVE194,materials:rangedMaterials194,foreground:()=>window.__NATIVE_FOREGROUND193,unit:()=>null,log:()=>{}});
const rangedWarm194=new Map();let rangedEpoch194=0,rangedClearing194=false;
function rangedReady194(hero){return(RANGED_NATIVE194.textureKeysByHero[hero]||[]).every(key=>{const t=NATIVE10.textures.get(key);return t?.image?.width>0&&!t.userData.resourceError177;});}
function rangedPreload194(hero){if(!rangedOwners194.has(hero)||rangedReady194(hero))return Promise.resolve();if(rangedWarm194.has(hero))return rangedWarm194.get(hero);const promise=Promise.all((RANGED_NATIVE194.textureKeysByHero[hero]||[]).map(key=>new Promise((resolve,reject)=>{const t=rangedTexture194(key),until=performance.now()+30000;function poll(){if(t?.image?.width>0)return resolve();if(t?.userData.resourceError177||performance.now()>until)return reject(Error('Original ranged texture unavailable '+key));setTimeout(poll,20);}poll();}))).finally(()=>rangedWarm194.delete(hero));rangedWarm194.set(hero,promise);return promise;}
const rangedMaterialShaders194=new Set(['Torappu/Particles/Additive','Torappu/Particles/AlphaBlend','Torappu/Particles/Dissolve/Dissolve Add','Torappu/Particles/Dissolve/Dissolve AB','Torappu/Particles/Dissolve/Dissolve Add (VertexColor Major)','Torappu/Particles/Dissolve/Dissolve AB (VertexColor Major)','Torappu/Particles/Dissolve/Dissolve Add UVTween','Torappu/Particles/Dissolve/Dissolve AB UVTween','Torappu/Particles/Disturb/Disturb Anchor','Torappu/Particles/Disturb/Disturb Origin']);
function rangedSourceKey194(hero,r){return[hero,r.effect||'',r.name,r.path||'',r.tex].join('|');}
function rangedDifference194(a,b){let d=0;function walk(a,b){if(typeof a==='number'&&typeof b==='number'){d+=Math.abs(a-b);return;}if(Array.isArray(a)&&Array.isArray(b)){if(a.length!==b.length){d+=1000;return;}for(let i=0;i<a.length;i++)walk(a[i],b[i]);return;}if(a&&b&&typeof a==='object'&&typeof b==='object'){for(const k of Object.keys(a))walk(a[k],b[k]);return;}if(a!==b)d+=1000;}for(const k of['transformChain','life','startColor','color','speed','size'])walk(a[k],b[k]);return d;}
function rangedBinding194(c,r){
 if(r.rangedSummer194)return{kind:'particle',nativeParticle:{cab:r.native.cab,pathID:r.native.particlePathID,rawObjectSHA256:r.native.rawObjectSHA256},nativeMaterialKeys194:[r.material],nativeNoise194:r.nativeNoise194,nativeTrail194:r.nativeTrail194,nativeEmission194:r.nativeEmission194,sim:r.sim};
 const key=rangedSourceKey194(c.hero,r),primary=RANGED_NATIVE194.bindings[key];if(primary?.length)return primary.slice().sort((a,b)=>rangedDifference194(a,r)-rangedDifference194(b,r))[0];
 // Later rich source packs retain the full original hierarchy path. Resolve
 // only that exact native path, effect, name and texture; never a fuzzy name.
 const index=RANGED_NATIVE194.nativePathIndex[key];if(!index?.length)return null;
 const candidates=index.map(i=>RANGED_NATIVE194.bindings[i.key][i.index]),distance=b=>Math.min(rangedDifference194({...b,transformChain:b.nativeTransformChain},r),rangedDifference194({...b,transformChain:b.nativeTransformChain.slice(1)},r)),ranked=candidates.map(b=>({b,d:distance(b)})).sort((a,b)=>a.d-b.d);
 if(ranked[0].d>.001)return null;return ranked[0].b;
}

function rangedMeshColors194(source,r,geo){
 if(source.kind!=='particle'||r.renderMode!==4)return null;
 const key=source.nativeParticle.cab+':'+source.nativeParticle.pathID,entry=RANGED_NATIVE194.meshColors[key];
 if(!entry){if(source.hero!=='wang'&&rangedStats194.meshColorMisses.length<40&&!rangedStats194.meshColorMisses.includes(key))rangedStats194.meshColorMisses.push(key);return null;}
 if(!entry.matched||entry.vertexCount!==geo.attributes.position.count)throw Error('Original ordered mesh COLOR contract mismatch '+key);
 return entry;
}
const rangedSystemBase194=nNewSystem10;
nNewSystem10=function(r,g,c,loop){
 if(!rangedOwners194.has(c?.hero))return rangedSystemBase194(r,g,c,loop);
 if(!rangedReady194(c.hero)){rangedPreload194(c.hero).catch(console.error);return null;}
 const source=rangedBinding194(c,r);if(!source){const key=rangedSourceKey194(c.hero,r);if(rangedStats194.unbound.length<80&&!rangedStats194.unbound.includes(key))rangedStats194.unbound.push(key);return rangedSystemBase194(r,g,c,loop);}
 const materialKey=source.nativeMaterialKeys194[0],material=RANGED_NATIVE194.materials[materialKey];
 const next={...rangedProjectilePlacement194(r,g,c,source),nativeNoise194:source.nativeNoise194,nativeTrail194:source.nativeTrail194,nativeEmission194:source.nativeEmission194,sim:source.sim,nativeMaterial194:materialKey};
 if(source.kind==='particle'&&source.nativeEmission194?.rateOverTime?.state===0)next.rate=source.nativeEmission194.rateOverTime.max;
 const s=rangedSystemBase194(next,g,c,loop);if(!s)return s;const meshColors=rangedMeshColors194(source,r,s.geo);s.ranged194={source,material:materialKey,props:null,meshVertexColors:meshColors?.colors||null,meshColorSource:meshColors?{mesh:meshColors.mesh,renderer:meshColors.renderer,originalHasColor:!!meshColors.colors}:null};if(meshColors?.colors)rangedStats194.meshColorProvided++;else if(meshColors)rangedStats194.meshColorAbsent++;rangedSystems194.add(s);rangedStats194.bound++;
 const nativeAlready=!!r.shader32||!!r.nativeWang189||!!r.nativeMesh171||!!r.originalStaticMesh;
 if(material&&!nativeAlready&&rangedMaterialShaders194.has(material.shader)){
  const old=s.mat,mat=rangedMaterials194.make(materialKey,true,[s.cols,s.rows]),meshData=ORIGINAL_FX10.meshes[s.r.mesh],count=s.geo.attributes.position.count,colors=meshColors?meshColors.colors:(meshData?.color||meshData?.colors);
  s.geo.setAttribute('nativeColorM194',new THREE.Float32BufferAttribute((colors?.length===count?colors:Array.from({length:count},()=>[1,1,1,1])).flat(),4));
  mat.uniforms.map10={value:rangedTexture194(material.texenv._MainTex)};mat.uniforms.rgbAlpha13={value:0};s.mat=mat;s.mesh.material=mat;s.color=[1,1,1,1];s.ranged194.props=rangedMaterials194.properties(materialKey);old.dispose();rangedStats194.materials++;
 }else if(nativeAlready)rangedStats194.preservedNative++;else if(material&&!rangedStats194.unsupportedShaders.includes(material.shader))rangedStats194.unsupportedShaders.push(material.shader);
 if(material){const b=material.shaderState,map={0:THREE.ZeroFactor,1:THREE.OneFactor,2:THREE.DstColorFactor,3:THREE.SrcColorFactor,4:THREE.OneMinusDstColorFactor,5:THREE.SrcAlphaFactor,6:THREE.OneMinusSrcColorFactor,7:THREE.DstAlphaFactor,8:THREE.OneMinusDstAlphaFactor,9:THREE.SrcAlphaSaturateFactor,10:THREE.OneMinusSrcAlphaFactor};if(map[b.srcBlend]!==undefined&&map[b.dstBlend]!==undefined){s.mat.blending=THREE.CustomBlending;s.mat.blendSrc=map[b.srcBlend];s.mat.blendDst=map[b.dstBlend];if(map[b.srcBlendAlpha]===undefined||map[b.dstBlendAlpha]===undefined)throw Error('Original ranged alpha blend missing');s.mat.blendSrcAlpha=map[b.srcBlendAlpha];s.mat.blendDstAlpha=map[b.dstBlendAlpha];nativeCanvasAlpha194(s.mat,b);s.mat.needsUpdate=true;}}
 if(source.kind==='particle')window.__NATIVE_PARTICLE194?.adopt(s,{hero:c.hero,sourceKey:source.nativeParticle?.cab+':'+source.nativeParticle?.pathID,simulation:{mode:'native',speed:source.sim},emission:true,noise:true});
 return s;
};
// Preserve the selected summer rig. Every phase uses that exact skin's native
// replacement, including its original water materials instead of base fire.
const summerEffect194=n=>RANGED_NATIVE194.eyjaEffects[n]||[],summerPhases194=(cast,loop,hit,end)=>({phases:{cast:summerEffect194(cast),loop:summerEffect194(loop),hit:summerEffect194(hit),end:summerEffect194(end)}});
ORIGINAL_FX10.data.eyja=[
 summerPhases194('amgoat_attack_01_start_summer#5',null,'amgoat_attack_01_hit_summer#5'),
 summerPhases194('amgoat_skill_02_range_summer#5',null,'amgoat_skill_02_hit_summer#5'),
 summerPhases194(null,'amgoat_skill_03_buff_summer#5','amgoat_skill_02_hit_summer#5','amgoat_skill_03_buff_end_summer#5'),
 summerPhases194('amgoat_attack_01_start_summer#5',null,'amgoat_attack_01_hit_summer#5')
];
// Ordinary summer meshes are authored in the same native Unity units as the
// selected SkeletonDataAsset. The historical generic 4.6 multiplier is not a
// model calibration; use the very model that production poseSkeleton draws.
function rangedCalibrate194(g,key){
 if(!RANGED_NATIVE194.eyjaRig.appliesTo.includes(key))return;
 const actorSize=g.c.ownerRef?.sizeMul??(g.c.hero===hero.key?hero.sizeMul:undefined)??HEROES[g.c.hero]?.sizeMul??1,anchor=g.ranged194.sourceAnchor?.()||g.ranged194.sourcePoint||g.point||g.c.origin||{x:0,z:0},direction=g.root.scale.x<0?-1:1;
 g.ranged194.calibration=rangedBodyApply194(g.root,g.c.hero,anchor,actorSize,direction,g.ranged194.requestedScale??g.scale);
}

function rangedReserveBody194(selected){
 const needed=selected.reduce((n,r)=>n+Math.min(36,r.maxP,Math.ceil((r.rate||0)*Math.max(.1,r.life?.max||1))+(r.bursts||[]).reduce((n,b)=>n+b.n,0)||2),0);
 // Keep the existing crowd-pressure policy: reserve later actors' space and
 // retain at least three identifying layers in any existing effect group.
 while(NATIVE10.systems.length+selected.length>NATIVE10.maxSystems||NATIVE10.systems.reduce((n,s)=>n+s.cap,0)+needed>NATIVE10.maxParticles){
  const donor=NATIVE10.groups.filter(g=>g.systems.length>3).sort((a,b)=>b.systems.length-a.systems.length)[0];if(!donor)break;
  const sys=donor.systems.at(-1),i=NATIVE10.systems.indexOf(sys);nDispose10(sys);if(i>=0)NATIVE10.systems.splice(i,1);
 }
}
const rangedPlayBase194=nPlay10;
nPlay10=function(c,phase,p,anchor,override,scale=1){
 if(rangedOwners194.has(c?.hero)&&!rangedReady194(c.hero)){rangedPreload194(c.hero).catch(console.error);return null;}
 const list=c?.hero==='eyja'?(override||ORIGINAL_FX10.data.eyja[c.slot<0?3:c.slot]?.phases[phase]):null,key=list?.find(r=>r.rangedSummer194)?.effect,nativeBody=!!key&&RANGED_NATIVE194.eyjaRig.appliesTo.includes(key);
 const selected=nativeBody?list.map(r=>({...r,maxP:Math.min(r.maxP||36,Math.max(2,Math.floor((phase==='loop'?90:144)/list.length)))})):null;
 if(nativeBody)rangedReserveBody194(selected);
 const g=nativeBody?playMlynarBase24(c,phase,p,anchor,selected,scale):rangedPlayBase194(c,phase,p,anchor,override,scale);
 if(!g||c?.hero!=='eyja'||!key||!RANGED_NATIVE194.nodes[key])return g;
 g.ranged194={key,born:NATIVE10.clock,requestedScale:scale,sourceAnchor:anchor,sourcePoint:{x:p.x,z:p.z},sourceLayers:list.length,builtLayers:g.systems.length};rangedGroups194.add(g);rangedCalibrate194(g,key);rangedScene194.attach(g,key);rangedScene194.animate(g,0);rangedStats194.summerGroups++;return g;
};
const rangedTickBase194=nTick10;
nTick10=function(dt){for(const[key,v]of NATIVE10.states)if(rangedOwners194.has(v.c?.hero)&&(!v.g||!NATIVE10.groups.includes(v.g))&&rangedReady194(v.c.hero)){nSignDispose10(v.signature);NATIVE10.states.delete(key);}for(const s of rangedSystems194)if(s.ranged194.props)rangedMaterials194.bind(s.mat,s.ranged194.material,s.ranged194.props,NATIVE10.clock+dt);for(const g of rangedGroups194){rangedCalibrate194(g,g.ranged194.key);rangedScene194.animate(g,NATIVE10.clock+dt-g.ranged194.born);}const result=rangedTickBase194(dt);for(const s of [...rangedSystems194])if(!NATIVE10.systems.includes(s))rangedSystems194.delete(s);for(const g of [...rangedGroups194])if(!NATIVE10.groups.includes(g)){rangedScene194.release(g);rangedGroups194.delete(g);}else rangedCalibrate194(g,g.ranged194.key);return result;};
const rangedStopBase194=nStop10;
nStop10=function(g){const r=g?.ranged194;if(r&&!g.stop&&!r.ending194&&!rangedClearing194&&r.key==='amgoat_skill_03_buff_summer#5'&&nAllowed10(g.c)){r.ending194=true;const p=r.sourceAnchor?.()||r.sourcePoint;nPlay10(g.c,'end',p,r.sourceAnchor,undefined,r.requestedScale);}return rangedStopBase194.apply(this,arguments);};

const rangedClearBase194=nClear10;
nClear10=function(){rangedClearing194=true;try{rangedEpoch194++;rangedScene194.clear();rangedGroups194.clear();rangedSystems194.clear();const result=rangedClearBase194.apply(this,arguments);rangedMaterials194.clear();return result;}finally{rangedClearing194=false;}};
const rangedLoadBase194=loadModels23;loadModels23=async function(){const out=await rangedLoadBase194.apply(this,arguments);if(MOBILE_BOOT177)await rangedPreload194(MOBILE177.current);else await Promise.all(RANGED_NATIVE194.heroes.map(rangedPreload194));return out;};
const rangedMobileBase194=mobileLegacyHero177;mobileLegacyHero177=async function(h){const out=await rangedMobileBase194.apply(this,arguments);await rangedPreload194(h);return out;};
const rangedSelectBase194=selectHero;selectHero=function(h){rangedPreload194(h).catch(console.error);return rangedSelectBase194.apply(this,arguments);};
const rangedPrepareBase194=mobilePrepareSnapshot177;mobilePrepareSnapshot177=async function(snap){const out=await rangedPrepareBase194.apply(this,arguments);await Promise.all([...new Set((snap?.units||[]).filter(u=>u.kind==='hero').map(u=>u.hero))].map(rangedPreload194));return out;};
const rangedStartBase194=startLocal23;startLocal23=async function(){const out=await rangedStartBase194.apply(this,arguments);await Promise.all([...new Set((local23?.players||[]).map(u=>u.hero))].map(rangedPreload194));return out;};
window.__RANGED_VFX194={state:()=>({...rangedStats194,projectilePlacement:rangedProjectilePlacementStats194,activeSystems:rangedSystems194.size,activeGroups:rangedGroups194.size,materials:rangedMaterials194.state(),scene:rangedScene194.state(),visualAccepted:false}),source:()=>({heroes:RANGED_NATIVE194.heroes,eyjaSkin:'char_180_amgoat_summer#5',bodyUnchanged:true,review:RANGED_NATIVE194.sourceReview})};
