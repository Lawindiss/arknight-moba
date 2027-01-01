#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
namespace AshLan
{
    internal static class EpicCombat258
    {
        internal const string Source=@";(function epicEncounters258(){
  // Install on a local match only. Rooms, imported replays, trials and ordinary camps
  // retain the original prototype. Source clocks and rewards stay in the core.
  const finish=ashFinishSolo87;
  const small={
    fire:{mul:1.60,angle:88,burn:.20},
    earth:{mul:1.52,angle:94,root:.55},
    water:{mul:1.50,angle:96,heal:.022,slow:1.2,pct:.24},
    ice:{mul:1.55,angle:100,slow:2,pct:.48},
    electric:{mul:1.66,angle:106,stun:.28}
  };
  const large={
    bossIshar:[
      {animation:'Attack_02',shape:'cone',range:15,angle:Math.PI*.58,hit:.60,duration:1.14,mul:1,magic:true},
      {animation:'Attack_02',shape:'cone',range:17,angle:Math.PI*.80,hit:1.10,duration:1.68,mul:1.58,magic:true,stun:.65}],
    bossSui:[
      {animation:'Attack',shape:'cone',range:15,angle:Math.PI*.72,hit:.65,duration:1.65,mul:1,magic:false},
      {animation:'Skill_1',shape:'disc',range:16,radius:6.4,hit:1,duration:1.70,mul:1.8,magic:false,slow:1.3,pct:.33}],
    bossSami:[
      {animation:'Attack',shape:'line',range:15,width:5.6,hit:.65,duration:1.55,mul:1,magic:true},
      {animation:'Skill_02',shape:'line',range:19,width:7.4,hit:.90,duration:1.40,mul:1.6,magic:true,root:.45,slow:1.8,pct:.4}]
  };
  const bolt={animation:'A_Attack',shape:'bolt',range:13,hit:.60,duration:1.10};
  for(const spec of Object.values(small)){
    Object.assign(spec,{animation:'A_Skill_1',shape:'cone',range:14.5,hit:.85,duration:1.50,magic:true});
    spec.angle*=Math.PI/180;
  }
  // One classic move alternates with the elemental move in each encounter.
  // The transformed boss has a three-target attack, not a named spell.
  const canon={
    dragon:   {skill:'gift',  animation:'A_Skill_2',     shape:'disc', range:14.5,radius:4.7,hit:.80,duration:1.85},
    bossSui:  {skill:'breath',animation:'Skill_3_Start', shape:'line', range:19,  width:10,  hit:1,  duration:3.25,repeat:4,interval:.5},
    bossIshar:{skill:'tide',  animation:'Attack_02',     shape:'locks',range:16,             hit:.75,duration:1.4,marks:3},
    bossSami: {skill:'surge', animation:'Skill_01_Begin',shape:'locks',range:17,             hit:.80,duration:2.45,marks:1,repeat:4,interval:.40}
  };
  const inReach=(m,u,c,v)=>v?.alive&&Math.hypot(v.x-c.x,v.z-c.z)<=c.range+1e-8&&m.neutralLegal170(u,v);
  function lock258(m,u,c,spec,v){
    const cap=spec.marks+(spec.skill==='surge'&&u.hp<.5*u.maxHp?1:0);
    const d=t=>Math.hypot(t.x-c.x,t.z-c.z);
    const targets=[v];
    if(cap>1){
      const others=m.units.filter(q=>q!==v&&inReach(m,u,c,q)).sort((a,b)=>
        (b.kind==='hero')-(a.kind==='hero')||d(a)-d(b)||(a.id<b.id?-1:a.id>b.id?1:0));
      targets.push(...others.slice(0,cap-1));
    }
    // Keep references local. Snapshots may only reveal currently visible marks.
    Object.defineProperty(c,'locks258',{value:targets});
  }
  function cinder258(m,u,c,life){
    const zone=u.cinder258={tx:c.tx,tz:c.tz,radius:c.radius,started:m.t,end:m.t+3.18};
    for(let i=1;i<=3;i++)m.pending13.push({at:zone.started+i-1e-8,run:()=>{
      // A hazard survives the following basic attack, but never a reset or a new life.
      if(u.cinder258!==zone||!u.alive||u.spawnVersion163!==life||u.returning163||
          !u.engaged170||m.trainingState176?.controls?.jungle===false||!m.neutralTarget170(u))return;
      const n=m.units.length;
      for(let j=0;j<n;j++){
        const target=m.units[j];
        if(!target.alive||!m.neutralShape170(c,target)||!m.neutralLegal170(u,target))continue;
        m.damageOverTime(u,target,u.ad*.20,true,false,null);
        if(!u.alive||u.cinder258!==zone||u.spawnVersion163!==life)return;
      }
    }});
    m.pending13.push({at:zone.end,run:()=>{if(u.cinder258===zone)u.cinder258=null;}});
  }
  function signature258(m,u,c,life,pulse){
    if(c.skill258==='gift'){
      if(pulse!==0)return;
      cinder258(m,u,c,life);
      const count=m.units.length;
      for(let i=0;i<count;i++){
        const v=m.units[i];
        if(!v.alive||!m.neutralShape170(c,v)||!m.neutralLegal170(u,v))continue;
        m.damage(u,v,u.ad*1.20,true,false,null);
        if(!valid(m,u,c,life))return;
      }
    }else if(c.skill258==='breath'){
      // Rebuild five two-unit lanes on every pulse, before applying damage.
      // One front per lane, even if the first half of the hit is lethal.
      const lanes=[[],[],[],[],[]];
      for(const v of m.units){
        if(!v.alive||!m.neutralShape170(c,v)||!m.neutralLegal170(u,v))continue;
        const x=v.x-c.x,z=v.z-c.z,side=z*c.dx-x*c.dz;
        const lane=Math.max(0,Math.min(4,Math.floor((side/c.width+.5)*5)));
        lanes[lane].push({v,d:x*c.dx+z*c.dz});
      }
      for(const row of lanes){
        row.sort((a,b)=>a.d-b.d||(a.v.id<b.v.id?-1:a.v.id>b.v.id?1:0));
        for(let j=0;j<row.length;j++){
          const v=row[j].v;
          const damage=u.ad*(j===0?.30:.15);
          m.damageOverTime(u,v,damage,false,false,null);
          if(!valid(m,u,c,life))return;
          if(v.alive&&m.neutralLegal170(u,v))m.damageOverTime(u,v,damage,true,false,null);
          if(!valid(m,u,c,life))return;
        }
      }
    }else{
      // No substitution on loss of a marked target. Breaking a channel
      // by leaving range, untargetability or cover cannot reactivate it.
      for(let i=0;i<c.locks258.length;i++){
        const v=c.locks258[i];
        if(!inReach(m,u,c,v)||!m.units.includes(v)){c.locks258[i]=null;continue;}
        if(c.skill258==='tide')m.damage(u,v,u.ad,false,true,null);
        else{
          const before=v.hp+(v.shield||0);
          m.damageOverTime(u,v,u.ad*.40,true,false,null);
          if(!pulse&&v.alive&&v.hp+(v.shield||0)<before&&valid(m,u,c,life))m.control23(v,'stun',.75);
        }
        if(!valid(m,u,c,life))return;
      }
    }
    if(!pulse)m.emit({type:'neutralNativeHit170',from:u.id,role:u.role,action:c.action,seq:c.seq,x:c.tx,z:c.tz});
  }

