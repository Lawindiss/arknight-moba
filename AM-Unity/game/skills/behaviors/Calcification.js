(function installCalcium(P){
 const EPS=1e-7;
 const active=p=>p?.hero==='saria'&&p.fist;
 const locked=p=>active(p)&&p.fist.phase!=='ready';
 const interrupted=(m,p)=>!p.alive||p.stun>0||p.root23>0||p.suppress23>0||p.silence23>0||
  p.fear23>0||p.taunt23>0||p.charm23?.t>0||p.air149y?.until>m.t||p.timeEnd159F?.until>m.t||p.shop160?.stasis>m.t;
 const config=m=>m.c.heroes.saria.skills[2];
 function turn(p,s,q){
  if(!validPoint(q))return false;
  const x=q.x-p.x,z=q.z-p.z,d=Math.hypot(x,z);
  if(d<.001)return false;
  s.dx=x/d;s.dz=z/d;
  if(Math.abs(s.dx)>.0001)p.face=Math.sign(s.dx);
  return true;
 }
 function stop(p){
  p.input={x:0,z:0};p.dest=p.path=p.goal=p.target=p.explicitAttack194=null;
  p.attackUntil=p.attackMoveUntil153=0;
 }
 function pose(m,p,span){
  stop(p);m.cancelRecall(p,'技能中断');
  const a=p.attack188;
  if(a?.phase==='windup'){
   a.phase='cancelled';a.reason='skill';a.cancelledAt=m.t;
   m.emit({type:'attackCancel188',from:p.id,hero:p.hero,attack188Id:a.id,reason:'skill',x:p.x,z:p.z});
  }
  p.anim='attack';p.animUntil=m.t+span;
 }
 function event(m,p,action,fields={}){
  m.emit({type:'sariaFist',hero:'saria',slot:2,from:p.id,action,x:p.x,z:p.z,...fields});
 }
 function finish(m,p,reason){
  if(!p.fist)return;
  const phase=p.fist.phase;
  p.fist=null;
  if(phase!=='ready'&&p.alive&&p.anim==='attack'){p.anim='idle';p.animUntil=m.t;}
  if(reason)event(m,p,reason);
 }
 function power(m,s){return Math.max(0,Math.min(1,(m.t-s.start)/config(m).chargeTime));}
 function travel(sk,k){return sk.minRange+(sk.range-sk.minRange)*k;}
 function launch(m,p,q){
  const s=p.fist,sk=config(m);
  if(s?.phase!=='brace')return false;
  if(interrupted(m,p)){finish(m,p,'interrupt');return false;}
  if(q!=null&&!validPoint(q))return false;
  turn(p,s,q);
  s.charge=power(m,s);s.phase='drive';s.start=m.t;
  s.ox=p.x;s.oz=p.z;s.length=travel(sk,s.charge);s.distance=0;
  s.hits=new Set();s.last=m.t;
  s.damage=(sk.punchBase[s.rank]+p.ad*sk.attackRatio)*(1+s.charge);
  pose(m,p,s.length/sk.speed);
  event(m,p,'drive',{ox:p.x,oz:p.z,dx:s.dx,dz:s.dz,duration:s.length/sk.speed});
  return true;
 }
 function ground(m,p){
  const s=p.fist;
  if(s?.phase!=='ready'||m.t>s.until+EPS||interrupted(m,p)||p.buffs.saria2?.t>0)return false;
  const duration=config(m).channel;
  s.phase='ground';s.start=m.t;s.until=m.t+duration;s.ox=p.x;s.oz=p.z;
  pose(m,p,duration);event(m,p,'ground',{duration});return true;
 }
 P.calciumCast=function(p,q){
  if(interrupted(this,p)||!p.skillLv[2]||this.result||p.buffs.saria2?.t>0)return false;
  if(p.fist)return p.fist.phase==='brace'?launch(this,p,q):ground(this,p);
  const sk=config(this);
  if(p.skillCd[2]>0||p.mp<sk.mana||q!=null&&!validPoint(q))return false;
  const s={phase:'brace',start:this.t,last:this.t,dx:p.face<0?-1:1,dz:0,rank:p.skillLv[2]-1};
  turn(p,s,q);
  p.fist=BrushImpact2513.remember(this,s);
  p.mp-=sk.mana;
  p.skillCd[2]=(sk.cooldowns?.[s.rank]??sk.cd*(1-(sk.cooldownReductionPerRank??.05)*s.rank))*100/(100+Math.max(0,p.haste||0));
  pose(this,p,sk.chargeTime);
  event(this,p,'brace',{duration:sk.chargeTime});
  return true;
 };
 function impact(m,p,s,start){
  const sk=config(m),end=s.distance;
  for(const u of m.units){
   if(u.team===p.team||s.hits.has(u.id)||!m.injectorTarget(p,u))continue;
   const x=u.x-s.ox,z=u.z-s.oz,along=x*s.dx+z*s.dz;
   if(along<start-EPS||along>end+EPS||Math.abs(x*s.dz-z*s.dx)>sk.radius+EPS)continue;
   // No contact across the edge of a thin wall, even at oblique angles.
   if(!m.nav.walkLine24({x:s.ox+along*s.dx,z:s.oz+along*s.dz},u))continue;
   s.hits.add(u.id);
   const hp=u.hp,shield=u.shield||0;
   m.damage(p,u,s.damage,false,false,2);
   if(u.alive&&(u.hp<hp||(u.shield||0)<shield))m.control23(u,'stun',sk.stun,p);
   if(!p.alive||p.fist!==s)break;
  }
 }
 function drive(m,p,s){
  const sk=config(m),start=s.distance;
  const next=Math.min(s.length,start+Math.max(0,m.t-s.last)*sk.speed);
  s.last=m.t;
  let wall=false;
  // Sweep a short segment at a time rather than resolving an unreachable
  // destination to a cell behind the obstacle. Occupants are not walls.
  while(s.distance<next-EPS){
   const d=Math.min(next,s.distance+.15),to={x:s.ox+s.dx*d,z:s.oz+s.dz*d};
   if(!m.nav.walkClear24(to.x,to.z)||!m.nav.walkLine24(p,to)){wall=true;break;}
   p.x=to.x;p.z=to.z;s.distance=d;
  }
  BrushImpact2513.resume(m,s,()=>m.with149k(p,2,()=>impact(m,p,s,start)));
  if(p.fist!==s||!p.alive)return;
  if(wall||s.distance>=s.length-EPS){
   s.phase='ready';s.start=m.t;s.until=m.t+sk.recastTime;
   s.hits=null;
   p.anim='idle';p.animUntil=m.t;
   event(m,p,wall?'wall':'land',{ox:s.ox,oz:s.oz});
  }
 }
 function advance(m,p){
  const s=p.fist;
  if(!s)return;
  if(!p.alive||p.hero!=='saria'||m.result){finish(m,p);return;}
  if(s.phase==='ready'){
   if(m.t>s.until+EPS)finish(m,p);
   else if(p.bot && m.t>=s.start+(config(m).botGroundDelay??.23))ground(m,p);
   return;
  }
  if(interrupted(m,p)){finish(m,p,'interrupt');return;}
  if(s.phase==='drive'){drive(m,p,s);return;}
  if(s.phase==='brace'){
   if(Math.abs(s.dx)>.0001)p.face=Math.sign(s.dx);
   if(p.bot && m.t>=s.start+(config(m).botChargeTime??1.15))launch(m,p);
   // Lost key-up or disconnected client: never launch on its behalf.
   else if(!p.bot && m.t>s.last+(config(m).aimTimeout??5))finish(m,p,'interrupt');
   return;
  }
  if(Math.hypot(p.x-s.ox,p.z-s.oz)>.05){finish(m,p,'interrupt');return;}
  if(m.t+EPS<s.until)return;
  finish(m,p);
  const duration=config(m).duration??10;p.buffs.saria2={t:duration,duration,slot:2};
  m.emit({type:'skill',action:'calcium',from:p.id,hero:p.hero,slot:2,x:p.x,z:p.z,ox:p.x,oz:p.z});
 }
 P.calciumState=function(p){
  const s=p.fist;
  if(!s||!p.alive)return;
  const phase=s.phase,sk=config(this);
  const k=phase==='brace'?power(this,s):s.charge;
  return {phase,dx:s.dx,dz:s.dz,age:Math.max(0,this.t-s.start),charge:k,reach:travel(sk,k),
   remaining:phase==='brace'?Math.max(0,s.start+sk.chargeTime-this.t):
    phase==='drive'?(s.length-s.distance)/sk.speed:Math.max(0,s.until-this.t)};
 };
 const intent=P.intent,move=P.move,attack=P.attack,ai=P.ai,control=P.control23;
 P.intent=function(id,c,...rest){
  const p=this.players.find(u=>u.id===id);
  if(p?.hero==='saria'){
   const s=p.fist;
   if(c?.type==='skill'&&c.i===2){
    if(this.result||p.bot||!p.alive)return false;
    if(c.action==='punchAim'){
     if(s?.phase!=='brace'||!turn(p,s,c.p))return false;
     s.last=this.t;return true;
    }
    if(c.action==='punchRelease')return launch(this,p,c.p);
    if(c.action==='punchCancel'){
     if(s?.phase!=='brace')return false;
     finish(this,p,'interrupt');return true;
    }
    if(c.action==='punchDown'&&s || c.action==='calcium'&&s?.phase!=='ready')return false;
   }else if(locked(p)){
    if(c?.type==='move'||c?.type==='moveTo'){
     if(s.phase!=='brace')return false;
    }else if(['attack','skill','wardAttackP0','summon','item160','recall','heal'].includes(c?.type))return false;
   }
  }
  return intent.call(this,id,c,...rest);
 };
 P.move=function(p,x,z,dt,speed,...rest){
  if(locked(p)&&p.fist.phase!=='brace')return false;
  return move.call(this,p,x,z,dt,speed,...rest);
 };
 P.attack=function(p,...args){if(locked(p))return false;return attack.call(this,p,...args);};
 P.ai=function(p,...args){if(locked(p))return;return ai.call(this,p,...args);};
 P.control23=function(p,...args){
  const result=control.call(this,p,...args);
  if(locked(p)&&interrupted(this,p))finish(this,p,'interrupt');
  return result;
 };
 P.advanceCalcium=function(){for(const p of this.players)if(p.fist)advance(this,p);};
})(Match.prototype);
