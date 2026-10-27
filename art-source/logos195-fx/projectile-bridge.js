// Existing shot geometry and trajectories retain their owner. Authoritative
// progress replaces the historical predicted flight clock, never damage time.
function createFlyingVisualBridge195({shots,dispose,rows,clock,snapshotTime=()=>Infinity}){
 const owned=new Map(),stats={registered:0,updated:0,released:0,cleared:0};
 function register(p,id){if(!p||!id)return p;p.projectile195Id=id;owned.set(p,id);stats.registered++;return p;}
 function remove(p){const i=shots.indexOf(p);if(i>=0)shots.splice(i,1);dispose(p);owned.delete(p);stats.released++;}
 function before(dt){const visible=new Map((rows()||[]).map(q=>[q.id,q]));for(const[p,id]of [...owned]){if(!shots.includes(p)){owned.delete(p);continue;}const q=visible.get(id);if(!q){remove(p);continue;}p.g.visible=!(Number.isFinite(q.launchAt)&&q.launchAt>snapshotTime());p.life=q.duration;p.flight40=q.duration;p.age=p.g.visible?Math.max(0,Math.min(1,q.progress))*q.duration-dt:-dt;p.from={x:q.ox,z:q.oz};p.to={x:q.tx,z:q.tz};stats.updated++;}}
 function clearID(id){for(const[p,key]of [...owned])if(key===id){remove(p);stats.cleared++;}}
 function clear(){for(const p of [...owned.keys()])if(shots.includes(p))remove(p);owned.clear();}
 return{register,before,clearID,clear,status:()=>({...stats,active:owned.size,shots:[...owned].map(([p,id])=>({id,age:p.age,life:p.life,x:p.g.position.x,z:p.g.position.z}))})};
}
const LOGOS_FLIGHT_BRIDGE195=(()=>{
 const api=createFlyingVisualBridge195({shots:SHOTS10,dispose:shotDispose10,rows:()=>LAN.active?LAN.snapshot?.flyingProjectiles195||[]:[],clock:()=>NATIVE10.clock,snapshotTime:()=>LAN.snapshot?.time??Infinity});let constructing=null;
 const typedStats={ceobeUpdated:0,schwarzUpdated:0,removed:0,lateCeobe:0,lateSchwarz:0,warming:0};
 function lateTyped(snapshot){if(!LAN.active||!snapshot)return;let warming=0;for(const q of snapshot.flyingProjectiles195||[]){if(!['ceobe','schwarz'].includes(q.kind)||!(q.duration>0)||!Number.isFinite(q.progress)||Number.isFinite(q.launchAt)&&q.launchAt>snapshot.time)continue;
   if(q.kind==='ceobe'){if(ceobeShots149w.some(b=>b.id===q.id))continue;const weapon=q.weapon||'normal',source=ceobeWeapon149w(weapon),map=source.href?ceobeTexture149w(source.href):null;if(!map?.image?.width){warming++;continue;}const sprite=ceobeSprite149w(weapon);if(!sprite)continue;sprite.position.set(q.x,3.1,q.z);ceobeShots149w.push({id:q.id,sprite,from:{x:q.ox,z:q.oz},to:{x:q.tx,z:q.tz},owner:q.owner,weapon,target:q.to,age:q.progress*q.duration,life:q.duration,rotation:source.rotation||0,lateSnapshot195:true});typedStats.lateCeobe++;
   }else{if(schwarzBolts149m.some(b=>b.e.projectileId===q.id))continue;const art=ASSETS_SCHWARZ149M.art||{},src=art[q.slot===2||q.aiming?'rArrow':'arrow']||art.arrow,map=src?schwarzTexture149m(src):null;if(!map?.image?.width){warming++;continue;}const count=schwarzBolts149m.length;addSchwarzBolt149m({from:q.owner,hero:'schwarz',slot:q.slot,aiming:!!q.aiming,last:!!q.last,projectileId:q.id,x:q.tx,z:q.tz,flight:q.duration},{x:q.ox,z:q.oz});const b=schwarzBolts149m[count];if(b){b.age=q.progress*q.duration;b.sprite.position.set(q.x,3,q.z);b.lateSnapshot195=true;typedStats.lateSchwarz++;}}
  }typedStats.warming=warming;
 }
 function typed(before,dt=0){if(!LAN.active)return;const rows=new Map((LAN.snapshot?.flyingProjectiles195||[]).map(q=>[q.id,q]));for(const[array,key,idOf,drop]of [[ceobeShots149w,'ceobe',b=>b.id,ceobeStopShot149w],[schwarzBolts149m,'schwarz',b=>b.e.projectileId,schwarzDropBolt149m]])for(let i=array.length-1;i>=0;i--){const b=array[i],id=idOf(b),q=rows.get(id);if(!id)continue;if(!q){drop(b);array.splice(i,1);typedStats.removed++;continue;}if(q.kind!==key)continue;if(before){b.age=q.progress*b.life-dt;b.from={x:q.ox,z:q.oz};b.to={x:q.tx,z:q.tz};}else{b.sprite.position.x=q.x;b.sprite.position.z=q.z;b.sprite.visible=true;typedStats[key+'Updated']++;}}
  // Original Swire coin prediction used the unscaled launch speed for up to
  // remaining seconds. Preserve its mesh/spin while taking actual snapshot XZ.
  const coins=new Map((LAN.snapshot?.swireShots158||[]).map(q=>[q.id,q]));for(const[id,b]of [...swireShots158]){const q=coins.get(id);if(!q){swireRemoveShot158(id);continue;}if(before)b.age=-dt;else{b.mesh.position.x=q.x;b.mesh.position.z=q.z;}}
 }
 const cqbwPoint=cqbwObjectPoint1514;cqbwObjectPoint1514=function(v){const point=cqbwPoint.apply(this,arguments);if(LAN.active&&v?.o?.phase==='flight')return{...point,x:v.o.x,z:v.o.z};return point;};
 const shot=nShot10;nShot10=function(from,to,h,strong,owner,native){const p=shot.apply(this,arguments),id=constructing||native?.projectile195Id||attackEvent40?.projectile195Id;if(p&&LAN.active&&id)api.register(p,id);return p;};
 const projectilesBase=nProjectiles10;nProjectiles10=function(dt){if(LAN.active)api.before(dt);return projectilesBase.apply(this,arguments);};
 const tickBase=nTick10;nTick10=function(dt){lateTyped(LAN.snapshot);typed(true,dt);const out=tickBase.apply(this,arguments);typed(false);return out;};
 const sync=lanSync;lanSync=function(snap){const out=sync.apply(this,arguments);if(!LAN.active)return out;lateTyped(snap);for(const e of snap.events||[])if(e.type==='logos195projectileClear')api.clearID(e.projectileId);
  // Late/fog-entry flying snapshots can render without replaying old casts.
  const current=new Set([...SHOTS10.map(p=>p.projectile195Id),...ceobeShots149w.map(b=>b.id),...schwarzBolts149m.map(b=>b.e.projectileId)]);for(const q of snap.flyingProjectiles195||[]){if(current.has(q.id)||Number.isFinite(q.launchAt)&&q.launchAt>snap.time||q.hero==='wisdel'||q.kind!=='homing'||!ORIGINAL_FX10.shots[q.hero])continue;constructing=q.id;try{nShot10({x:q.ox,z:q.oz},{x:q.tx,z:q.tz},q.hero,(q.slot??-1)>=0,null);}finally{constructing=null;}}
  return out;};
 const clear=nClear10;nClear10=function(){api.clear();return clear.apply(this,arguments);};return{...api,status:()=>({...api.status(),typed:{...typedStats}})};
})();
