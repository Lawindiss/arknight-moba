// Explicit registrations for three selected original rigs. Wang's later native
// specialized owner stays separate. Shared shader programs never adopt a hero
// or a material merely because its name looks similar.
const rangedCustomOwners194=new Set(RANGED_NATIVE194.customData.heroes),rangedCustomSystems194=new Set(),rangedCustomStats194={adopted:0,misses:[],pending:[],disposed:0,clears:0};
let rangedCustomFactory194=null,rangedCustomWhite194=null,rangedCustomBlack194=null;
function rangedCustomEnsure194(){
 if(rangedCustomFactory194)return rangedCustomFactory194;
 const make=(value,name)=>{const t=new THREE.DataTexture(new Uint8Array([value,value,value,255]),1,1,THREE.RGBAFormat);t.name=name;t.needsUpdate=true;return t;};
 rangedCustomWhite194=make(255,'ranged-original-shader-default-white');rangedCustomBlack194=make(0,'ranged-original-shader-default-black');
 return rangedCustomFactory194=createNativeCustomMaterials194({texture:key=>{const t=rangedTexture194(key);return t?.image?.width>0?t:null;},white:rangedCustomWhite194,black:rangedCustomBlack194});
}
function rangedCustomMaterial194(key){const m=RANGED_NATIVE194.materials[key];return{shader:m.shader,source:m.provenance||{cab:m.cab,pathID:m.pathID,rawObjectSHA256:m.rawObjectSHA256},validKeywords:m.validKeywords,state:m.shaderState,mflt:m.mflt,mcol:m.mcol,st:m.texenv_st,texenv:m.texenv};}
const rangedCustomNewBase194=nNewSystem10;
nNewSystem10=function(r,g,c,loop){
 const s=rangedCustomNewBase194.apply(this,arguments);if(!s||!rangedCustomOwners194.has(c?.hero))return s;
 const source=s.ranged194?.source;if(source?.kind!=='particle')return s;const key=source.nativeParticle.cab+':'+source.nativeParticle.pathID,row=RANGED_NATIVE194.customData.bindings[key];
 if(!row){if((RANGED_NATIVE194.materials[source.nativeMaterialKeys194[0]]?.shader||'').includes('(CustomData)')&&rangedCustomStats194.misses.length<60)rangedCustomStats194.misses.push(key);return s;}
 const factory=rangedCustomEnsure194(),ok=factory.adopt(s,{sourceKey:row.sourceKey,material:rangedCustomMaterial194(row.materialKey),shaderProof:row.shaderProof,custom:row.custom,meshVertexColors:s.ranged194?.meshVertexColors||undefined,startColor:row.startColor,colorOverLifetime:row.colorOverLifetime});
 if(ok){s.rangedCustom194={sourceKey:key,material:row.materialKey,shaderProof:row.shaderProof};rangedCustomSystems194.add(s);rangedCustomStats194.adopted++;const shader=RANGED_NATIVE194.materials[row.materialKey].shader,i=rangedStats194.unsupportedShaders.indexOf(shader);if(i>=0)rangedStats194.unsupportedShaders.splice(i,1);}else if(rangedCustomStats194.pending.length<60)rangedCustomStats194.pending.push({sourceKey:key,material:row.materialKey});
 return s;
};
const rangedCustomTickBase194=nTick10;
nTick10=function(){const out=rangedCustomTickBase194.apply(this,arguments);for(const s of [...rangedCustomSystems194]){if(!NATIVE10.systems.includes(s)||!s.mesh.parent){rangedCustomFactory194?.dispose(s);rangedCustomSystems194.delete(s);}else rangedCustomFactory194.update(s);}return out;};
const rangedCustomDisposeBase194=nDispose10;
nDispose10=function(s){if(rangedCustomSystems194.has(s)){rangedCustomFactory194?.dispose(s);rangedCustomSystems194.delete(s);rangedCustomStats194.disposed++;}return rangedCustomDisposeBase194.apply(this,arguments);};
const rangedCustomClearBase194=nClear10;
nClear10=function(){const out=rangedCustomClearBase194.apply(this,arguments);rangedCustomFactory194?.clear();rangedCustomFactory194=null;rangedCustomSystems194.clear();rangedCustomWhite194?.dispose();rangedCustomBlack194?.dispose();rangedCustomWhite194=rangedCustomBlack194=null;rangedCustomStats194.clears++;return out;};
const rangedCustomStateBase194=window.__RANGED_VFX194.state;
window.__RANGED_VFX194.state=()=>({...rangedCustomStateBase194(),customMaterials:{...rangedCustomStats194,active:rangedCustomSystems194.size,ownedDefaults:rangedCustomFactory194?2:0,factory:rangedCustomFactory194?.status()||{systems:0,diagnostics:[]}}});
