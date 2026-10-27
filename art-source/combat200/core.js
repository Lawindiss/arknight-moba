/* COMBAT_POLISH200_CORE_BEGIN */
(function installCombatPolish200(Match){
 'use strict';
 const P=Match.prototype,O={intent:P.intent,tick:P.tick,snapshot:P.snapshot};
 const D=(a,b)=>Math.hypot(a.x-b.x,a.z-b.z),actor=p=>p?.kind==='hero'&&!p.trainingDummy176;
 const legal=(m,p,u)=>u&&u!==p&&u.alive&&u.team!==p.team&&!u.chess23&&!m.schwarzUntargetable149m?.(u)&&m.visible(p.team,u);
 const radius=u=>u?.kind==='hero'?1.35:u?.kind==='minion'?(u.bodyRadius189||1.9):u?.kind==='crab'?1.55:u?.kind==='camp'?(u.epic163||u.boss23?3.25:2.15):0;
 const solid=u=>u?.alive&&radius(u)>0&&!u.chess23&&!u.trainingDummy176;
 const canMove=(m,u)=>solid(u)&&!(u.stun>0||u.root23>0||u.forcedMoveUntil153>m.t);
 const phasing=(m,u)=>u?.forcedMoveUntil153>m.t||u?.air149y?.until>m.t||u?.jian186?.j193?.rLockUntil>m.t||m.schwarzUntargetable149m?.(u);
 function cancel(p){if(!p)return;p.autoAttackChase200=null;}
 P.intent=function(id,c,...args){
  const p=this.players.find(u=>u.id===id);
  if(c?.type==='attack'&&c.autoAttack199===true){
   const hard=c.hardLock200===true;
   if(!actor(p)||p.bot||this.result||!p.alive||p.stun>0||p.disarm23>0||p.suppress23>0||!hard&&(p.attack188?.phase==='windup'||p.cd>.32)||!Number.isFinite(c.p?.x)||!Number.isFinite(c.p?.z))return false;
   const acquisition=(p.range||0)+10,choices=this.units.filter(u=>legal(this,p,u)&&(hard||D(p,u)<=acquisition));
   const mouse=u=>Math.hypot(u.x-c.p.x,u.z-c.p.z),near=choices.filter(u=>mouse(u)<=4);
   const u=c.target199!=null?choices.find(u=>u.id===c.target199):(near.length?near.sort((a,b)=>mouse(a)-mouse(b)||D(p,a)-D(p,b)):choices.sort((a,b)=>D(p,a)-D(p,b)))[0];
   if(!u)return false;
   p.input={x:0,z:0};p.inputTime=this.t;p.path=null;p.goal=null;p.target=u.id;p.attackUntil=this.t+4;
   p.autoAttackChase200={target:u.id,expires:hard?Infinity:this.t+4,hard};
   if(D(p,u)<=p.range+1){p.dest=null;p.path=null;if(p.cd>1e-8||p.attack188?.phase==='windup')return true;if(p.walkAttackTick153===this.tickNo){p.pendingAutoAttack199={target:u.id};return true;}return !!this.attack(p,u);}
   p.dest={x:u.x,z:u.z};p.destAt=this.t;p.destStall=0;return true;
  }
  const moving=actor(p)&&c&&((c.type==='move'&&Math.hypot(c.x||0,c.z||0)>.05)||c.type==='moveTo');
  if(moving&&p.attack188?.phase==='windup'&&c.retarget194!==true)return true;
  if(actor(p)&&c&&(moving||['skill','summon','recall','heal'].includes(c.type)))cancel(p);
  return O.intent.call(this,id,c,...args);
 };
 function separate(m,starts,dt){
  const rows=m.units.filter(solid).sort((a,b)=>String(a.id).localeCompare(String(b.id)));
  for(let pass=0;pass<8;pass++)for(let i=0;i<rows.length;i++)for(let j=i+1;j<rows.length;j++){
   const a=rows[i],b=rows[j];if(a.kind==='minion'&&b.kind==='minion'||a.kind==='hero'&&b.kind==='hero'||a.kind==='hero'&&b.kind==='minion'||a.kind==='minion'&&b.kind==='hero'||phasing(m,a)||phasing(m,b))continue;
   const want=radius(a)+radius(b),dx=a.x-b.x,dz=a.z-b.z,d=Math.hypot(dx,dz);if(d>=want-1e-5)continue;
   let nx,nz;if(d<1e-5){const flip=String(a.id)<String(b.id)?1:-1;nx=flip;nz=0;}else{nx=dx/d;nz=dz/d;}
   const overlap=Math.min(.8,want-d),am=canMove(m,a),bm=canMove(m,b);if(!am&&!bm)continue;
   const share=am&&bm?.5:am?1:0;
   for(const [u,sign,part] of [[a,1,share],[b,-1,1-share]]){if(!canMove(m,u)||part<=0)continue;const q={x:u.x+nx*sign*overlap*part,z:u.z+nz*sign*overlap*part},start=starts.get(u),budget=Math.max(0,Number(u.speed)||0)*Math.max(0,dt);if(start&&D(start,q)>budget+1e-6)continue;if(m.nav.walkClear24(q.x,q.z)&&m.nav.walkLine24(u,q)){u.x=q.x;u.z=q.z;}}
  }
 }
 P.tick=function(dt=.05){
  for(const p of this.players){const s=p.autoAttackChase200;if(!s)continue;const u=this.units.find(u=>u.id===s.target);
   if(this.t>s.expires||!legal(this,p,u)){cancel(p);continue;}
   p.target=u.id;p.attackUntil=this.t+1;
   if(D(p,u)<=p.range+1){p.dest=null;p.path=null;if(p.cd<=1e-8&&p.attack188?.phase!=='windup')this.attack(p,u);}
   else {p.dest={x:u.x,z:u.z};p.destAt=Math.max(p.destAt||0,this.t-24);}
  }
  const starts=new Map(this.units.filter(solid).map(u=>[u,{x:u.x,z:u.z}])),out=O.tick.call(this,dt);separate(this,starts,dt);return out;
 };
 P.snapshot=function(...args){const out=O.snapshot.apply(this,args),lookup=new Map(this.units.map(u=>[u.id,u]));for(const row of out.units){const u=lookup.get(row.id);if(solid(u))row.bodyRadius200=radius(u);}return out;};
 module.exports.CombatPolish200=Object.freeze({version:'2.0.5-committed-basic-windup-1',inputBuffer:.32,acquisitionPadding:10,heroMinionCollision:false,radii:{hero:1.35,minion:1.7,crab:1.55,camp:2.15,epic:3.25}});
})(Match);
/* COMBAT_POLISH200_CORE_END */
