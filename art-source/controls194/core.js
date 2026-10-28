'use strict';
const BEGIN='/* CONTROLS194_CORE_BEGIN */',END='/* CONTROLS194_CORE_END */';
const BLOCK=String.raw`/* CONTROLS194_CORE_BEGIN */
(function installControls194(Match){
 'use strict';
 const P=Match.prototype,O={};for(const k of ['intent','move','navigate','tick','snapshot','attack'])O[k]=P[k];
 const D=(a,b)=>Math.hypot(a.x-b.x,a.z-b.z),has=(o,k)=>Object.prototype.hasOwnProperty.call(o,k),point=p=>({x:p.x,z:p.z});
 const allowed=m=>m.c.training176===true&&m.c.devSandbox!==false;
 const selectable=(m,key)=>typeof key==='string'&&has(m.c.heroes||{},key)&&m.c.heroes[key].disabled!==true&&m.c.heroes[key].previewOnly!==true&&m.c.heroes[key].implemented!==false;
 const settings=m=>m.attackTimingSettings194||(m.attackTimingSettings194=Object.create(null));
 function blocked(m,p){return !p?.alive||p.stun>0||p.disarm23>0||p.suppress23>0||p.air149y?.until>m.t||p.timeEnd159F?.until>m.t||p.shop160?.stasis>m.t;}
 function timing(m,p){if(!allowed(m)||!p||!has(settings(m),p.hero))return null;const v=settings(m)[p.hero],interval=Math.max(.08,Number(p.atkCd)||1),base=Math.min(.30,Math.max(.06,interval*.24)),windup=v.windupMs>0?Math.min(interval*.85,Math.max(.025,v.windupMs/1000)):base;return{windupSeconds:windup,protectSeconds:Math.min(v.protectMs/1000,windup*.8)};}
 function guarded(m,p){const t=timing(m,p),s=p?.attack188;return !!(t&&t.protectSeconds>0&&s?.phase==='windup'&&!blocked(m,p)&&m.t<s.launchAt-1e-8&&m.t>=s.launchAt-t.protectSeconds-1e-8);}
 function journal(m,id,row){const s=m.trainingState176;if(!s||!s.history)throw Error('Training history must be initialized');const h=s.history[id]||(s.history[id]=[]);h.push(row);if(h.length>32)h.shift();}
 P.attackTiming194=function(p){return timing(this,p);};
 P.explicitAttack194=function(p,u){return !!(p&&!p.bot&&p.explicitAttack194&&p.explicitAttack194.until>this.t&&u?.id===p.explicitAttack194.target&&u.alive&&u.team!==p.team&&this.visible(p.team,u));};
 P.intent=function(id,c,...args){
  const p=this.players.find(u=>u.id===id);
  if(c?.type==='training176'&&(c.action==='attackTiming194'||c.action==='undo')){
   const h=this.trainingState176?.history?.[id],last=h?.at(-1);
   if(c.action==='undo'&&last?.action!=='attackTiming194')return O.intent.call(this,id,c,...args);
   if(!allowed(this)||!p||p.bot||this.result)return false;
   // Initialize the existing shared training journal using the existing snapshot.
   if(!this.trainingState176)this.snapshot(p.team);
   if(c.action==='undo'){h.pop();if(last.before===null)delete settings(this)[last.hero];else settings(this)[last.hero]={...last.before};return true;}
   if(!selectable(this,c.hero)||!['set','reset'].includes(c.op))return false;
   const table=settings(this),before=has(table,c.hero)?{...table[c.hero]}:null;
   if(c.op==='set'){
    if(!Number.isFinite(c.windupMs)||c.windupMs<0||c.windupMs>600||!Number.isFinite(c.protectMs)||c.protectMs<0||c.protectMs>150)return false;
    const next={windupMs:Math.round(c.windupMs),protectMs:Math.round(c.protectMs)};if(before&&before.windupMs===next.windupMs&&before.protectMs===next.protectMs)return true;table[c.hero]=next;
   }else{if(before===null)return true;delete table[c.hero];}
   journal(this,id,{action:'attackTiming194',hero:c.hero,before});this.emit({type:'training176',action:'attackTiming194',from:id,hero:c.hero,op:c.op});return true;
  }
  const moving=c?.type==='move'&&Number.isFinite(c.x)&&Number.isFinite(c.z)&&Math.hypot(c.x,c.z)>.05||c?.type==='moveTo'&&Number.isFinite(c.x)&&Number.isFinite(c.z)&&p&&D(p,c)>.05;
  if(p&&moving&&guarded(this,p)){p.protectedMove194={...c};return true;}
  if(p&&(moving||['skill','recall','heal','summon'].includes(c?.type))){p.explicitAttack194=null;p.protectedMove194=null;}
  // Silence's Q changes basic attacks into ally healing. Keep its original
  // target-selection/attack handler instead of creating a hostile chase lock.
  if(p?.hero==='silence2'&&p.silence1512?.qEnd>this.t&&c?.type==='attack'){
   if(c.target!==undefined){const u=this.players.find(u=>u.id===c.target&&u.alive&&u.team===p.team);if(typeof c.target!=='string'||!u||!this.visible(p.team,u)||D(p,u)>(this.silenceRange1512(p)||p.range)+1e-8)return false;c={...c,p:point(u)};}
   p.explicitAttack194=null;p.protectedMove194=null;return O.intent.call(this,id,c,...args);
  }
  if(p&&c?.type==='attack'&&c.target!==undefined){
   if(p.bot||!p.alive||this.result||typeof c.target!=='string'||!Number.isFinite(c.p?.x)||!Number.isFinite(c.p?.z))return false;
   const u=this.units.find(u=>u.id===c.target&&u.alive&&u!==p&&u.team!==p.team&&!u.chess23);
   if(!u||!this.visible(p.team,u)||D(p,u)>Math.max(28,(p.range||0)+1))return false;
   if(p.hero==='mlynar')return O.intent.call(this,id,{...c,p:point(u)},...args);
   // Switching to another explicitly selected unit is an intentional new order.
   // Use the original unfired-attack cancellation/refund path without walking.
    if(p.attack188?.phase==='windup'&&p.attack188.target!==u.id)O.intent.call(this,id,{type:'move',x:1,z:0,retarget194:true});
   const previous={input:p.input,inputTime:p.inputTime,dest:p.dest,goal:p.goal,path:p.path};
   p.input={x:0,z:0};p.inputTime=0;p.dest=p.goal=p.path=null;
   let ok=O.intent.call(this,id,{...c,p:point(u)},...args);
   // Acquiring a target does not fire an attack. A movement earlier in this
   // tick may defer firing until the next tick without discarding the click.
   if(!ok){if(blocked(this,p)||!this.attackMovementBlocked153?.(p)){Object.assign(p,previous);return false;}this.cancelRecall(p,'选择攻击目标');ok=true;}
   // A skill may deliberately consume the order as an aim/buffer command.
   if(p.hero==='texas2'&&p.texas193?.qWindupUntil>this.t&&p.texas193?.qDashQueued)return ok;
   p.protectedMove194=null;p.target=u.id;p.attackUntil=this.t+6;p.explicitAttack194={target:u.id,until:p.attackUntil};p.input={x:0,z:0};p.inputTime=0;p.goal=null;return ok;
  }
  return O.intent.call(this,id,c,...args);
 };
 P.move=function(p,...a){if(guarded(this,p))return false;return O.move.call(this,p,...a);};
 P.navigate=function(p,...a){if(guarded(this,p))return false;return O.navigate.call(this,p,...a);};
 P.attack=function(p,u,...a){if(p?.explicitAttack194&&p.explicitAttack194.until>this.t&&u?.id!==p.explicitAttack194.target)return false;return O.attack.call(this,p,u,...a);};
 P.tick=function(dt=.05,...args){
  for(const p of this.players){
   if(!allowed(this))p.protectedMove194=null;
   const lock=p.explicitAttack194;if(!lock)continue;const u=this.units.find(u=>u.id===lock.target);
   if(!p.alive||lock.until<=this.t||!u?.alive||u.team===p.team||!this.visible(p.team,u)){p.explicitAttack194=null;p.target=null;p.attackUntil=0;continue;}
   if(!blocked(this,p)&&D(p,u)>(p.range||0)+1)this.navigate(p,u,dt);
  }
  const out=O.tick.call(this,dt,...args);
  for(const p of this.players)if(p.protectedMove194&&p.attack188?.phase!=='windup'){
   const c=p.protectedMove194;p.protectedMove194=null;
   if(p.alive&&!blocked(this,p)&&p.attack188?.phase==='recovery')O.intent.call(this,p.id,c);
  }
  return out;
 };
 P.snapshot=function(...args){const out=O.snapshot.apply(this,args);if(allowed(this)&&out.training176){const table=settings(this),overrides=Object.fromEntries(Object.entries(table).map(([k,v])=>[k,{...v}]));out.training176.attackTiming194={unit:'ms',windupMax:600,protectMax:150,overrides,catalog:Object.keys(this.c.heroes).filter(k=>selectable(this,k)).map(hero=>({hero,name:this.c.heroes[hero].name||hero,...(table[hero]||{windupMs:0,protectMs:0})}))};}return out;};
 module.exports.Controls194={version:194,trainingOnlyTiming:true,normalWindupUnchanged:true,explicitTargetValidated:true};
})(Match);
/* CONTROLS194_CORE_END */`;
module.exports={BEGIN,END,BLOCK};
