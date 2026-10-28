function createEwFxState195(hooks){
 const projectiles=new Map(),events=new Set(),impacts=new Set(),goodgifts=new Set();let created=0,released=0;
 const finitePoint=p=>p&&Number.isFinite(p.x)&&Number.isFinite(p.z);
 const remember=(set,key)=>{set.add(key);if(set.size>2048)set.delete(set.values().next().value);};
 function stop(id,reason){const p=projectiles.get(id);if(!p)return;hooks.release(p.holder,reason);projectiles.delete(id);released++;}
 function clear(){for(const id of [...projectiles.keys()])stop(id,'clear');events.clear();impacts.clear();goodgifts.clear();hooks.clearTransient();}
 function sync(snapshot,active){if(!active||!snapshot){clear();return;}const units=new Map((snapshot.units||[]).filter(finitePoint).map(u=>[u.id,u])),visible=new Map((snapshot.ewProjectiles195||[]).filter(p=>p.alive!==false&&finitePoint(p)&&typeof p.id==='string').map(p=>[p.id,p]));
  // Visible projectile snapshots are authoritative, including late/fog-entry shots.
  // A hidden owner does not prevent its already-visible missile from appearing.
  for(const[id,p]of visible){let live=projectiles.get(id);if(!live){const holder=hooks.projectile(p,units.get(p.actor),units);if(!holder)continue;live={holder,record:p};projectiles.set(id,live);created++;}live.record=p;hooks.update(live.holder,p,units);}
  for(const e of snapshot.events||[]){if(!Number.isSafeInteger(e.id)||events.has(e.id))continue;if(e.type!=='ew195'&&e.type!=='legacyAftershock154')continue;events.add(e.id);if(events.size>2048)events.delete(events.values().next().value);if(Number.isFinite(snapshot.time)&&Number.isFinite(e.time)&&snapshot.time-e.time>.6)continue;
   const actor=units.get(e.actor||e.from),owner=units.get(e.owner||e.from);if(e.type==='legacyAftershock154'){if(owner&&e.hero==='wisdel'&&finitePoint(e))hooks.goodgift(e,'legacy-explosion',units);continue;}
   if(e.hero!=='wisdel')continue;
   if(e.action==='launch'){if(actor?.alive)hooks.launch(e,actor,units);}
   else if(e.action==='hit'){const key=e.shotId+'|'+e.target;if(!impacts.has(key)&&units.has(e.target)){remember(impacts,key);hooks.hit(e,!impacts.has('ground|'+e.shotId),units);remember(impacts,'ground|'+e.shotId);}}
   else if(e.action==='goodgiftHit'){const key=e.volleyId||e.shotId;if(!goodgifts.has(key)&&units.has(e.target)){remember(goodgifts,key);hooks.goodgift(e,'aftershock',units);}}
   else if(e.action==='shadowSpawn'){if(actor)hooks.shadowSpawn(e,actor,units);}
   else if(e.action==='shadowEnd'){hooks.shadowEnd(e.actor||e.target||e.from);}
  }
  for(const id of [...projectiles.keys()])if(!visible.has(id))stop(id,'not-in-visible-snapshot');
 }
 return{sync,clear,projectiles,status:()=>({active:projectiles.size,created,released,seenEvents:events.size,impactKeys:impacts.size,goodgiftKeys:goodgifts.size})};
}
