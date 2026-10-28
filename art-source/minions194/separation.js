'use strict';
// Lane formation uses the original legal, budgeted walker. No render offsets,
// collision edits, hero displacement, or extra movement allowance.
const assert=require('node:assert/strict'),U=require('../../tools/jian186-patch-utils.cjs'),A=require('../../tools/add-theresis.cjs'),C8=require('../upstream/pr8/contract.js');
const BEGIN='/* MINION_SEPARATION194_BEGIN */',END='/* MINION_SEPARATION194_END */';
const OLD='const dest=plan.path[plan.index]||plan.goal,before={x:p.x,z:p.z},distance=D(p,plan.goal),out=O.move.call(this,p,dest.x,dest.z,dt,speed);';
const NEW='const pathDest194=plan.path[plan.index]||plan.goal,dest=this.minionSteer194?.(p,pathDest194,dt,speed)||pathDest194,before={x:p.x,z:p.z},distance=D(p,plan.goal),out=O.move.call(this,p,dest.x,dest.z,dt,speed);';
const HELPER=' P.minionWalk194=function(p,tx,tz,dt,speed){return O.move.call(this,p,tx,tz,dt,speed);};\n';
const PR6='/* MINION_BODIES189_BEGIN */';
// The upstream body solver owns both collision-aware walking and its separate
// bounded correction budget. Never retain a second 194 steering/repulse owner.
const COMPAT=String.raw`/* MINION_SEPARATION194_BEGIN */
module.exports.MinionSeparation194=Object.freeze({version:'1.9.4-upstream-pr6-compat-1',owner:'upstream-pr6',head:'eb25978e59416a2064f6ac17eedd14866fa5f555',legacySteering:false,legacyTickRepulse:false,usesExistingWalkBudget:false,walkingBudget:'unchanged ordinary walker',correctionBudget:'4 world units per second, at most 0.1 seconds per tick',renderAndHealthBars:'minions194 retained'});
/* MINION_SEPARATION194_END */`;
const BLOCK=String.raw`/* MINION_SEPARATION194_BEGIN */
(function installMinionSeparation194(Match){
 const P=Match.prototype,oldTick=P.minionTick170,cache=new WeakMap(),GAP=1.8,CELL=3.6;
 const lane=p=>p?.alive&&p.kind==='minion'&&!p.costWave&&['melee','ranged','siege'].includes(p.role)&&Array.isArray(p.route)&&p.route.length>1;
 function bins(m){let s=cache.get(m);if(s?.tick===m.tickNo)return s.bins;const b=new Map();for(const p of m.units)if(lane(p)){const k=Math.floor(p.x/CELL)+','+Math.floor(p.z/CELL);if(!b.has(k))b.set(k,[]);b.get(k).push(p);}cache.set(m,{tick:m.tickNo,bins:b});return b;}
 function repulse(m,p){const b=bins(m),x=Math.floor(p.x/CELL),z=Math.floor(p.z/CELL);let dx=0,dz=0,n=0;
  for(let i=-1;i<=1;i++)for(let j=-1;j<=1;j++)for(const q of b.get((x+i)+','+(z+j))||[]){if(q===p||!q.alive||q.team!==p.team||q.lane!==p.lane)continue;let vx=p.x-q.x,vz=p.z-q.z,d=Math.hypot(vx,vz);if(d>=GAP)continue;
   if(d<1e-6){const ids=[String(p.id),String(q.id)].sort(),key=ids.join('|');let h=2166136261;for(let k=0;k<key.length;k++)h=Math.imul(h^key.charCodeAt(k),16777619);const a=(h>>>0)/4294967296*Math.PI*2,sign=String(p.id)===ids[0]?1:-1;vx=Math.cos(a)*sign;vz=Math.sin(a)*sign;d=1;const force=GAP;dx+=vx*force;dz+=vz*force;}else{const force=GAP-d;dx+=vx/d*force;dz+=vz/d*force;}n++;
  }return n?{x:dx,z:dz,n}:null;
 }
 function legal(m,p,v){const end={x:p.x+v.x,z:p.z+v.z};return m.nav.walkClear24(end.x,end.z)&&m.nav.walkLine24(p,end)?end:null;}
 P.minionSteer194=function(p,dest,dt,speed){if(!lane(p)||p.stun>0||p.root23>0||p.charm23?.t>0)return dest;const r=repulse(this,p);if(!r)return dest;const dx=dest.x-p.x,dz=dest.z-p.z,d=Math.hypot(dx,dz);if(d<.02)return dest;
  // Preserve forward progress; only a lateral lane offset is mixed into the
  // existing path. Path planning, recovery and terminal-base contact stay intact.
  const ux=dx/d,uz=dz/d,lateral=Math.max(-1,Math.min(1,(-uz*r.x+ux*r.z)*1.5)),v={x:ux-uz*lateral,z:uz+ux*lateral},len=Math.hypot(v.x,v.z),reach=Math.min(d,Math.max(.25,(speed||p.speed||0)*dt));
  return legal(this,p,{x:v.x/len*reach,z:v.z/len*reach})||dest;
 };
 P.minionTick170=function(p,dt){const result=oldTick.call(this,p,dt);if(!lane(p)||p.stun>0||p.root23>0||p.charm23?.t>0||!Number.isFinite(dt)||dt<=0)return result;
  const r=repulse(this,p);if(!r)return result;const length=Math.hypot(r.x,r.z);if(length<.01)return result;
  // Stationary attackers may settle with unused ordinary walk budget. They do
  // not receive an additional step after advancing this frame.
  const spent=p.walkTick24===this.tickNo?(p.walkUsed24||0):0,speed=Math.max(0,p.speed||0),remaining=Math.max(0,speed*dt-spent);if(remaining<.001)return result;
  const distance=Math.min(length*.55,remaining),goal=legal(this,p,{x:r.x/length*distance,z:r.z/length*distance});if(!goal)return result;
  const animation=p.anim;this.minionWalk194(p,goal.x,goal.z,dt,speed);if(animation==='attack')p.anim=animation;return result;
 };
 module.exports.MinionSeparation194=Object.freeze({version:'1.9.4-lane-formation-1',spacing:GAP,sameTeamSameLane:true,usesExistingWalkBudget:true});
})(Match);
/* MINION_SEPARATION194_END */`;
function patchCore(s){if(s.includes(PR6)){U.uniqueIndex(s,PR6);assert(s.includes("version:'1.9.5-forward-crowd-motion-1'")||C8.knownCompact(s),'Known upstream PR6 body or exact declared PR8 compact contract');if(s.includes(BEGIN)){const a=U.uniqueIndex(s,BEGIN),b=U.uniqueIndex(s,END)+END.length;if(s.slice(a,b)===COMPAT){assert(!s.includes(NEW)&&!s.includes(HELPER),'No legacy steering under PR6');return s;}assert.equal(s.slice(a,b),BLOCK,'Only the exact legacy 194 solver may be removed');s=s.slice(0,a-1)+s.slice(b+1);}s=s.replace(NEW,OLD).replace(HELPER,'');assert(!s.includes(NEW)&&!s.includes(HELPER));return U.syntax(s+'\n'+COMPAT+'\n','minion-separation194-pr6-compat.cjs');}if(s.includes(NEW)){assert.equal(s.split(NEW).length,2);assert(s.includes(HELPER));}else{assert.equal(s.split(OLD).length,2);s=s.replace(OLD,NEW);const anchor='/* LANE_ENDPOINT193_BEGIN */';U.uniqueIndex(s,anchor);s=s.replace(anchor,HELPER+anchor);}if(s.includes(BEGIN)){const a=U.uniqueIndex(s,BEGIN),b=U.uniqueIndex(s,END)+END.length;assert.equal(s.slice(a,b),BLOCK);return s;}assert(!s.includes(END));return U.syntax(s+'\n'+BLOCK+'\n','minion-separation194-core.cjs');}
function patchRuntime(s){const r=A.browserCoreRange(s);return U.syntax(s.slice(0,r.bodyStart)+patchCore(s.slice(r.bodyStart,r.bodyEnd))+s.slice(r.bodyEnd),'minion-separation194-runtime.js');}
function unpatchCore(s){const a=U.uniqueIndex(s,BEGIN),b=U.uniqueIndex(s,END)+END.length;assert([BLOCK,COMPAT].includes(s.slice(a,b)));assert.equal(s[a-1],'\n');assert.equal(s[b],'\n');const installed=s.slice(a,b),original=(s.slice(0,a-1)+s.slice(b+1)).replace(NEW,OLD).replace(HELPER,'');
 // Later independent adapters may follow this block. Reapply every original
 // hook, then restore this exact block at its original byte position before
 // asserting the inverse. No unrelated bytes or ordering are normalized.
 const reapplied=patchCore(original),ra=U.uniqueIndex(reapplied,BEGIN),rb=U.uniqueIndex(reapplied,END)+END.length;assert.equal(reapplied.slice(ra,rb),installed);assert.equal(reapplied[ra-1],'\n');assert.equal(reapplied[rb],'\n');const without=reapplied.slice(0,ra-1)+reapplied.slice(rb+1),restored=without.slice(0,a-1)+'\n'+installed+'\n'+without.slice(a-1);assert.equal(restored,s,'Exact inverse for an original-formation reference');return original;}
module.exports={BEGIN,END,OLD,NEW,HELPER,BLOCK,COMPAT,PR6,patchCore,patchRuntime,unpatchCore,assets:()=>[]};
