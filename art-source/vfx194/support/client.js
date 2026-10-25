// Each binding was matched to its own CAB, renderer hierarchy and decoded main
// texture pixels. Legacy _DstBlend defaults are not the Shader pass state.
const supportStats194={systems:0,blendCorrections:0,missing:0,commonRecoveryDelegations:0,unbound:[]},supportRows194=new WeakMap();
function supportSharedRecovery194(r){return typeof ASSETS147==='object'&&(ASSETS147.fx?.recovery||[]).some(row=>row.path===r.path&&row.effect===r.effect&&row.name===r.name&&row.tex===r.tex&&JSON.stringify(row.transformChain)===JSON.stringify(r.transformChain));}
function supportBinding194(r,c){const b=SUPPORT_SOURCE194.bindings[c.hero+':'+(r.path||[r.effect,r.name,r.tex].join('#'))];if(!b&&SUPPORT_SOURCE194.heroes.includes(c.hero)){if(supportSharedRecovery194(r)){supportStats194.commonRecoveryDelegations++;return null;}supportStats194.missing++;if(supportStats194.unbound.length<50)supportStats194.unbound.push({hero:c.hero,slot:c.slot,path:r.path,effect:r.effect,name:r.name,tex:r.tex});}return b;}
const supportSystemBase194=nNewSystem10;
nNewSystem10=function(r,g,c,loop){
 const binding=supportBinding194(r,c);if(!binding)return supportSystemBase194(r,g,c,loop);
 let row=supportRows194.get(r);if(!row){row={...r,enabled:{...r.enabled,noise:!!binding.noise?.enabled},nativeEmission194:binding.emission,nativeNoise194:binding.noise,sim:binding.simulationSpeed,rate:binding.budgetRate};supportRows194.set(r,row);}
 const sys=supportSystemBase194(row,g,c,loop);if(!sys)return sys;
 const native=SUPPORT_SOURCE194.materials[binding.material],state=native.state,mat=sys.mat,old=mat.blending===THREE.CustomBlending?[mat.blendSrc,mat.blendDst]:[THREE.SrcAlphaFactor,mat.blending===THREE.AdditiveBlending?THREE.OneFactor:THREE.OneMinusSrcAlphaFactor];
 const factors={0:THREE.ZeroFactor,1:THREE.OneFactor,2:THREE.DstColorFactor,3:THREE.SrcColorFactor,4:THREE.OneMinusDstColorFactor,5:THREE.SrcAlphaFactor,6:THREE.OneMinusSrcColorFactor,7:THREE.DstAlphaFactor,8:THREE.OneMinusDstAlphaFactor,9:THREE.SrcAlphaSaturateFactor,10:THREE.OneMinusSrcAlphaFactor};
 mat.blending=THREE.CustomBlending;mat.blendSrc=factors[state.srcBlend];mat.blendDst=factors[state.dstBlend];mat.blendSrcAlpha=factors[state.srcBlendAlpha];mat.blendDstAlpha=factors[state.dstBlendAlpha];mat.blendEquation=THREE.AddEquation;mat.blendEquationAlpha=THREE.AddEquation;mat.depthWrite=state.zWrite===1;mat.depthTest=state.zTest!==0;mat.needsUpdate=true;mat.userData.support194Material=binding.material;mat.userData.support194Source=binding.source;
 if(old[0]!==mat.blendSrc||old[1]!==mat.blendDst)supportStats194.blendCorrections++;
 window.__NATIVE_PARTICLE194.adopt(sys,{hero:c.hero,sourceKey:binding.source,simulation:{mode:'native',speed:binding.simulationSpeed},emission:true,noise:!!binding.noise?.enabled});supportCustom194.attach(sys,c.hero+':'+(r.path||[r.effect,r.name,r.tex].join('#')));supportStats194.systems++;return sys;
};
// R remains the project's authoritative travelling water wave. Its visual
// vocabulary now uses Haruka's own S3 start/range/contact assets. The old
// borrowed Necras renderer remains in source for history but receives no waves.
const supportDuoPlayBase194=duoPlay149y;
duoPlay149y=function(p,slot,key,pos=p,follow=null,scale=.85){
 if(p?.hero==='haruka'&&slot===2&&['rCast','rLoop','rHit'].includes(key)){
  if(key==='rLoop')scale=HEROES.haruka.mechanics149y.r.width/(5*4.6);
  const g=harukaOldPlay155(p,slot,key,pos,follow,scale);if(g&&key==='rLoop')harukaMeshes194.attach(g,p,pos);return g;
 }
 return supportDuoPlayBase194(p,slot,key,pos,follow,scale);
};
harukaSync155=function(){for(const g of [...HARUKA_R155.groups])harukaDispose155(g);HARUKA_R155.waves.clear();HARUKA_R155.casts.clear();};
window.__SUPPORT_VFX194={status:()=>({...supportStats194,sourceBindings:Object.keys(SUPPORT_SOURCE194.bindings).length,harukaRSource:'char_4202_haruka',borrowedHarukaGroups:HARUKA_R155.groups.size,harukaMeshes:harukaMeshes194.state(),customMaterials:supportCustom194.status(),hsgumaPose:hsgumaPose194.state()}),source:()=>SUPPORT_SOURCE194};