  function dropTear258(m,u,c,life){
    // Empty, walkable ground near the densest group. A deterministic tie-break
    // prevents the objective from perturbing the match's shared random sequence.
    const near=(p,q)=>Math.hypot(p.x-q.x,p.z-q.z);
    const group=m.players.filter(v=>v.alive&&near(v,u)<16&&m.neutralLegal170(u,v));
    if(!group.length)return;
    let best=-Infinity,place=null;
    const bodies=m.units.filter(v=>v.alive&&near(v,u)<21&&(v===u||v.team!=='N'));
    for(const v of group){
      for(let j=0;j<8;j++){
        const angle=Math.atan2(c.dz,c.dx)-Math.PI*.5+j*Math.PI*.25;
        const x=v.x+Math.cos(angle)*3.55,z=v.z+Math.sin(angle)*3.55;
        const q=m.nav.resolve(x,z);
        if(!q||!Number.isFinite(q.x+q.z)||Math.hypot(q.x-x,q.z-z)>.6||near(q,u)<5||
           near(q,u)>16||near(q,u.home)>(u.leash163||25)-2.2||bodies.some(b=>near(q,b)<2.24))continue;
        let score=0;
        for(const a of group){const d=near(q,a);if(d<=6.4)score+=100-d;}
        if(score>best+1e-6){best=score;place=q;}
      }
    }
    if(!place)return;
    const tear=u.tear258={owner:u.id,role:'tear258',x:place.x,z:place.z,r:2.2,at:m.t,end:m.t+7.3,hit:true};
    for(let i=1;i<=2;i++)m.pending13.push({at:tear.at+3*i-1e-8,run:()=>{
      if(u.tear258!==tear||!u.alive||u.spawnVersion163!==life||u.returning163||!u.engaged170||
         m.trainingState176?.controls?.jungle===false||!m.neutralTarget170(u))return;
      // Heroes can deliberately intercept the pulse. The hit never pierces
      // stasis, camp vision or an invulnerable state in this adaptation.
      let held=false;
      for(const v of m.players){
        if(!v.alive||near(tear,v)>tear.r+1e-8||!m.neutralLegal170(u,v))continue;
        held=true;
        m.damage(u,v,u.ad*.38,false,true,null);
        if(u.tear258!==tear||!u.alive||u.spawnVersion163!==life)return;
      }
      tear.intercepted258=held;
      if(!held&&u.canonNext258){
        u.specialAt163=Math.max(m.t,u.specialAt163-u.atkCd);
        if(m.t+1e-8>=u.specialAt163)u.cd=0;
      }
    }});
    m.pending13.push({at:tear.end,run:()=>{if(u.tear258===tear)u.tear258=null;}});
  }

