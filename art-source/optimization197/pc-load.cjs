'use strict';
// Reuse the battle-roster loader on desktop without changing device, art or input tiers.
const assert=require('node:assert/strict');
const DECL='/* RESOURCE_ON_DEMAND197 */ const RESOURCE_ON_DEMAND197=true;\n';
const rules=[
 ['MOBILE_BOOT177?()=>{t.userData.resourceError177=true;}:undefined',3],
 ['if(!MOBILE_BOOT177)for(',6],
 ["if(!MOBILE_BOOT177)nTexture10('lane149_'+k)",1],
 ['if(!MOBILE_BOOT177||MOBILE177.current===',6],
 ['(!MOBILE_BOOT177||mobileHeroModel177(k))',1],
 ['if(MOBILE_BOOT177&&h!==MOBILE177.current)',2],
 ['if(MOBILE_BOOT177&&HEROES[key]&&!models[HEROES[key].battleModel])',1],
 ['if(MOBILE_BOOT177&&k!==MOBILE177.current)',1],
 ["if(MOBILE_BOOT177&&MOBILE177.current!=='haruka')",1],
 ["if(MOBILE_BOOT177&&!((MOBILE177.current==='exusiai'",1],
 ["if(MOBILE_BOOT177&&MOBILE177.current!=='surtr')",2],
 ['if(MOBILE_BOOT177)await rangedPreload194',1],
 ['if(MOBILE_BOOT177)await meleeCustomPreload194',1],
 ['wait(MOBILE_BOOT177?MOBILE177.current:null)',1],
 ['(MOBILE_BOOT177?[MOBILE177.current]:Object.keys(keysByHero))',1],
 ['if(MOBILE_BOOT177)await preload(MOBILE177.current)',1],
 ['if(MOBILE_BOOT177)loadModel=function(cfg)',1],
 ['if(!MOBILE_BOOT177||!HEROES[h])return Promise.resolve()',1],
 ['function mobileInstall177(){\n if(!MOBILE_BOOT177)return;',1],
 ['if(MOBILE_BOOT177){await mobileBootModels177();}',1],
 ['(!MOBILE_BOOT177||mobileSnapshotReady177(s))',1],
 ['if(MOBILE_BOOT177)await mobilePrepareSnapshot177(s)',1],
 ['(!MOBILE_BOOT177||MOBILE177.heroReady.has(wanted))',1],
 ["typeof MOBILE_BOOT177!=='undefined'&&MOBILE_BOOT177&&typeof mobileDecodeAudio177==='function'",2]
].map(([before,count])=>({before,after:before.replaceAll('MOBILE_BOOT177','RESOURCE_ON_DEMAND197'),count}));
const bootBefore="await mobileEnsureHero177(selected);mobileStage177('initial operator ready');";
const bootAfter=bootBefore+`
 // The old desktop map preview has real legacy training actors. Prepare only
 // those it is about to spawn; preserve their original model and encounter.
 if(!MOBILE_BOOT177){
  if(MAP.enemyBase||MAP.layout!=="ark-three-lane")await mobileEnsureHero177('wisdel');
  if(MAP.layout!=="ark-three-lane")for(const key of ['enemy','enemy_trtrsl','enemy_trdiam','enemy_trsmsb'])if(!models[key])models[key]=await loadModel(MODELS[key]);
 }
`;
rules.push({before:bootBefore,after:bootAfter,count:1});
const replayBefore='const warm=[...prior,...frames.slice(0,i+1)].filter(s=>s.time>=t-6);R.warming=true;';
const replayAfter=`const warm=[...prior,...frames.slice(0,i+1)].filter(s=>s.time>=t-6);
 // Seeking rebuilds up to six seconds of effects synchronously. Finish the
 // recorded roster and summoned-unit resources before that reconstruction,
 // rather than letting asynchronous lanSync discard its early warm frames.
 if(RESOURCE_ON_DEMAND197){
  const resourceFrames=warm.length?warm:[frames[i]],units=new Map();
  for(const frame of [...resourceFrames,frames[i]])for(const u of frame?.units||[])units.set([u.hero,u.kind,u.role,u.camp].join('|'),u);
  const resources={roster:R.meta.roster||[],units:[...units.values()]};
  if(!mobileSnapshotReady177(resources))await mobilePrepareSnapshot177(resources);
  if(token!==R.seekToken||!R.active)return;
 }
 R.warming=true;`;
rules.push({before:replayBefore,after:replayAfter,count:1});
const texturesBefore=`for(const name of names)for(const family of ['n','m','v']){
  if(family==='n'&&!ORIGINAL_FX10.tex[name]||family==='m'&&!MLYNAR32.tex[name]||family==='v'&&!SKILL_VFX_TEXTURES[name])continue;
  await mobileEnsureTexture177(family,name);
 }`;
const texturesAfter=`if(MOBILE_BOOT177){${texturesBefore}}else{
  // Only textures within the current operator may overlap on desktop. Keep
  // the operator/model queues serial: several native loaders use current.
  const jobs=[];for(const name of names)for(const family of ['n','m','v']){
   if(family==='n'&&!ORIGINAL_FX10.tex[name]||family==='m'&&!MLYNAR32.tex[name]||family==='v'&&!SKILL_VFX_TEXTURES[name])continue;
   jobs.push([family,name]);
  }
  let next=0;const results=await Promise.allSettled(Array.from({length:Math.min(4,jobs.length)},async()=>{
   for(;;){const i=next++;if(i>=jobs.length)return;await mobileEnsureTexture177(...jobs[i]);}
  }));
  // Settle every worker before failing, so the caller cannot change current
  // while this operator still has background texture preparation in flight.
  const failed=results.find(r=>r.status==='rejected');if(failed)throw failed.reason;
 }`;
rules.push({before:texturesBefore,after:texturesAfter,count:1});
function count(s,x){return s.split(x).length-1;}
function patchRuntime(s){
 if(s.includes(DECL))return s;
 assert(s.startsWith('(function(){\n'),'Resource policy requires the runtime closure');
 for(const r of rules){assert.equal(count(s,r.before),r.count,'Resource gate anchor: '+r.before);s=s.replaceAll(r.before,r.after);}
 return s.replace('(function(){\n','(function(){\n'+DECL);
}
function stripRuntime(s){
 if(!s.includes(DECL))return s;
 assert.equal(count(s,DECL),1);s=s.replace(DECL,'');
 for(const r of [...rules].reverse()){assert.equal(count(s,r.after),r.count,'Installed resource gate: '+r.after);s=s.replaceAll(r.after,r.before);}
 return s;
}
module.exports={patchRuntime,stripRuntime,rules};
