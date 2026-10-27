const REWORK_AUDIO195=(()=>{
 const seen=new Set(),nativeSeen=new Set(),pairs=new Map(),ownedLoops=new Set(),stats={casts:0,duplicateCasts:0,delegatedCasts:0,suppressedLateStandards:0};let lastTime=-Infinity;
 function ownClear(){for(const key of ownedLoops)stopLoop37(key);ownedLoops.clear();seen.clear();nativeSeen.clear();pairs.clear();lastTime=-Infinity;}
 function castSlot(e){if(e.hero==='wisdel'&&e.type==='ew195')return e.action==='shadowSpawn'?0:e.action==='eStart'?1:e.action==='rStart'?2:null;if(e.hero==='logos')return e.type==='logos195qCast'?0:e.type==='logos195eCast'?1:e.type==='logos195rCast'?2:null;return null;}
 const updateLoopsBase=updateLoops37;
 updateLoops37=function(snapshot){
  // This is an audio-only descriptor view. Never write old skill buffs into
  // LAN.snapshot, the actual unit, Match or renderer state.
  const wanted=new Set(),units=(snapshot?.units||[]).map(u=>{if(u.hero!=='logos'||!u.logos195)return u;const buffs={...u.buffs};for(const slot of Object.keys(SOUND_MAP37.logos.loop||{})){const i=Number(slot),key=['Qactive','Eactive','Ractive'][i],remaining=u.logos195[['Qremaining','Eremaining','Rremaining'][i]],id=u.id+':'+slot;delete buffs['logos'+slot];if(u.alive&&u.logos195[key]&&remaining>0){buffs['logos'+slot]={t:remaining};wanted.add(id);}}return{...u,buffs};});
  const out=updateLoopsBase.call(this,{...snapshot,units});for(const key of [...ownedLoops])if(!wanted.has(key))ownedLoops.delete(key);for(const key of wanted)if(sound37.loops.has(key))ownedLoops.add(key);return out;
 };
 const routeBase=routeSound37;
 routeSound37=function(snapshot,fresh){if(snapshot.time<lastTime)ownClear();lastTime=snapshot.time;const units=new Map((snapshot.units||[]).map(u=>[u.id,u])),key=(e,slot)=>[e.from,e.hero,slot,e.time??snapshot.time].join('|'),pair=(e,slot)=>{const k=key(e,slot);if(!pairs.has(k))pairs.set(k,{native:0,custom:0,time:e.time??snapshot.time});return pairs.get(k);};for(const[k,p]of pairs)if(snapshot.time-p.time>1.5)pairs.delete(k);
  // The original intent layer can also emit a standard skill event. Pair it
  // one-to-one with the custom event, including packet splits and same-tick Q2.
  const standard=[];for(const e of fresh||[]){if(e.type==='skill'&&['wisdel','logos'].includes(e.hero)&&Number.isSafeInteger(e.id)){if(nativeSeen.has(e.id))continue;nativeSeen.add(e.id);if(nativeSeen.size>2048)nativeSeen.delete(nativeSeen.values().next().value);const p=pair(e,e.slot);if(p.custom>0){p.custom--;stats.suppressedLateStandards++;continue;}p.native++;}standard.push(e);}const out=routeBase.call(this,snapshot,standard);
  for(const e of fresh||[]){const slot=castSlot(e);if(slot===null||!Number.isSafeInteger(e.id))continue;if(seen.has(e.id)){stats.duplicateCasts++;continue;}seen.add(e.id);if(seen.size>2048)seen.delete(seen.values().next().value);const owner=units.get(e.from);if(!owner?.alive||owner.kind!=='hero'||owner.hero!==e.hero||Number.isFinite(e.time)&&snapshot.time-e.time>.6)continue;const p=pair(e,slot);if(p.native>0){p.native--;stats.delegatedCasts++;}else{audio37(SOUND_MAP37[e.hero]?.cast?.[slot],{...e,slot},'cast',owner);p.custom++;}stats.casts++;}return out;};
 const reset=resetAudio37;resetAudio37=function(){ownClear();return reset.apply(this,arguments);};
 const clearBase=combatClear;combatClear=function(){resetAudio37();return clearBase.apply(this,arguments);};
 function clear(){resetAudio37();}
 return{clear,status:()=>({...stats,seenCasts:seen.size,ownedLoops:[...ownedLoops],loops:[...sound37.loops.keys()],originalCastClips:{wisdel:SOUND_MAP37.wisdel.cast.slice(),logos:SOUND_MAP37.logos.cast.slice()},originalLogosLoop:{...SOUND_MAP37.logos.loop}})};
})();
window.__REWORK_AUDIO195=Object.freeze(REWORK_AUDIO195);
