#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
namespace AshLan { internal static class SpringRules125 { internal const string Source=@"// UNITY-MIG-33-125 | Windows solo only. One installation per fresh solo match.
// Match/Core, shared config, web play, room orders and imported recordings are untouched.
(function springRide125(){
 const finish=ashFinishSolo87,project=ashLocalUnit;
 const travel=18, width=2.1, velocity=16, wait=5, ride=5, reach=16, guard=8, eps=1e-6;
 const allowed=new Set(['hero','minion','camp','crab','summon','spawn234','amber234']);
 const forbidden=new Set(['attack','summon','heal','recall','item160','hexCast206','hexActive206','extraSkill202','activate','spell','activeItem','attackMove']);
 const dxz=(p,q)=>Math.hypot(p.x-q.x,p.z-q.z);
 const coords=(u)=>({x:u.x,z:u.z});
 const inPlay=(m,p)=>p&&p.alive&&p.hp>0&&!m.result;
 const blocked=(m,p)=>!inPlay(m,p)||p.stun>0||p.silence23>0||p.suppress23>0||p.air149y?.until>m.t||p.timeEnd159F?.until>m.t||p.shop160?.stasis>m.t||p.court234?.body;
 const ok=(m,p,u)=>u?.alive&&u.hp>0&&u.team!==p.team&&allowed.has(u.kind)&&!u.chess23&&!(u.timeEnd159F?.until>m.t)&&!(u.shop160?.stasis>m.t)&&!m.schwarzUntargetable149m?.(u);
 const here=(m,x,z)=>{const at=m.nav.resolve(x,z);return Math.hypot(at.x-x,at.z-z)<.0005&&m.nav.walkClear24(x,z)};
 function trace(m,p,at){
   const v=at&&Number.isFinite(at.x)&&Number.isFinite(at.z)&&Math.abs(at.x)<1000&&Math.abs(at.z)<1000?at:null;
   if(at&&!v)return;
   let x=v?v.x-p.x:0,z=v?v.z-p.z:0,d=Math.hypot(x,z);
   if(d<.001){x=p.face<0?-1:1;z=0;d=1}
   x/=d;z/=d;
   let len=0;
   for(let i=1;i<=90;i++){
     const dist=i*.2;
     if(!here(m,p.x+x*dist,p.z+z*dist))break;
     len=dist;
   }
   if(len<.2)return;
   return {x:p.x+len*x,z:p.z+len*z,len,x1:p.x,z1:p.z,dx:x,dz:z};
 }
 function attackStop(m,p){
   p.target=null;p.attackUntil=0;p.attackMoveUntil153=0;
   const a=p.attack188;
   if(a?.phase==='windup'){
     a.phase='cancelled';a.reason='skill';a.cancelledAt=m.t;
     m.emit({type:'attackCancel188',from:p.id,hero:p.hero,attack188Id:a.id,reason:'skill',x:p.x,z:p.z});
   }
   p.attack188=null;
 }
 function bind(m){
  const heroes=m.players.filter(p=>p.hero==='eyja');
  if(!heroes.length||!m[ashContact87])return;
  const kit=m.c.heroes.eyja;
  m.c.heroes={...m.c.heroes,eyja:{...kit,skills:kit.skills.map((s,i)=>i===2?{...s,range:travel,self:false,shape:'line',radius:width,aggro170:'area'}:s)}};
  const states=new Map(),control=new Map(heroes.map(p=>[p.id,p]));
  const base={};for(const k of ['skill','tick','attack','move','damage','snapshot','intent','summon'])base[k]=m[k];
  const riding=p=>{const a=p&&states.get(p.id);return a?.phase===3&&a.end>m.t+eps&&p.alive?a:null};
  const launch=(s,kind,from,to,x,z)=>m.emit({type:kind,from:from.id,to:to?.id,team:s.team,slot:2,hero:'eyja',x,z,ox:from.x,oz:from.z});
  function drop(s){
   const unit=s.lamb;
   if(!unit)return;
   unit.alive=false;unit.hp=unit.respawn=0;
   const i=m.units.indexOf(unit);if(i!==-1)m.units.splice(i,1);
   for(const u of m.units)if(u.target===unit.id){u.target=null;u.attackUntil=0}
   s.lamb=null;
  }
  function end(s){
   if(s.phase===3&&s.owner.alive&&!m.result)launch(s,'springOff125',s.owner,null,s.owner.x,s.owner.z);
   drop(s);states.delete(s.owner.id);
  }
  function usable(s){
   return inPlay(m,s.owner)&&s.owner.team===s.team&&!s.owner.court234?.body&&
    (s.phase===3||inPlay(m,s.lamb)&&s.lamb.team===s.team&&m.units.includes(s.lamb))&&
    (s.phase===1||s.end>m.t+eps);
  }
  function mount(s){
   const p=s.owner,u=s.lamb;
   if(!usable(s)||s.phase!==2||blocked(m,p)||p.root23>0||p.charm23?.t>0||!here(m,u.x,u.z))return false;
   launch(s,'springBoard125',p,null,u.x,u.z);
   m.cancelRecall(p,'行动中断');attackStop(m,p);
   p.dest=p.path=p.pathGoal=null;p.destStall=p.pathTime=0;p.input={x:0,z:0};
   p.x=u.x;p.z=u.z;p.face=u.face;p.anim='idle';p.animUntil=m.t;
   if(p.buffs.eyja0){delete p.buffs.eyja0;m.clearEyja149f?.(p,0)}
   s.phase=3;s.at=m.t;s.end=m.t+ride;s.volley=0;s.next=m.t+.05;s.inFlight=null;
   drop(s);return true;
  }
  m.skill=function(p,i,at,...args){
   if(p?.hero!=='eyja'||control.get(p.id)!==p)return base.skill.call(this,p,i,at,...args);
   const current=states.get(p.id);
   if(current){
    if(!usable(current)){end(current);if(i===2)return false}
    else if(current.phase===3)return false;
    else if(i===2)return mount(current);
   }
   if(i!==2)return base.skill.call(this,p,i,at,...args);
   if(blocked(m,p)||p.skillLv[2]<1||p.skillCd[2]>eps)return false;
   const way=trace(m,p,at);if(!way)return false;
   const accepted=base.skill.call(this,p,2,{x:way.x,z:way.z},...args);
   if(!accepted||!p.buffs.eyja2)return accepted;
   // Keep the original skill event, rank cost, talent cooldown roll, Q cancellation
   // and any legal modifiers. Do not keep the old 10 second attack steroid.
   delete p.buffs.eyja2;
   const rank=Math.min(3,p.skillLv[2])-1,power=m.artsPower160(p),amount=.25+.05*rank;
   const unit=m.add({id:'springLamb125-'+ ++m.seq,kind:'summon',role:'costLamb',name:'温泉“淘气包”',
    team:p.team,owner:p.id,springLamb125:true,noBounty149f:true,x:p.x,z:p.z,
    maxHp:Math.round(420+170*rank+.20*(m.hexNativeAttribute208?.(p,'maxHp')??p.maxHp)),ad:50+25*rank+.32*power,
    armor:22,mr:22,range:guard,speed:velocity,atkCd:1.15,cd:0,buffs:{},respawn:0});
   unit.anim='move';unit.face=way.dx>=0?1:-1;
   const s={owner:p,team:p.team,lamb:unit,phase:1,rank,amount,at:m.t,end:m.t+way.len/velocity,way,
      hits:new Set(),dash:120+70*rank+.85*power,stun:.75+.15*rank,fired:0,next:0};
   states.set(p.id,s);
   launch(s,'springRush125',unit,null,way.x,way.z);
   return true;
  };
  m.intent=function(id,c,...args){
   const p=control.get(id);
   if(p&&c&&riding(p)&&(c.type==='skill'||forbidden.has(c.type)))return false;
   return base.intent.call(this,id,c,...args);
  };
  m.attack=function(p,u,...args){
   if(p?.springLamb125||riding(p))return false;
   return base.attack.call(this,p,u,...args);
  };
  m.summon=function(p,...a){return !riding(p)&&base.summon.call(this,p,...a)};
  m.move=function(p,x,z,dt,speed,...a){
   if(p?.springLamb125)return false;
   const s=riding(p);
   if(!s)return base.move.call(this,p,x,z,dt,speed,...a);
   // The hero branch re-derives movement from p.speed even when a speed argument is supplied.
   const original=p.speed;
   try{p.speed=original*(1+s.amount);return base.move.call(this,p,x,z,dt,(speed??original)*(1+s.amount),...a)}
   finally{p.speed=original}
  };
  m.damage=function(p,u,n,art,real,...args){
   const s=riding(u);
   const result=base.damage.call(this,p,u,s&&!real&&p&&p!==u&&p.team!==u.team&&n>0?n*(1-s.amount):n,art,real,...args);
   return result;
  };

  function hit(s,u,n,kind,source,stun){
   const p=s.owner,life=u.hp,before=u.shield||0;
   const x=u.x,z=u.z;
   m.damage(p,u,n,true,false,2);
   if(u.hp>=life&&(u.shield||0)>=before)return;
   if(stun&&u.alive&&!u.boss23&&!u.objective)m.control23(u,'stun',stun);
   launch(s,kind,source,u,x,z);
  }
  // Re-evaluate the live, visible roster for each pulse. The guard keeps its original nearest-after-hero policy.
  const priority=u=>u.kind==='hero'?0:u.kind==='minion'?1:u.kind==='camp'||u.kind==='crab'?u.boss23||u.objective||u.epic163?2:3:4;
  function targets(p,center,r,volcano=false) {
   return m.enemies(p,r,center).filter(u=>ok(m,p,u)).sort((a,b)=>
     (volcano?priority(a)-priority(b):(b.kind==='hero')-(a.kind==='hero'))||dxz(a,center)-dxz(b,center)||(a.id<b.id?-1:a.id>b.id?1:0));
  }
  function advance(s) {
   const p=s.owner,u=s.lamb;
   if(s.phase===1){
    const a=s.way,len=Math.min(a.len,(m.t-s.at)*velocity);
    const prev=coords(u),x=a.x1+a.dx*len,z=a.z1+a.dz*len;
    const safe=here(m,x,z);
    if(safe){u.x=x;u.z=z}
    u.anim='move';u.animUntil=m.t+.06;
    for(const enemy of m.units.slice()){
      if(!ok(m,p,enemy)||s.hits.has(enemy.id)||lineDistance(enemy,prev,u)>width+eps)continue;
      s.hits.add(enemy.id);hit(s,enemy,s.dash,'springHit125',u,s.stun);
      if(!inPlay(m,p)||!inPlay(m,u))return;
    }
    if(safe&&len<a.len-eps)return;
    s.phase=2;s.at=m.t;s.end=m.t+wait;s.next=m.t+.32;s.x=u.x;s.z=u.z;
    u.anim='idle';u.animUntil=m.t;u.speed=0;
    launch(s,'springLand125',u,null,u.x,u.z);return;
   }
   if(s.phase===2){
    u.x=s.x;u.z=s.z;
    if(p.bot&&m.t>=s.at+.65&&(!blocked(m,p))&&targets(p,u,reach).length&&mount(s))return;
    if(u.stun>0||u.disarm23>0||u.timeEnd159F?.until>m.t||m.t+eps<s.next)return;
    const target=targets(p,u,guard)[0];if(!target){s.next=m.t+.1;return}
    s.next=m.t+u.atkCd;u.anim='attack';u.animUntil=m.t+.65;
    u.face=target.x>=u.x?1:-1;
    launch(s,'springBite125',u,target,target.x,target.z);
    s.bite={target,at:m.t+.33};return;
   }
   // 0.15s of flight. A lock is a unit reference, not a stale point or a transferable slot.
   // Each volley may hit a given unit once. Lost locks never spawn replacement hits.
   if(s.inFlight&&m.t+eps>=s.inFlight.at){
     const volley=s.inFlight;s.inFlight=null;
     for(const target of volley.list){
       if(!inPlay(m,p))break;
       if(ok(m,p,target)&&m.units.includes(target)&&m.visible(s.team,target))
         hit(s,target,volley.n,'springJet125',p,0);
     }
   }
   if(m.t+eps<s.next||s.volley>=10)return;
   const at=s.next+.15;
   s.volley++;s.next=s.at+.05+.5*s.volley;
   if(p.timeEnd159F?.until>m.t)return;
   const list=targets(p,p,reach,true).slice(0,4);
   if(list.length){
     s.inFlight={at,list,n:42+16*s.rank+.32*m.artsPower160(p)};
     for(const enemy of list)launch(s,'springFire125',p,enemy,enemy.x,enemy.z);
   }
  }
  m.tick=function(dt=.05){
   const t=this.t,ret=base.tick.call(this,dt);
   if(!states.size||this.t===t&&!this.result)return ret;
   for(const s of states.values()){
    if(!usable(s)){end(s);continue}
    const u=s.lamb;
    if(s.phase===2&&s.bite&&m.t+eps>=s.bite.at){
      const target=s.bite.target;s.bite=null;
      if(!u.stun&&!u.disarm23&&ok(m,s.owner,target)&&dxz(u,target)<=guard+eps&&m.visible(s.team,target))
        hit(s,target,u.ad,'springPop125',u,0);
    }
    if(usable(s))advance(s);
    if(!usable(s))end(s);
   }
   return ret;
  };
  m.snapshot=function(team,...args){
   const v=base.snapshot.call(this,team,...args);
   for(const row of v.units){
    if(row.visible===false||!row.alive)continue;
    if(row.kind==='hero'&&row.hero==='eyja'){
     const s=states.get(row.id),valid=s&&usable(s);
     if(valid&&s.phase===3)row.speed*=1+s.amount;
     if(!team||team===row.team||valid&&s.phase===3){
       row.spring125=valid?{phase:s.phase,start:s.at,end:s.end,rank:s.rank+1}:{phase:0};
     }
    }else if(row.kind==='summon'&&row.role==='costLamb'){
      for(const s of states.values())if(s.lamb?.id===row.id){
        row.spring125={phase:s.phase,start:s.at,end:s.end,face:s.lamb.face,dx:s.way.dx,dz:s.way.dz};
        row.anim=s.lamb.anim;row.face=s.lamb.face;break;
      }
    }
   }
   return v;
  };
 }
 ashFinishSolo87=function(reply,options){const ret=finish(reply,options);bind(battle);return ret};
 ashLocalUnit=function(u,units,side,now){
  const row=project(u,units,side,now);
  if(!u?.spring125||!row||!u.alive||u.visible===false||!units)return row;
  row.spring125=u.spring125;
  if(row.skill28&&u.hero==='eyja'&&side===u.team){
   const state=row.skill28,s=u.spring125;
   if(s.phase===2){state.delay[2]=0;state.cost[2]=0;state.recast|=4}
   if(s.phase===1)state.delay[2]=Math.max(.01,s.end-now);
   if(s.phase===3)for(let i=0;i<3;i++)state.delay[i]=Math.max(s.end-now,row.skillCd?.[i]||0);
  }
  return row;
 };
})()
;
// UNITY-MIG-33-126. Per-match tuning only, preserving LAN, recordings and shared catalog.
;(()=>{
 const balance=ashSoloBalance123, project=ashLocalUnit;
 ashSoloBalance123=function(config){
   balance(config);
   const hero=config.heroes.dionysus;
   if(!hero)return;
   const skills=hero.skills.slice(), q=skills[0];
   skills[0]={...q,range:16,desc:q.desc.replace(/(距离|长度|长)14/g,(_,prefix)=>prefix+'16')};
   const base={...hero.base,hp:820,ad:82,armor:26};
   config.heroes={...config.heroes,dionysus:{...hero,base,skills}};
 };
 ashLocalUnit=function(u,units,side,now){
   const row=project(u,units,side,now);
   if(row&&u?.hero==='dionysus'&&battle?.[ashContact87])
     row.dioReach126=battle.c.heroes.dionysus.skills[0].range;
   return row;
 };
})()
;
// UNITY-MIG-33-127. The regent's trial fallback still names items retired by the current shop.
// Restore the existing melee-fighter build for this bot only. Never hand it free gear or reveal its plan.
;(()=>{
 const balance=ashSoloBalance123;
 ashSoloBalance123=function(config){
   balance(config);
   if(!config.theresisTrial?.enabled||config.dukeTrial234?.enabled)return;
   const h=config.heroes.theresis;
   const buyable=new Set(config.items.filter(e=>!e.hidden160&&!e.needsSmite).map(e=>e.id));
   const valid=ids=>Array.isArray(ids)&&ids.length>0&&ids.every(id=>buyable.has(id));
   if(!h||valid(h.recommendedBuild149m))return;
   const kit=[config.heroes.skadi?.recommendedBuild149m,config.heroes.chen?.recommendedBuild149m].find(valid);
   if(kit)config.heroes={...config.heroes,theresis:{...h,recommendedBuild149m:kit.slice()}};
 };
})()
;
// UNITY-PC-256. Clone only edited fields: the lobby shares its catalog with non-solo and replay loaders.
function ashTuning256(c) {
 const roster = c.heroes={...c.heroes};
 c.pcOffline256=true;
 function edit(id,base,pairs) {
   const original=roster[id];
   if(!original)return;
   const update=text=>pairs.reduce((s,[a,b])=>s.split(a).join(b),text);
   const copy=sk=>({...sk,desc:update(sk.desc)});
   const h=roster[id]={...original,base:{...original.base,...base},
     skills:original.skills.map(copy),desc:original.desc.map(update)};
   if(original.extraSkill202)h.extraSkill202=copy(original.extraSkill202);
   return h;
 }
 edit('silence2',{},[['需要普攻指令，空A不恢复、移动时不普攻。','站定自动治疗受伤友方干员（含自身），普攻可指定目标，移动时暂停。']]);
 const knife=edit('crownslayer',{hp:1160,hpPer:88,ad:84,adPer:4.1,armor:32,mr:32},[
   ['24/28/32/36/40＋35%','28/33/38/43/48＋40%'],
   ['70/100/130/160/190＋80%','80/115/150/185/220＋90%'],
   ['15/20/25/30/35＋15%','18/23/28/33/38＋16%'],
   ['80/85/90/95/100%攻击力＋65%','85/90/95/100/105%攻击力＋73%'],
   ['200/350/500＋125%','230/400/570＋140%'],
   ['20/40/60/80/100＋75/85/95/105/115%攻击力＋35%','23/46/69/92/115＋80/90/100/110/120%攻击力＋40%']
 ]);
 if(knife)knife.solo256={
   bonus:[28,33,38,43,48],bonusRatio:.4,
   close:[80,115,150,185,220],closeRatio:.9,stack:[18,23,28,33,38],stackRatio:.16,
   jump:[.85,.9,.95,1,1.05],jumpBonus:.73,
   smoke:[230,400,570],smokeAP:1.4,
   edge:[23,46,69,92,115],edgeRatio:[.8,.9,1,1.1,1.2],edgeBonus:.4
 };
 const candle=edit('viviana',{hp:1270,hpPer:95,ad:78,adPer:4.2,armor:35,mr:33},[
   ['10/15/20/25/30+7%','12/18/24/30/36+8%'],
   ['60/85/110/135/160+35%','70/100/130/160/190+40%'],
   ['20/24/28/32/36+50%','24/29/34/39/44+58%'],
   ['200/300/400+80%','230/345/460+90%']
 ]);
 if(candle){
   const v=candle.mechanics196;
   candle.mechanics196={...v,base:{...v.base,...candle.base},
     q:{...v.q,damage:[12,18,24,30,36],ap:.08,finalDamage:[70,100,130,160,190],finalAP:.40},
     e:{...v.e,magicTotal:[24,29,34,39,44],magicAP:.58},
     r:{...v.r,damage:[230,345,460],ap:.90}};
 }
}

;(()=>{
 const balance=ashSoloBalance123,local=ashLocalUnit;
 ashSoloBalance123=function(c){balance(c);ashTuning256(c);};
 ashLocalUnit=function(u,units,side,now){
  const row=local(u,units,side,now);
  if(row && u?.hero==='silence2' && u.team===side && battle?.c?.pcOffline256 && u.silence1512?.qRemaining>0)
    row.healing128=true;
  return row;
 };
})()
"; } }
#endif
