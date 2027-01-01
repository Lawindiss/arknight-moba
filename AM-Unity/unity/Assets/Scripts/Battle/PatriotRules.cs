// Generated from game/patriot/patriot.js
namespace AshLan {
    internal static class PatriotRules {
        internal const string Source=@"// PC rules. Match creation, levels, seats and unlocks belong to the normal game.
;(() => {
 'use strict';
 const project=ashLocalUnit;
 const dist2=(a,b)=>Math.hypot(a.x-b.x,a.z-b.z),pos=a=>({x:a.x,z:a.z});
 const dir=(p,t)=>{
   const x=t.x-p.x,z=t.z-p.z,l=Math.hypot(x,z);
   return l>.01?{x:x/l,z:z/l}:{x:p.team==='A'?.7071:-.7071,z:p.team==='A'?.7071:-.7071};
 };
 const at=(o,d,l)=>({x:o.x+d.x*l,z:o.z+d.z*l});
 const inside=(o,d,q,len,r,back=0)=>{
   const x=q.x-o.x,z=q.z-o.z,t=x*d.x+z*d.z;
   return t>=-back&&t<=len+.0001&&Math.abs(x*d.z-z*d.x)<=r;
 };
 const building=u=>u.kind==='tower'||u.kind==='base';
 const enabled=p=>p?.kind==='hero'&&p.hero==='patriot';
 const controlled=(m,p)=>p.stun>0||p.silence23>0||p.suppress23>0||p.air149y?.until>m.t||
     p.timeEnd159F?.until>m.t||p.shop160?.stasis>m.t||p.charm23?.t>0||p.root23>0;
 const valid=(m,p,u)=>u.alive&&u.team!==p.team&&!building(u)&&!u.chess23&&
     !m.schwarzUntargetable149m?.(u)&&!(u.shop160?.stasis>m.t)&&!(u.timeEnd159F?.until>m.t);
 const emit=(m,p,phase,d,extra={})=>m.emit({type:'north',from:p.id,hero:'patriot',phase,x:p.x,z:p.z,
     dirX:d?.x||0,dirZ:d?.z||0,slot:-1,...extra});
 const stun=(m,p,u,t)=>{
   if(!valid(m,p,u)||u.buffs?.unstoppable?.t>0)return;
   u.stun=Math.max(u.stun||0,t);m.recordHeroDebuff170?.(p,u,t,1);
 };
 const stop=p=>{p.target=null;p.autoAttackChase200=null;p.attackUntil=0;p.input={x:0,z:0};p.dest=p.path=p.pathGoal=null;};
 const cd=(p,i,r)=>[10-r*.75,11-r,34-r*5][i]*100/(100+(p.haste||0));
 // Full damage keeps the original cadence. The last half second is aim time only.
 const fullPower=2,throwLimit=2.5,guardCount=4;
 const ratio=(m,s)=>s.channel==='throw'?Math.min(1,Math.max(0,(m.t-s.begin)/fullPower)):0;
 const paint=(m,p,name,d,duration)=>{
    const s=p.north;s.action=name;s.last=m.t;s.until=m.t+duration;s.aim=d;
    p.face=(Math.abs(d.z)>.001?d.z:d.x)>=0?1:-1;
    p.anim='attack';p.animUntil=s.until;
 };
 function cancelSwing(m,p){
    const a=p.attack188;
    if(a?.phase==='windup'){
       a.phase='cancelled';a.reason='skill';a.cancelledAt=m.t;p.attackMoveUntil153=0;
       m.emit({type:'attackCancel188',from:p.id,attack188Id:a.id,reason:'skill',x:p.x,z:p.z});
    }
 }
 // Sample the *entire* corridor. A blocked end point never snaps sideways through
 // another obstacle. A traversed gap includes the unit clearance on both sides.
 function dashPath(m,p,d){
   const points=[pos(p)],limit=13;
   let start=-1;
   for(let i=1;i<=65;i++){
     const t=i*.2,q=at(p,d,t);
     if(!m.nav.inside149h(q.x,q.z))break;
     if(!m.nav.walkClear24(q.x,q.z)){
       if(start<0)start=t;
       if(t-start>5.2)break;
       continue;
     }
     if(start>=0&&t-start>5.2)break;
     start=-1;points.push(q);
   }
   return points;
 }
 function field(m,p){
    const s=p.north;
    if(!p.alive||s.aura<=m.t)return;
    for(const u of m.units){
       if(valid(m,p,u)&&dist2(u,p)<=11){
          if(!u.northFracture&&u.kind==='hero')m.recordHeroDebuff170?.(p,u,.2,1);
          u.northFracture=s.fracture;
       }
    }
 }
 function command(m,p,r){
    const s=p.north;
    s.channel='';s.action='call';s.last=m.t;s.until=m.t+.48;
    s.charges=Math.min(3,s.charges+2);s.orderEnd=m.t+10;s.reduction=.06+.01*r;
    for(const old of s.guards){old.alive=false;old.hp=0;}
    s.guards=[];
    for(let i=0;i<guardCount;i++){
       const angle=(p.team==='A'?Math.PI*.25:Math.PI*1.25)+i*Math.PI*2/guardCount;
       const offset={x:Math.cos(angle),z:Math.sin(angle)};
       const pt=spawnPoint(m,p,offset);
       const hp=Math.round(p.maxHp*(.21+.025*r)+85+40*r);
       s.guards.push(m.add({id:'north-'+p.id+'-'+(++s.nextId),name:'游击队盾卫组长',kind:'summon',
           team:p.team,owner:p.id,northGuard:true,offset,number:i,level:p.level,...pt,maxHp:hp,ad:Math.round(p.ad*(.39+r*.05)+12),
           armor:p.armor*.55,mr:p.mr*.55,range:4.2,atkCd:1.25,cd:.24+i*.11,speed:Math.max(15,p.speed*1.25),
           respawn:0,noBounty149f:true,items:[],buffs:{},guardEnd:s.orderEnd}));
    }
    emit(m,p,'guards',s.aim,{slot:2,radius:4.6});
 }
 function spawnPoint(m,p,d){
    for(let l=5.35;l>.5;l-=.32){
       const q=at(p,d,l);
       if(m.nav.walkClear24(q.x,q.z)&&m.nav.walkLine24(p,q))return q;
    }
    return pos(p);
 }
 function guardStep(m,p,g,dt){
    if(!g.alive)return;
    if(g.stun>0||g.suppress23>0){g.guardTarget=null;g.guardAttack=0;return;}
    // The 1.7 s shield animation makes contact at 0.933 s. Retiming its
    // contact to simulation tick 8 keeps the impact, damage and SFX aligned.
    if(g.guardTarget){
       const foe=m.units.find(w=>w.id===g.guardTarget);
       if(!foe||!valid(m,g,foe)){g.guardTarget=null;g.guardAttack=0;return;}
       face(foe);
       if(m.t<g.guardAttack+.4-1e-6)return;
       g.guardTarget=null;
       if(dist2(g,foe)<=g.range+.75&&m.nav.walkLine24(g,foe)){
          m.damage(g,foe,g.ad,false,false,null);
          emit(m,g,'bash',g.guardDir,{to:foe.id,x:foe.x,z:foe.z});
       }
       return;
    }
    if(g.guardAttack>0&&m.t<g.guardAttack+.60)return;
    const home=spawnPoint(m,p,g.offset),enemies=m.enemies(g,6.8).filter(u=>valid(m,g,u)&&dist2(u,p)<=10)
      .sort((a,b)=>Number(b.kind==='hero')-Number(a.kind==='hero')||dist2(a,g)-dist2(b,g));
    const u=enemies[0],remain=dist2(home,g);
    // Four separate faces of the guard line. Keep an even arc rather than
    // steering the whole squad to a single pixel on the engaged opponent.
    const flank=u&&at(u,g.offset,3.45),pivot=u&&dist2(g,p)<11&&dist2(flank,p)<10.8&&
       m.nav.walkClear24(flank.x,flank.z)&&m.nav.walkLine24(g,flank)?flank:null;
    function face(w){if(w){g.guardDir=dir(g,w);g.face=g.guardDir.z<0?-1:1;}}
    if(u&&dist2(u,g)<=g.range+.35&&m.nav.walkLine24(g,u)){
       if(g.cd<=.001){
          g.cd=g.atkCd;g.anim='attack';g.animUntil=m.t+.73;g.guardAttack=m.t;
          g.guardTarget=u.id;face(u);
       }
       else if(pivot&&g.cd<.85&&dist2(pivot,g)>.72){
          m.move(g,pivot.x,pivot.z,dt,g.speed*.58);face(u);
       }
    } else if(remain>.55||u){
       const target=u&&remain<7?(pivot||u):home;
       if(remain>18){g.x=home.x;g.z=home.z;}
       else if(!m.nav.walkLine24(g,target))m.navigate(g,target,dt);
       else m.move(g,target.x,target.z,dt,g.speed);
    }
 }
 function guards(m,p,dt){
    const s=p.north;
    if(!p.alive||m.t>=s.orderEnd-1e-6){
       for(const g of s.guards){g.alive=false;g.hp=0;}
    }
    for(const g of s.guards)guardStep(m,p,g,dt);
    if(s.guards.some(g=>!g.alive)){
       for(const g of s.guards)if(!g.alive)emit(m,g,'depart',g.guardDir,{to:p.id});
       s.guards=s.guards.filter(g=>g.alive);
    }
 }
 function interrupt(m,p){
    const s=p.north;
    if(!s.channel)return;
    p.skillCd[2]=s.fullCD*.5;s.channel='';s.until=m.t;s.action='';
    emit(m,p,'cancel',s.aim,{slot:2});
 }
 // Half width in map units. The preview, charging strip and ground wake
 // in NorthEffects use the identical extent. No extra range on either end.
 const spearHalf = 3.6;
 // Use swept travel time, not unit registration order, for same-tick pierces.
 const spearTargets=new Set(['hero','minion','camp','crab','summon','construct','sentry','hexKnight206']);
 const spearTarget=(m,p,u)=>spearTargets.has(u.kind)&&valid(m,p,u);
 function spearContact(b,u,until){
    const x=u.x-b.o.x,z=u.z-b.o.z,proj=x*b.d.x+z*b.d.z,cross=x*b.d.z-z*b.d.x;
    const previous=b.trace.get(u.id);
    if(previous){
       const dx=proj-previous.proj,dz=cross-previous.cross;
       const start=previous.proj-b.distance,relative=(until-b.distance)-dx;
       const oldCross=previous.cross;
       previous.proj=proj;previous.cross=cross;
       // Skip the swept segment across a blink. The landing point can still be hit.
       if(dx*dx+dz*dz<=2.6*2.6 && relative>.00001 && start>=0 && start<=relative){
          const t=start/relative;
          if(Math.abs(oldCross+dz*t)<=spearHalf+.00001)return t;
       }
    }else b.trace.set(u.id,{proj,cross});
    if(proj<Math.max(-.12,b.distance-.35)||proj>until+.0001||Math.abs(cross)>spearHalf+.00001)return -1;
    return Math.max(0,Math.min(1,(proj-b.distance)/Math.max(.00001,until-b.distance)));
 }
 function release(m,p,d){
    const s=p.north,t=ratio(m,s),reach=23+25*t,r=s.r;
    s.channel='';s.lock=m.t+.32;
    p.skillCd[2]=s.fullCD;
    const trace=new Map();
    for(const u of m.units)if(spearTarget(m,p,u)){
       const x=u.x-p.x,z=u.z-p.z;
       trace.set(u.id,{proj:x*d.x+z*d.z,cross:x*d.z-z*d.x});
    }
    s.spears.push({o:pos(p),d,reach,damage:p.ad*(2.30+.45*r)*(1+t),distance:0,struck:new Set(),heroHits:0,pending:[],paid:false,trace});
    paint(m,p,'release',d,.67);
    emit(m,p,'throw',d,{slot:2,radius:reach,n:t});
    return true;
 }
 function missiles(m,p,dt){
    const s=p.north;
    for(const b of s.spears){
       const until=Math.min(b.reach,b.distance+dt*62);
       const hits=b.pending;
       hits.length=0;
       for(const u of m.units){
          if(b.struck.has(u.id))continue;
          if(!spearTarget(m,p,u)){b.trace.delete(u.id);continue;}
          const t=spearContact(b,u,until);
          if(t>=0)hits.push({u,t});
       }
       if(hits.length>1)hits.sort((a,c)=>a.t-c.t || b.trace.get(a.u.id).proj-b.trace.get(c.u.id).proj ||
          (a.u.id<c.u.id?-1:a.u.id>c.u.id?1:0));
       for(const hit of hits){
          const u=hit.u;
          if(b.struck.has(u.id)||!spearTarget(m,p,u))continue;
          b.struck.add(u.id);
          const hero=u.kind==='hero'&&!u.dummy&&!u.trainingDummy176;
          const rate=hero?Math.max(40,100-15*b.heroHits++)*.01:1;
          m.damage(p,u,b.damage*rate,false,false,2);
          if(u.alive)stun(m,p,u,1.2);
          emit(m,p,'pierce',b.d,{slot:2,n:hero?1:-1,x:u.x,z:u.z,to:u.id});
          if(hero&&!b.paid&&!u.alive&&u.deathCredit170?.killer===p.id){
             p.skillCd[2]=Math.max(0,p.skillCd[2]-8);b.paid=true;emit(m,p,'refund',b.d,{slot:2});
          }
       }
       hits.length=0;
       b.distance=until;
    }
    if(s.spears.length)s.spears=s.spears.filter(b=>b.distance<b.reach);
 }
 function cast(m,p,i,point){
    const s=p.north;
    if(s.thinking||!Number.isInteger(i)||i<0||i>2||!p.skillLv[i]||!p.alive||m.result||controlled(m,p)||s.dash||s.lock>m.t+1e-6)return false;
    const aimed=point&&Number.isFinite(point.x)&&Number.isFinite(point.z);
    if(s.channel){
       if(i!==2||s.channel!=='throw'||m.t<s.begin+.14)return false;
       return release(m,p,aimed?dir(p,point):s.aim);
    }
    const sk=m.c.heroes.patriot.skills[i],r=p.skillLv[i]-1;
    if((s.destroy||i===1)&&!aimed||p.skillCd[i]>1e-6||p.mp<sk.mana)return false;
    const d=aimed?dir(p,point):dir(p,p),path=i===1?dashPath(m,p,d):null;
    if(i===1&&path.length<3)return false;
    cancelSwing(m,p);m.cancelRecall(p,'施放技能');
    p.mp-=sk.mana;p.skillCd[i]=cd(p,i,r);
    if(i===0){
       s.lock=m.t+.24;
       if(!s.destroy){
          s.aura=m.t+5;s.fracture=.2+.03*r;
          field(m,p);paint(m,p,'raise',d,.78);emit(m,p,'aura',d,{slot:0,radius:11});
       }else{
          paint(m,p,'thrust',d,.54);
          s.stroke={o:pos(p),d,power:p.ad*(1.45+.2*r),at:m.t+.15};
          emit(m,p,'thrust',d,{slot:0,radius:15});
       }
    }else if(i===1){
       // Only an accepted dash consumes its cost and grants one charge, even if it hits nobody.
       s.charges=Math.min(3,s.charges+1);
       stop(p);
       const o=pos(p),last=path[path.length-1],len=dist2(o,last),dur=Math.max(.16,len/39);
       s.dash={o,d,path,len,dur,start:m.t,last:0,touched:new Set(),r,power:p.ad*(1.05+.15*r)};
       paint(m,p,'dash',d,dur);
       emit(m,p,'rush',d,{slot:1,radius:len,n:dur});
    }else{
       stop(p);s.fullCD=cd(p,i,r);s.r=r;s.begin=m.t;
       if(s.destroy){
          s.channel='throw';p.skillCd[2]=0;paint(m,p,'hold',d,throwLimit);emit(m,p,'charge',d,{slot:2});
       }else{
          s.channel='order';paint(m,p,'standard',d,.60);emit(m,p,'order',d,{slot:2});
       }
    }
    return true;
 }
 function dash(m,p){
    const s=p.north,b=s.dash,elapsed=m.t-b.start,t=Math.min(1,elapsed/b.dur);
    const posn=t*b.len;
    while(b.last+1<b.path.length&&dist2(b.o,b.path[b.last+1])<=posn+.001)b.last++;
    const pt=b.path[b.last];p.x=pt.x;p.z=pt.z;
    for(const u of m.units){
       if(b.touched.has(u.id)||!valid(m,p,u)||!inside(b.o,b.d,u,posn+.8,2.4,1))continue;
       b.touched.add(u.id);m.damage(p,u,b.power,false,false,1);stun(m,p,u,.65);
       emit(m,p,'crash',b.d,{to:u.id,x:u.x,z:u.z,slot:1});
    }
    if(t>=.99999){
       s.dash=null;s.destroy=!s.destroy;s.lock=m.t;
       s.plate=Math.round(p.maxHp*(.08+.01*b.r)+40+15*b.r);s.plateEnd=m.t+2.5;
       m.stats(p);paint(m,p,'shift',b.d,.11);
       emit(m,p,s.destroy?'offense':'defense',b.d,{slot:1,n:s.plate});
       // Only replay a fresh player command. Re-check a chase target at
       // arrival so a death, a cloak or a lost target can never retarget it.
       const c=b.buffer;
       if(c&&p.alive&&!p.bot&&!m.result&&!controlled(m,p)){
          if(c.type!=='attack'||!c.target||m.units.some(u=>u.id===c.target&&u.alive&&u.team!==p.team&&m.visible(p.team,u)))m.intent(p.id,c);
       }
    }
 }
 function strike(m,p,b){
    for(const u of m.units){
       if(!valid(m,p,u)||!inside(b.o,b.d,u,15,2.1,.12))continue;
       const length=(u.x-b.o.x)*b.d.x+(u.z-b.o.z)*b.d.z;
       const tip=length>=10;
       m.damage(p,u,b.power*(tip?1.5:length<5?.70:1),false,false,0);
       if(tip)stun(m,p,u,.8);
       emit(m,p,tip?'point':'haft',b.d,{slot:0,x:u.x,z:u.z,to:u.id});
    }
 }
 function install(m){
    const base={};
    for(const n of ['skill','damage','stats','tick','move','visionSources','equipmentResist160','attack','skadiAbsorb210','snapshot','intent','ai'])base[n]=m[n];
    const list=m.players.filter(enabled);
    for(const p of list) p.north={charges:1,ready:m.t+6,stacks:0,credit:0,plate:0,plateEnd:0,orderEnd:0,guards:[],nextId:0,
        reduction:0,aura:0,fracture:0,spears:[],action:'',channel:'',begin:0,until:0,last:0,aim:dir(p,p),lock:0,destroy:false};
    m.stats=function(p){
       const result=base.stats.apply(this,arguments);
       if(!p.north)return result;
       const s=p.north,f=s.destroy?.75:1.25;
       p.ad=(p.ad+s.stacks*5)*(s.destroy?1.30:1);
       p.armor*=f;p.mr*=f;
       return result;
    };
    for(const p of list)m.stats(p);
    m.equipmentResist160=function(source,u,magic){
       const resist=base.equipmentResist160.apply(this,arguments);
       return !magic&&u?.northFracture&&resist>0?resist*(1-u.northFracture):resist;
    };
    m.skadiAbsorb210=function(u,n){
       if(u.north?.plate>0&&!this.surtrForceDeath170){
          const absorbed=Math.min(u.north.plate,n);
          u.north.plate-=absorbed;return absorbed;
       }
       return base.skadiAbsorb210.apply(this,arguments);
    };
    m.damage=function(p,u,n,magic=false,pure=false,slot=null,...rest){
       const s=p?.north,v=u?.north;
       if(v&&!pure&&v.guards.length)n*=1-v.guards.filter(g=>g.alive).length*v.reduction;
       const proc=s&&s.charges>0&&p.alive&&u?.alive&&u.team!==p.team&&!magic&&!pure&&slot===null&&
          !building(u)&&p.oldBasic154?.primary===u&&!s.processing;
       const before=proc?u.hp+(u.shield||0)+(v?.plate||0):0,seq=this.eventSeq;
       if(proc){s.processing=true;n*=1.55;}
       let ret;
       try{ret=base.damage.call(this,p,u,n,magic,pure,slot,...rest);}
       finally{if(proc)s.processing=false;}
       if(proc&&(u.hp+(u.shield||0)+(v?.plate||0)<before||this.events.some(e=>e.id>seq&&e.type==='hit'&&e.from===p.id&&e.to===u.id&&(e.n>0||e.absorbed171>0)))){
           s.lastStrikeId=p.attack188?.id||0;
          s.charges--;if(!s.charges)s.ready=this.t+6;
          const gained=this.heal(p,.04*p.maxHp,p,'ability');
          if(gained>=1)this.emit({type:'passiveHeal',from:p.id,to:p.id,n:Math.round(gained),x:p.x,z:p.z});
          emit(this,p,'guerrilla',dir(p,u),{to:u.id,x:u.x,z:u.z});
       }
       // The core is the sole owner of kill and assist credit, including tower, minion and summon finishes.
       if(u?.kind==='hero'&&!u.alive)for(const who of list)credit(this,who);
       return ret;
    };
    const battleEmit=m.emit;
    m.emit=function(e){
       if(e?.type==='attack'&&!e.silent&&e.hero==='patriot'){
           const src=list.find(v=>v.id===e.from);
           if(src&&e.to&&Number.isFinite(e.x)&&Number.isFinite(e.z)){
               e.northSwing=true;e.originX=src.x;e.originZ=src.z;e.northRage=src.north.destroy;
               const swing=e.attack188Id||src.attack188?.id;
               e.northStrong=!!(swing&&swing===src.north.lastStrikeId);
           }
       }
       return battleEmit.apply(this,arguments);
    };
    m.skill=function(p,i,pt){return p?.north?cast(this,p,i,pt):base.skill.apply(this,arguments);};
    m.attack=function(p,u){
       const s=p?.north;
       if(s&&(s.channel||s.dash||s.lock>this.t))return false;
       const ok=base.attack.apply(this,arguments);
       // A new attack owns the rig as soon as its real windup starts. A
       // lingering stance swap must never consume the next attack animation.
       if(s&&ok&&p.attack188?.phase==='windup'&&s.until>this.t){s.until=this.t;s.action='';}
       return ok;
    };
    m.intent=function(id,c){
       const p=this.players.find(u=>u.id===id),s=p?.north;
       if(s){
          if(c?.type==='northAim'){
             if(s.channel!=='throw'||!Number.isFinite(c.x)||!Number.isFinite(c.z)||!p.alive)return false;
             s.aim=dir(p,c);p.face=s.aim.z<0?-1:1;return true;
          }
          if(s.dash&&['move','moveTo','attack'].includes(c?.type)){
              if(!p.alive||p.bot||this.result)return false;
              if(c.type==='attack'){
                if(c.target&&!this.units.some(u=>u.id===c.target&&u.team!==p.team&&u.alive&&this.visible(p.team,u)))return false;
                if(!c.autoAttack199&&(!Number.isFinite(c.p?.x)||!Number.isFinite(c.p?.z)))return false;
              }else{
                if(!Number.isFinite(c.x)||!Number.isFinite(c.z))return false;
                if(c.type==='moveTo'&&dist2(p,c)<.03){s.dash.buffer=null;return true;}
              }
              s.dash.buffer={...c,p:c.p?pos(c.p):undefined};
              return true;
           }
          if((s.dash||s.channel)&&['summon','attack','recall','heal','activate','item160'].includes(c?.type))return false;
       }
       return base.intent.apply(this,arguments);
    };
    m.move=function(p,x,z,dt,speed=p.speed||7,...extra){
       const s=p?.north;if(s?.dash||s?.channel==='order')return false;
       const factor=(s?1+.40*ratio(this,s):1)*(p.northFracture?.84:1);
       if(factor===1)return base.move.apply(this,arguments);
       // Core navigation recomputes hero speed from the unit, ignoring the caller's speed.
       // Scope the modifier to this move so equipment and subsequent ticks never accumulate it.
       if(p.kind!=='hero')return base.move.call(this,p,x,z,dt,speed*factor,...extra);
       const saved=p.speed;
       p.speed=saved*factor;
       try{return base.move.call(this,p,x,z,dt,speed*factor,...extra);}
       finally{p.speed=saved;}
    };
    m.visionSources=function(team){
       let sources=base.visionSources.apply(this,arguments);
       for(const p of list)if(p.alive&&p.team===team&&p.north.channel==='throw'){
          sources=sources.slice();sources.push({x:p.x,z:p.z,r:26+24*ratio(this,p.north),kind:'hero',detectR:0});
       }
       return sources;
    };
    m.ai=function(p,dt){
       if(!p?.north)return base.ai.apply(this,arguments);
       const me=this.players.filter(v=>v.team!==p.team && v.alive && this.visible(p.team,v))
                .sort((a,b)=>dist2(p,a)-dist2(p,b))[0];
       const s=p.north;
       if(s?.channel||s?.dash){
          if(s.channel==='throw'&&me?.alive&&this.visible(p.team,me))s.aim=dir(p,me);
          return;
       }
       if(s){
          const foe=me?.alive&&this.visible(p.team,me)?me:null;
          if(foe&&this.t>(s.think||0)){
             s.think=this.t+.26;
             const l=dist2(p,foe);
             if(s.destroy&&l>14&&l<26&&cast(this,p,2,foe))return;
             if(!s.destroy&&l<11&&!s.guards.length&&cast(this,p,2,foe))return;
             if(l<=(s.destroy?15:10)&&cast(this,p,0,foe))return;
             if(l<16&&l>5&&cast(this,p,1,foe))return;
          }
          // Use stock lane navigation, retreat and shopping, never generic auto casts.
          s.thinking=true;
          try{return base.ai.apply(this,arguments);}finally{s.thinking=false;}
       }
       return base.ai.apply(this,arguments);
    };
    m.tick=function(dt=.05){
       if(this.result)return;
       for(const u of this.units)if(u.northFracture)delete u.northFracture;
       for(const p of list){
          if(p.north.channel&&controlled(this,p))interrupt(this,p);
          field(this,p);
       }
       const result=base.tick.call(this,dt);
       for(const p of list){
          const s=p.north;
          credit(this,p);
          if(!s.charges&&this.t+1e-5>=s.ready)s.charges=1;
          if(this.t>=s.plateEnd-1e-6)s.plate=0;
          if(!p.alive){
            if(s.channel)interrupt(this,p);
            if(s.destroy){s.destroy=false;this.stats(p);}
            s.aura=s.lock=s.plate=s.until=0;s.stroke=s.dash=null;
          }else{
            if(s.channel&&controlled(this,p))interrupt(this,p);
            if(s.channel==='order'&&this.t>=s.begin+.6-1e-6)command(this,p,s.r);
            if(s.channel==='throw'&&this.t>=s.begin+throwLimit-1e-6)release(this,p,s.aim);
            if(s.dash)dash(this,p);
            if(s.stroke&&this.t>=s.stroke.at-1e-6){strike(this,p,s.stroke);s.stroke=null;}
          }
          missiles(this,p,dt);guards(this,p,dt);
       }
       if(this.units.some(u=>u.northGuard&&!u.alive))this.units=this.units.filter(u=>!u.northGuard||u.alive);
       return result;
    };
    m.snapshot=function(){
       const snap=base.snapshot.apply(this,arguments);
       for(const row of snap.units){
          const p=this.units.find(u=>u.id===row.id),s=p?.north;
          if(s){
             row.shield=(row.shield||0)+s.plate;
             row.north={destroy:s.destroy,charges:s.charges,stacks:s.stacks,ready:s.ready,plate:s.plate,plateEnd:s.plateEnd,
                guards:s.guards.filter(g=>g.alive).length,reduction:s.reduction,orderEnd:s.orderEnd,aura:s.aura,
                channel:s.channel,begin:s.begin,throwLimit,fullPower,action:s.until>this.t?s.action:'',last:s.last,until:s.until,dx:s.aim.x,dz:s.aim.z};
          }
          if(p?.northGuard){row.northGuard=true;row.guardEnd=p.guardEnd;row.guardAttack=p.guardAttack||0;row.guardX=p.guardDir?.x||0;row.guardZ=p.guardDir?.z||0;row.owner=p.owner;}
          if(p?.northFracture)row.northFracture=p.northFracture;
       }
       return snap;
    };
 }
 function credit(m,p){
    const s=p.north,amount=(p.kills||0)+(p.assists||0);
    if(amount<=s.credit)return;
    const count=Math.min(8,s.stacks+amount-s.credit);s.credit=amount;
    if(count>s.stacks){s.stacks=count;m.stats(p);emit(m,p,'stack',null,{n:count});}
 }
 const beginPC=ashBeginLayer92;
 ashBeginLayer92=function(options,standard92,entry103){
    const result=beginPC.apply(this,arguments);
    if(battle?.players?.some(enabled) && !battle.northInstalled2511){
       install(battle);
       battle.northInstalled2511=true;
    }
    return result;
 };
 ashLocalUnit=function(u,units,side,now){
    const row=project(u,units,side,now);
    if(row&&u){
       if(u.north){
          row.north=u.north;
          if(row.skill28&&u.north.channel==='throw'){row.skill28.recast|=4;row.skill28.cost[2]=0;row.skill28.delay[2]=0;}
       }
       if(u.northGuard){row.northGuard=true;row.ownerId=u.owner;row.guardEnd=u.guardEnd;row.guardAttack=u.guardAttack;row.guardX=u.guardX;row.guardZ=u.guardZ;}
       if(u.northFracture)row.northFracture=u.northFracture;
    }
    return row;
 };
})();
";
    }
}