  function eligible(u){return u?.team==='N'&&(u.epic163==='dragon'||u.epic163==='baron');}
  function clear(u){
    u.specialAt163=null;
    u.canonNext258=false;
    u.tear258=null;
    u.cinder258=null;
    u.castUntil163=0;
    u.nativeCast170=null;
    u.animUntil=0;
    u.anim='idle';
  }
  function endFire(m,u){
    if(u.epic163!=='dragon')return;
    // The base game reuses the pit's id across elements and lives.
    for(const target of m.units)if(target.dragonBurn163?.owner===u.id)delete target.dragonBurn163;
  }
  function enhance(u){
    const dragon=u.epic163==='dragon';
    const old=u.maxHp;
    u.maxHp=Math.round(old*(dragon?1.08:1.10));
    u.hp=Math.min(u.maxHp,Math.round(u.hp/old*u.maxHp));
    u.ad=Math.round(u.ad*(dragon?1.09:1.10));
    u.atkCd=dragon?1.55:1.95;
    clear(u);
  }
  function valid(m,u,c,life){
    return u.alive&&u.engaged170&&!u.returning163&&u.spawnVersion163===life&&u.shotSeq163===c.seq&&u.nativeCast170===c;
  }
  function impact(m,u,c,spec,life,pulse=0){
    if(!valid(m,u,c,life)||m.trainingState176?.controls?.jungle===false||!m.neutralTarget170(u))return;
    if(c.skill258)return signature258(m,u,c,life,pulse);
    if(c.shape==='bolt'){
      const st=m.jungle163;
      st.shots.push({id:'orb163-'+(++st.sequence),owner:u.id,x:c.x,z:c.z,dx:c.dx,dz:c.dz,
        speed:29,range:38,traveled:0,radius:1.15,element:u.element163,ad:u.ad,born:m.t});
      m.emit({type:'neutralShot163',from:u.id,x:c.x,z:c.z,tx:c.tx,tz:c.tz,element:u.element163});
      return;
    }
    // Frozen aim, live victims. A body entering a warning late can still be hit.
    let heal=false;
    const count=m.units.length;
    for(let i=0;i<count;i++){
      const v=m.units[i];
      if(!v.alive||(v.team!=='A'&&v.team!=='E')||!m.neutralShape170(c,v)||!m.neutralLegal170(u,v))continue;
      const before=v.hp+(v.shield||0);
      m.damage(u,v,u.ad*spec.mul,spec.magic,false,null);
      if(!valid(m,u,c,life))return;
      if(v.hp+(v.shield||0)>=before)continue;
      if(spec.heal)heal=true;
      if(!v.alive)continue;
      if(spec.root)m.control23(v,'root23',spec.root);
      if(spec.stun)m.control23(v,'stun',spec.stun);
      if(spec.slow){v.slow=Math.max(v.slow||0,spec.slow);v.slowPct23=Math.max(v.slowPct23||0,spec.pct);}
      if(spec.burn){
        const b=v.dragonBurn163={owner:u.id,until:m.t+3.05,next:m.t+1,damage:Math.round(u.ad*spec.burn),breathUntil258:m.t+3.05};
        m.pending13.push({at:b.until+1e-6,run:()=>{
          const mark=v.dragonBurn163;
          if(mark?.owner===u.id&&mark.breathUntil258===b.until&&mark.after258)mark.damage=mark.after258;
        }});
      }
    }
    if(heal)m.heal(u,u.maxHp*spec.heal,u,'ability');
    if(c.action==='skill'&&c.role==='bossIshar'&&m.neutralTarget170(u))dropTear258(m,u,c,life);
    m.emit({type:'neutralNativeHit170',from:u.id,role:u.role,action:c.action,seq:c.seq,x:c.tx,z:c.tz});
  }
  function act(m,u,v,spec,special,d){
    const dragon=u.epic163==='dragon',now=m.t,life=u.spawnVersion163;
    const dx=d>.0001?(v.x-u.x)/d:(u.face<0?-1:1),dz=d>.0001?(v.z-u.z)/d:0;
    const c={epic258:true,seq:++u.shotSeq163,role:u.role,action:special?'skill':'attack',
      animation:spec.animation,shape:spec.shape,duration:spec.duration,hit:spec.hit,started:now,end:now+spec.duration,
      x:u.x,z:u.z,dx,dz,tx:v.x,tz:v.z,range:spec.range,width:spec.width,radius:spec.radius,angle:spec.angle};
    if(special)u.canonNext258=!spec.skill;
    if(spec.skill)c.skill258=spec.skill;
    if(spec.marks)lock258(m,u,c,spec,v);
    if(spec.skill==='tide')u.tear258=null;
    u.nativeCast170=c;
    u.anim=c.action;u.animUntil=c.end;u.castUntil163=c.end;
    if(Math.abs(dx)>.03)u.face=dx<0?-1:1;
    const rage=u.hp<=.4*u.maxHp;
    u.cd=Math.max(c.duration,u.atkCd*(rage ? .9 : 1));
    if(special)u.specialAt163=now+(dragon?6.1:7.7)*(rage ? .85 : 1);
    else if(!Number.isFinite(u.specialAt163))u.specialAt163=now+2*u.cd-.025;
    m.emit({type:'neutralCast163',native170:true,from:u.id,role:u.role,action:c.action,animation:c.animation,
      duration:c.duration,delay:c.hit,x:c.x,z:c.z,tx:c.tx,tz:c.tz,seq:c.seq});
    for(let k=0;k<(spec.repeat||1);k++)
      m.pending13.push({at:now+c.hit+k*(spec.interval||0)-1e-8,run:()=>impact(m,u,c,spec,life,k)});
    m.pending13.push({at:c.end-1e-8,run:()=>{if(u.nativeCast170===c)u.nativeCast170=null;}});
  }
  function bind(m){
    if(!m?.[ashContact87]||!m.c?.pcOffline256||m.teamSize149h===1||m.map.mode==='duel'||m.epicsBound258)return;
    // Practice creates its objectives on the first tick after the opening reply.
    let dragon=m.units.find(u=>eligible(u)&&u.epic163==='dragon');
    let baron=m.units.find(u=>eligible(u)&&u.epic163==='baron');
    const stats=m.neutralStats163,tick=m.neutralTick163,reset=m.neutralReset170,snapshot=m.snapshot;
    Object.defineProperty(m,'epicsBound258',{value:true});
    for(const u of m.units)if(eligible(u)&&u.alive&&!u.waiting163)enhance(u);
    const basic=m.neutralHit163;
    m.neutralHit163=function(u,v,shot){
      if(!eligible(u)||u.epic163!=='dragon')return basic.apply(this,arguments);
      if(shot.element!=='electric'){
        if(shot.element!=='fire'||!v?.dragonBurn163)return basic.apply(this,arguments);
        const prev=v.dragonBurn163;
        const result=basic.apply(this,arguments);
        const next=v.dragonBurn163;
        // Refresh the duration without delaying a pending tick or downgrading breath.
        if(next&&prev!==next&&prev.owner===u.id&&prev.until>this.t){
          next.next=Math.min(next.next,prev.next);
          if(prev.breathUntil258>this.t){
            next.breathUntil258=prev.breathUntil258;
            next.after258=next.damage;
            next.damage=prev.damage;
          }
        }
        return result;
      }
      if(!this.neutralLegal170(u,v))return;
      this.damage(u,v,shot.ad,true,false,3);
      if(!v.alive)return;
      // Same damage, falloff, slow, count and ordering as the original chain.
      // Secondary jumps must obey stasis, camp sight and leash too.
      const ids=[v.id],distance=q=>Math.hypot(q.x-v.x,q.z-v.z);
      const group=this.units.filter(q=>q!==v&&q.alive&&distance(q)<=7&&this.neutralLegal170(u,q))
        .sort((a,b)=>distance(a)-distance(b)).slice(0,2);
      function slow(q){q.slow=Math.max(q.slow||0,1.2);q.slowPct23=Math.max(q.slowPct23||0,.25);}
      for(const q of group){
        if(!this.neutralLegal170(u,q))continue;
        this.damage(u,q,u.ad*.4,true,false,3);
        if(q.alive)slow(q);
        ids.push(q.id);
      }
      slow(v);this.emit({type:'neutralChain163',ids,x:v.x,z:v.z});
    };
    m.neutralStats163=function(u){
      if(eligible(u))endFire(this,u);
      const result=stats.apply(this,arguments);
      if(eligible(u)){
        if(u.epic163==='dragon')dragon=u;
        else baron=u;
        enhance(u);
      }
      return result;
    };
    m.neutralReset170=function(u){
      const result=reset.apply(this,arguments);
      if(eligible(u)){endFire(this,u);clear(u);}
      return result;
    };
    // Practice can freeze living camps without clearing them. Cancel an
    // already scheduled swing even when the user re-enables camps immediately.
    if(m.c.devSandbox===true||m.c.training176===true){
      const intent=m.intent;
      m.intent=function(id,order){
        const result=intent.apply(this,arguments);
        if(result!==false&&order?.type==='training176'&&this.trainingState176?.controls?.jungle===false){
          for(const u of this.units)if(eligible(u)){endFire(this,u);if(u.nativeCast170?.epic258||u.cinder258||u.tear258){u.shotSeq163++;clear(u);}}
        }
        return result;
      };
    }
    m.neutralTick163=function(u,dt){
      if(!eligible(u)||u.waiting163||!u.alive||!u.engaged170||u.returning163||this.trainingState176?.controls?.jungle===false)
        return tick.apply(this,arguments);
      const v=this.neutralTarget170(u);
      if(!v){this.neutralReset170(u);this.neutralIdle170(u,dt);return;}
      if(this.t+1e-8<u.castUntil163){
        const c=u.nativeCast170,marks=c?.locks258;
        if(marks)for(let i=0;i<marks.length;i++)
          if(marks[i]&&!inReach(this,u,c,marks[i]))marks[i]=null;
        return;
      }
      const special=Number.isFinite(u.specialAt163)&&this.t+1e-8>=u.specialAt163;
      const spec=special&&u.canonNext258?canon[u.epic163==='dragon'?'dragon':u.baron163]:
        u.epic163==='dragon'?(special?small[u.element163]:bolt):large[u.baron163]?.[special?1:0];
      if(!spec)return tick.apply(this,arguments);
      const d=Math.hypot(v.x-u.x,v.z-u.z);
      if(d>spec.range+1e-8){this.neutralMove163(u,v,dt);return;}
      if(u.cd>1e-8)return;
      act(this,u,v,spec,special,d);
    };
    // The legacy serializer only includes native casts on large objectives.
    // Decorate its existing visible record, never synthesize a hidden unit.
    m.snapshot=function(){
      const view=snapshot.apply(this,arguments);
      if(dragon?.alive&&dragon.nativeCast170&&dragon.engaged170&&!dragon.returning163){
        const row=view.units.find(v=>v.id===dragon.id);
        if(row?.alive&&row.visible!==false)row.nativeCast170={...dragon.nativeCast170};
      }
      if(dragon?.alive&&dragon.cinder258&&dragon.cinder258.end>this.t&&view.jungle163&&
          dragon.engaged170&&!dragon.returning163&&view.units.some(v=>v.id===dragon.id&&v.visible!==false))
      {
        // LocalMatch serializes jungle.zones, not arbitrary fields on jungle.
        // Never append to the live simulation array.
        const h=dragon.cinder258;
        view.jungle163={...view.jungle163,zones:[...(view.jungle163.zones||[]),{
          owner:dragon.id,role:'cinder258',x:h.tx,z:h.tz,r:h.radius,at:h.started,end:h.end,hit:true
        }]};
      }
      const boss=baron;
      if(boss?.alive&&boss.tear258&&boss.tear258.end>this.t&&view.jungle163&&boss.engaged170&&
          !boss.returning163&&view.units.some(v=>v.id===boss.id&&v.visible!==false))
        view.jungle163={...view.jungle163,zones:[...(view.jungle163.zones||[]),{...boss.tear258}]};
      if(boss?.alive&&boss.nativeCast170?.locks258){
        const row=view.units.find(v=>v.id===boss.id&&v.visible!==false);
        if(row?.nativeCast170){
          row.nativeCast170={...row.nativeCast170,marked258:boss.nativeCast170.locks258
            .filter(t=>t?.alive&&view.units.some(q=>q.id===t.id&&q.visible!==false)).map(t=>t.id)};
        }
      }
      return view;
    };
  }
  ashFinishSolo87=function(reply,options){
    const out=finish(reply,options);
    if(!options.trial&&!options.dukeTrial)bind(battle);
    return out;
  };
})();";
    }
}
#endif
