'use strict';
function installPR8Compatibility195(Match){
 const P=Match.prototype;if(P.upstreamPR8Installed195)return;Object.defineProperty(P,'upstreamPR8Installed195',{value:true});const O={intent:P.intent,tick:P.tick,snapshot:P.snapshot};
 const healing=(m,p)=>p?.hero==='silence2'&&p.silence1512?.qEnd>m.t;
 P.intent=function(id,c,...args){const p=this.players.find(u=>u.id===id);
  if(c?.type==='attack'&&c.autoAttack199===true&&healing(this,p)){
   const target=c.target199??c.target;if(typeof target!=='string')return false;const u=this.players.find(u=>u.id===target&&u.alive&&u.team===p.team);
   const range=this.silenceRange1512(p)||p.range;if(!u||!p.alive||!this.visible(p.team,u)||Math.hypot(p.x-u.x,p.z-u.z)>range+1e-8)return false;
   p.autoAttackChase200=null;p.pendingAutoAttack199=null;return O.intent.call(this,id,{...c,autoAttack199:false,target:u.id,p:{x:u.x,z:u.z}},...args);
  }
  if(c?.type==='attack'&&c.autoAttack199===true&&this.logosAttackBlocked195?.(p))return false;
  const moving=c?.type==='moveTo'||c?.type==='move'&&Math.hypot(c.x||0,c.z||0)>.05;
  if(p&&(moving||['skill','summon','recall','heal'].includes(c?.type))&&p.attack188?.phase!=='windup')p.pendingAutoAttack199=null;
  if(p&&c?.type==='attack'&&c.autoAttack199===true){const previous=p.explicitAttack194;p.explicitAttack194=null;const accepted=O.intent.call(this,id,c,...args);if(!accepted)p.explicitAttack194=previous;return accepted;}
  return O.intent.call(this,id,c,...args);
 };
 P.tick=function(...args){const previous=new Map(this.players.filter(p=>p.autoAttackChase200).map(p=>[p,p.autoAttackChase200.target])),out=O.tick.apply(this,args);
  for(const p of this.players){const pending=p.pendingAutoAttack199;if(pending){p.pendingAutoAttack199=null;const u=this.units.find(u=>u.id===pending.target);if(p.autoAttackChase200?.target===u?.id&&p.alive&&u?.alive&&u.team!==p.team&&this.visible(p.team,u)&&p.cd<=1e-8&&p.attack188?.phase!=='windup'&&!this.logosAttackBlocked195?.(p))this.attack(p,u);}
   if(previous.has(p)&&!p.autoAttackChase200&&p.target===previous.get(p)){p.target=null;p.attackUntil=0;}
  }return out;
 };
 P.snapshot=function(...args){const out=O.snapshot.apply(this,args),units=new Map(this.units.map(u=>[u.id,u]));for(const row of[...out.units,...(out.roster||[])]){const u=units.get(row.id);if(u?.kind==='hero')row.basicAttackCd199=Math.max(0,u.cd||0);}return out;};
 module.exports.UpstreamPR8=Object.freeze({head:'65b0fb0f042ceec50f251e93376fe514b87c98ec',version:195,defaultWindupUnchanged:true,committedMovement:true,compactBodies:true,releasedEWLifeGuard:true,medicalDelegation:true});
}
module.exports={installPR8Compatibility195};
