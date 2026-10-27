'use strict';
// Capture selection and evidence contracts only. This module never changes a
// Match, renderer, asset, or returned combat result.
const assert=require('node:assert/strict');
function frameTimes194(hero,phase,denseBasic=false){
 if(phase==='basic'&&denseBasic)return[.15,.2,.225,.25,.275,.3,.35,.375,.4,.425,.45,.5,.6,.7,1,1.4];
 if(phase==='R')return hero==='nearl2'?[.15,.5,1,2.2,3.05,3.15,3.3,4.2]:[.15,.5,1,2.2,4.2];
 if(hero==='hsguma'&&phase==='basic')return[.15,.225,.25,.275,.35,.5,.7,1.4];
 if(hero==='nearl2'&&phase==='Q')return[.15,.225,.25,.275,.35,.7,1.4];
 if(hero==='silence2'&&phase==='Q')return[.15,.35,.45,.55,.7,1.4];
 return[.15,.35,.7,1.4];
}
function inesSentryArrival194(entry){
 const actor=entry.before.actor.id,states=entry.frames.map(f=>f.state),events=[...entry.before.events||[],...states.flatMap(s=>s.events||[])];
 const q=states.at(-1).commands.find(c=>c.actor===actor&&c.type==='skill'&&c.i===0&&c.accepted===true);
 const r=states.at(-1).commands.find(c=>c.actor===actor&&c.type==='skill'&&c.i===2&&c.accepted===true);
 assert(q&&r&&r.time>=q.time,'Ines requires actual accepted Q and subsequent R commands');
 const placed=events.find(e=>e.type==='inesPlace149'&&e.from===actor&&e.time>=q.time);
 const arrived=events.find(e=>e.type==='inesArrival149h'&&e.from===actor&&e.time>=r.time);
 const picked=events.find(e=>e.type==='inesPickup149'&&e.from===actor&&e.teleport===true&&e.time>=r.time);
 assert(placed&&arrived&&picked,'Ines requires actual sentinel placement, arrival, and teleport pickup events');
 for(const e of[arrived,picked])assert(Math.hypot(e.x-placed.x,e.z-placed.z)<1e-7,'Ines arrival and pickup must match the actual placed sentinel point');
 assert(arrived.time>=placed.time&&picked.time>=arrived.time,'Ines sentinel event order');
 return{placed,arrived,picked,q,r,rule:'Actual accepted Q sentinel → accepted R → same-point arrival and teleport pickup. No result coordinates assigned.'};
}
function silenceProtection194(entry){
 const p=entry.lethalProtection194;assert(p&&p.after.hp===1&&p.after.alive&&p.after.owner===entry.before.actor.id,'Silence requires actual lethal damage interception');
 assert(p.events.some(e=>e.from===entry.before.actor.id&&e.to===p.ally),'Silence requires the real protection event for the separated ally');
 const rows=entry.frames.flatMap(f=>(f.state.nativeSystems||[]).filter(s=>s.effect==='slent2_skill_03_buff_03').map(s=>({screenshot:f.screenshot,time:f.state.time,path:s.path,particles:s.particles})));
 assert(rows.length,'Silence lethal protection must create the original buff03 systems');
 assert(rows.some(r=>r.particles>0),'Silence buff03 needs actual emitted particles, not only an empty system');
 return{source:'slent2_skill_03_buff_03',ally:p.ally,owner:p.owner,sourceFrames:rows,rule:'Original protected-ally buff03 after actual lethal Match.damage; unused buff02 is not substituted.'};
}
module.exports={frameTimes194,inesSentryArrival194,silenceProtection194};
