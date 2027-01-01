(function installSkadi210(Match) {
  const P=Match.prototype, EPS=1e-7;
  const old=Object.fromEntries(['stats','tick','snapshot','ai','intent','attack','move','navigate','control23','air149y','swireKnock158','summon','recall'].filter(k=>typeof P[k]==='function').map(k=>[k,P[k]]));
  const isOperator=p=>p?.kind==='hero'&&!p.trainingDummy176;
  const isSkadi=p=>isOperator(p)&&p.hero==='skadi';
  const config=m=>m.c.heroes.skadi.mechanics210;
  const pos=u=>({x:u.x,z:u.z}), distance=(a,b)=>Math.hypot(a.x-b.x,a.z-b.z);
  const finite=q=>Number.isFinite(q?.x)&&Number.isFinite(q?.z);
  const state=p=>p.skadiState210||(p.skadiState210={guard:0,chain:null,recovery:0,channel:null,thinkAt:0});
  const hasted=(p,n)=>n*100/(100+Math.max(-90,p.haste||0));
  function event(m,p,action,a=p,b=a,more={}){
    m.emit({type:'skadi210',hero:'skadi',from:p.id,team:p.team,action,x:a.x,z:a.z,tx:b.x,tz:b.z,...more});
  }
  function stop(p){p.dest=p.path=p.goal=p.target=null;p.input={x:0,z:0};p.attackUntil=0;}
  function hard(m,p){return !p.alive||p.stun>0||p.suppress23>0||p.fear23>0||p.taunt23>0||p.charm23?.t>0||p.air149y?.until>m.t||p.timeEnd159F?.until>m.t||p.shop160?.stasis>m.t;}
  function locked(m,p){return isSkadi(p)&&(p.skadiState210?.channel||p.skadiState210?.recovery>m.t+EPS);}
  function spend(m,p,i,rank,v){if(p.skillCd[i]>EPS||p.mp+EPS<v.mana)return false;
    p.mp-=v.mana;p.skillCd[i]=hasted(p,v.cd[rank-1]);m.cancelRecall(p,'施法');return true;}

  function isolated(m,p,u){
    return !m.units.some(v=>v!==u&&v.alive&&v.team!==p.team&&(isOperator(v)||v.kind==='tower')&&distance(v,u)<=SkillKit.talent(m,p).isolationRadius);
  }
  function contact(m,p,u,n,slot){
    const before=m.eventSeq;
    m.damage(p,u,n,false,false,slot);
    return m.events.some(e=>e.id>before&&e.type==='hit'&&e.from===p.id&&e.to===u.id);
  }
  function slow(m,p,u,skill){
    if(!u.alive||u.boss23||u.objective)return;
    const rate=u.slow>0?(u.slowPct23??.4):0;
    if(m.control23(u,'slow',skill.slowDuration,p)!==false&&u.slow>0)u.slowPct23=Math.max(rate,skill.slow);
  }
  function finishGuard(m,p){
    const s=state(p);if(!s.guard)return;
    p.skillCd[0]=s.reset?0:hasted(p,config(m).q.cd[s.guardRank-1]);
    s.guard=0;s.strike=false;s.reset=false;m.stats(p);event(m,p,'qEnd');
  }
  P.skadiStrike210=function(p,u,n){
    const s=state(p),v=config(this).q,solo=isolated(this,p,u),scale=solo?SkillKit.talent(this,p).isolatedDamageMultiplier:1;
    const empowered=s.strike&&s.guard>this.t+EPS;
    const extra=empowered?v.damage[s.guardRank-1]+p.ad*(v.adRatio-1):0;
    const ctx=this.critContext1517,excluded=ctx?.exclude;
    if(ctx&&empowered)ctx.exclude=(excluded||0)+extra*scale;
    let landed;
    try{landed=contact(this,p,u,n+(scale-1)*p.ad+extra*scale,null);}
    finally{if(ctx&&empowered)ctx.exclude=excluded;}
    if(!empowered||!landed||!p.alive)return;
    s.strike=false;s.guard=Math.min(s.guard,this.t+SkillKit.slot(this,p,0).guardAfterStrike);
    const d=distance(p,u);
    const skill=SkillKit.slot(this,p,0);if(d>skill.stopDistance)step(this,p,(u.x-p.x)/d,(u.z-p.z)/d,Math.min(v.step,d-skill.stopDistance),true);
    slow(this,p,u,skill);
    if(solo&&u.alive)this.control23(u,'stun',skill.isolatedStunDuration,p);
    this.stats(p);
  };
  P.skadiIs210=isSkadi;
  P.skadiInit210=function(){
    this.skadiRoster210=this.players.filter(isSkadi);
    if(!this.skadiRoster210.length)return;
    this.skadiTeams210=new Set(this.skadiRoster210.map(p=>p.team));
    for(const p of this.players)if(this.skadiHunter210(p))this.stats(p);
  };
  P.skadiHunter210=function(p){return isOperator(p)&&this.skadiTeams210?.has(p.team)&&config(this).passive.hunters.includes(p.hero);};
  P.skadiGuard210=function(u){return isSkadi(u)&&u.alive&&(u.skadiState210?.guard>this.t+EPS||!!u.skadiState210?.channel);};
  P.stats=function(p,...args){
    const before=p.hp,tide=p.skadiState210?.tide;
    const result=old.stats.call(this,p,...args);
    if(this.skadiHunter210(p))p.ap*=config(this).passive.ap;
    if(!isSkadi(p))return result;
    const s=state(p),v=config(this);
    if(s.guard>this.t+EPS)p.speed*=1+(v.q.speed-1)*Math.min(1,(s.naturalEnd-this.t)/v.q.duration);
    if(tide){
      const boost=v.r.stats[tide.rank-1],base=this.c.heroes.skadi.base;
      p.ad+=boost+SkillKit.slot(this,p,2).bonusAttackDamageRatio*Math.max(0,p.ad-base.ad-base.adPer*(p.level-1));
      p.armor+=boost;p.mr+=boost;p.maxHp*=1+v.r.hp[tide.rank-1];p.hp=Math.min(before,p.maxHp);
    }
    p.range=s.strike&&s.guard>this.t+EPS?v.q.range:tide?v.r.reach:this.c.heroes.skadi.range;
    return result;
  };
  // Keep older control-timer setters (e.g. tenacity) authoritative outside Q.
  // Some legacy hits write timers directly without going through control23.
  function armControl(m,p){
    if(p.skadiControl210)return;p.skadiControl210=true;
    for(const key of ['stun','slow','root23','silence23','disarm23','taunt23','fear23','suppress23','charm23']){
      const d=Object.getOwnPropertyDescriptor(p,key);if(d&&!d.configurable)continue;
      let value=p[key];Object.defineProperty(p,key,{configurable:true,enumerable:true,
        get(){return d?.get?d.get.call(this):value;},
        set(v){if(m.skadiGuard210(this)&&this.skadiState210.guard>m.t&&(typeof v==='object'?!!v:v>0))return;
          if(d?.set)d.set.call(this,v);else value=v;}});
    }
  }
  for(const key of ['control23','air149y','swireKnock158'])P[key]=function(...args){
    const u=args[key==='control23'?0:1];
    if(this.skadiGuard210(u)&&(u.skadiState210.guard>this.t||key!=='control23'||args[4]==='displacement'||args[4]==='airborne'))return false;
    return old[key].apply(this,args);
  };
  function finishChain(m,p){
    const s=state(p);if(!s.chain)return;
    p.skillCd[1]=hasted(p,config(m).e.cd[s.chain.rank-1]);s.chain=null;
  }
  function step(m,p,dx,dz,n,jump=false){
    const origin=pos(p),pieces=Math.ceil(n/.30);
    for(let j=1;j<=pieces;j++){const x=origin.x+dx*n*j/pieces,z=origin.z+dz*n*j/pieces;
      if(!m.nav.walkClear24(x,z)){if(jump)continue;break;}p.x=x;p.z=z;}
    stop(p);
  }
  function slash(m,p,q,rank){const skill=SkillKit.slot(m,p,1);
    const s=state(p),v=config(m).e;
    if(!finite(q)||distance(p,q)<.02||p.root23>0)return false;
    if(s.chain&&m.t>s.chain.until+EPS){finishChain(m,p);return false;}
    if(!s.chain){
      if(!spend(m,p,1,rank,v))return false;
      s.chain={stage:0,rank,until:0};p.skillCd[1]=0;
    }
    const chain=s.chain,stage=++chain.stage,last=stage===v.stages,hit=last?v.final:v;
    const a=pos(p),dx=q.x-a.x,dz=q.z-a.z,length=Math.hypot(dx,dz),angle=Math.atan2(dz,dx),cos=Math.cos(hit.halfAngle*Math.PI/180);
    s.recovery=m.t+v.recovery;chain.until=m.t+v.window;
    const victims=m.units.filter(u=>{
      if(!u.alive||u===p||u.team===p.team||['tower','base','sentry'].includes(u.kind)||u.noTarget201||u.chess23||m.schwarzUntargetable149m?.(u))return false;
      const range=distance(a,u);return range<=hit.radius+EPS&&(range<EPS||((u.x-a.x)*dx+(u.z-a.z)*dz)/(range*length)>=cos-EPS);
    });
    step(m,p,dx/length,dz/length,hit.step,last);
    p.cd=0;p.attackMoveUntil153=0;p.attack188=null;p.face=dx>=0?1:-1;p.anim='attack';p.animUntil=s.recovery;
    event(m,p,'eSlash',a,p,{angle,stage,duration:v.recovery});
    const count={hero:0,monster:0,minion:0},damage=hit.damage[chain.rank-1]+p.ad*hit.adRatio;
    for(const u of victims){
      if(!p.alive)break;
      if(!contact(m,p,u,damage*(isolated(m,p,u)?SkillKit.talent(m,p).isolatedDamageMultiplier:1),1))continue;
      const monster=u.kind==='camp'||u.kind==='crab',hero=isOperator(u);
      if(monster||hero){
        const layers=u.skadiBreak?.until>m.t?u.skadiBreak.layers:0;
        u.skadiBreak={layers:Math.min(skill.maxStacks,layers+1),until:m.t+skill.armorReductionDuration};
      }
      if(last&&u.alive)m.air149y(p,u,skill.airborneDuration);
      const missing=p.maxHp-p.hp;
      let heal=0;
      if(hero&&++count.hero<=skill.heroHealCap)heal=missing*v.heal;
      if(monster&&++count.monster<=skill.monsterHealCap)heal=skill.monsterHeal[chain.rank-1]+missing*v.heal;
      if(u.kind==='minion'&&++count.minion<=skill.minionHealCap)heal=missing*skill.minionHealMissingHealthRatio;
      const amount=heal>0?m.heal(p,heal,p,'ability'):0;
      event(m,p,'eHit',u,u,{to:u.id,stage,angle,heal:amount});
    }
    if(last)finishChain(m,p);return true;
  }
  P.skadiAbsorb210=function(u,n){
    let damage=n;for(const b of u.skadiShields210||[]){if(b.end<=this.t+EPS||damage<=0)continue;
      const absorbed=Math.min(b.left,damage);b.left-=absorbed;damage-=absorbed;}return n-damage;
  };
  function finishTide(m,p){
    const s=state(p),tide=s.tide;if(!tide)return;
    const fraction=p.hp/p.maxHp;
    p.skillCd[2]=hasted(p,config(m).r.cd[tide.rank-1]);s.tide=null;m.stats(p);
    p.hp=p.alive?Math.max(1,Math.min(p.maxHp,p.maxHp*fraction)):0;
  }
  function endChannel(m,p){
    const s=state(p),c=s.channel,v=config(m).r;if(!c)return;
    s.channel=null;
    if(!p.alive||!m.nav.walkClear24(c.x,c.z)){
      p.skillCd[2]=hasted(p,v.cd[c.rank-1]);event(m,p,'rCancel');return;
    }
    const a=pos(p),damage=v.damage[c.rank-1]+p.ad*v.adRatio;
    p.x=c.x;p.z=c.z;stop(p);p.anim='idle';event(m,p,'rEnd',a,p,{to:p.id,duration:.4});
    const fraction=p.hp/p.maxHp;
    s.tide={rank:c.rank,end:m.t+v.stance,extensions:0};m.stats(p);p.hp=p.maxHp*fraction;
    for(const u of m.units){
      if(!p.alive)break;
      if(!u.alive||u.team===p.team||distance(p,u)>v.radius+EPS||['tower','base','sentry'].includes(u.kind)||u.noTarget201||u.chess23||m.schwarzUntargetable149m?.(u))continue;
      if(contact(m,p,u,damage*(isolated(m,p,u)?SkillKit.talent(m,p).isolatedDamageMultiplier:1),2))slow(m,p,u,SkillKit.slot(m,p,2));
    }
  }
  P.skadiDeath210=function(u,killer){
    for(const p of this.skadiRoster210||[]){
      const s=state(p);
      if(p===u){if(s.channel)endChannel(this,p);finishTide(this,p);finishGuard(this,p);finishChain(this,p);s.healAt=0;continue;}
      if(!isOperator(u)||!p.alive||u.team===p.team||killer?.team!==p.team||killer!==p&&this.t-(u.deathCredit170?.damageBy?.[p.id]??u.damageBy?.[p.id]??-999)>=SkillKit.talent(this,p).takedownWindow)continue;
      p.skillCd[0]=0;if(s.guard)s.reset=true;
      this.heal(p,(p.maxHp-p.hp)*SkillKit.talent(this,p).takedownHealMissingHealthRatio,p,'ability');
      if(s.tide&&s.tide.extensions<SkillKit.slot(this,p,2).maxExtensions){s.tide.extensions++;s.tide.end+=SkillKit.slot(this,p,2).extensionDuration;}
    }
  };
  P.skadiSkill210=function(p,i,q){
    if(this.result||!isSkadi(p)||!Number.isInteger(i)||i<0||i>2||!p.skillLv[i]||hard(this,p)||p.silence23>0||locked(this,p))return false;
    const s=state(p),spec=config(this),rank=p.skillLv[i];
    if(i===0){
      if(s.guard||!spend(this,p,i,rank,spec.q))return false;
      s.guardRank=rank;s.strike=true;s.naturalEnd=this.t+spec.q.duration;p.skillCd[0]=0;
      this.nearlCleanse167(p);delete p.gladiiaMotion171;delete p.hexPush206;armControl(this,p);
      s.guard=this.t+spec.q.duration;this.stats(p);event(this,p,'qStart',p,p,{duration:spec.q.duration});return true;
    }
    if(i===1)return slash(this,p,q,rank);
    if(!finite(q)||s.tide||p.root23>0)return false;
    const d=distance(p,q),v=spec.r,dx=(q.x-p.x)/(d||1),dz=(q.z-p.z)/(d||1);
    let n=Math.min(d,v.range[rank-1]);
    // Sweep back from the requested point so the landing never snaps through the far side.
    while(n>0&&!this.nav.walkClear24(p.x+n*dx,p.z+n*dz))n=Math.max(0,n-.2);
    const land={x:p.x+n*dx,z:p.z+n*dz};
    if(!this.nav.walkClear24(land.x,land.z)||!spend(this,p,i,rank,v))return false;
    s.channel={...land,rank,end:this.t+v.duration};p.skillCd[2]=0;
    stop(p);p.anim='skill';p.animUntil=s.channel.end;
    event(this,p,'rStart',p,land,{duration:v.duration});return true;
  };
  for(const key of ['attack','move','navigate','summon','recall'])if(old[key])P[key]=function(p,...a){
    if(locked(this,p))return false;return old[key].call(this,p,...a);};
  P.intent=function(id,c,...a){
    const p=this.players.find(v=>v.id===id);
    if(isSkadi(p)&&c){
      if(locked(this,p)&&['skill','move','attack','navigate','summon','recall','point','vector','stop'].includes(c.type))return false;
      if(c.type==='skill'&&(c.target??c.target199)!=null)c={...c,p:{...c.p,target:c.target??c.target199}};
    }
    return old.intent.call(this,id,c,...a);
  };
  P.tick=function(...a){
    const previous=this.t,result=old.tick.apply(this,a);if(this.t<=previous)return result;
    for(const p of this.skadiRoster210||[]){
      const s=state(p);
      if(s.guard&&(!p.alive||s.guard<=this.t+EPS))finishGuard(this,p);
      if(s.chain&&(!p.alive||this.t>s.chain.until+EPS))finishChain(this,p);
      if(s.channel&&(!p.alive||this.t+EPS>=s.channel.end))endChannel(this,p);
      if(s.tide&&(!p.alive||this.t+EPS>=s.tide.end))finishTide(this,p);
      const dream=SkillKit.talent(this,p);if(p.alive&&this.players.filter(u=>isOperator(u)&&u.alive&&u.team!==p.team&&distance(p,u)<=dream.combatRadius).length>=dream.enemyThreshold){
        if(!s.healAt)s.healAt=previous+dream.healInterval;
        if(s.healAt<=this.t+EPS){s.healAt=this.t+dream.healInterval;this.heal(p,(p.maxHp-p.hp)*dream.healMissingHealthRatio,p,'ability');}
      }else s.healAt=0;
    }return result;
  };
  P.ai=function(p,dt,...args){
    const result=old.ai.call(this,p,dt,...args);if(!isSkadi(p)||hard(this,p)||locked(this,p)||this.result)return result;
    const s=state(p);if(s.thinkAt>this.t)return result;s.thinkAt=this.t+.24;
    const dive=this.enemies(p,config(this).r.range[p.skillLv[2]-1]||0).find(u=>isOperator(u)&&distance(p,u)>=9);
    if(dive&&this.skill(p,2,pos(dive)))return result;
    const enemy=this.enemies(p,10).filter(u=>!['base','tower'].includes(u.kind)).sort((a,b)=>Number(b.kind==='hero')-Number(a.kind==='hero')||distance(p,a)-distance(p,b))[0];
    if(enemy){if(p.hp<.42*p.maxHp||distance(p,enemy)>config(this).e.radius)this.skill(p,0,pos(p));
      if(distance(p,enemy)<=config(this).e.radius)this.skill(p,1,pos(enemy));}
    return result;
  };
  P.snapshot=function(team,...args){
    const out=old.snapshot.call(this,team,...args);if(!this.skadiRoster210?.length)return out;
    const seen=new Set(out.units.map(r=>r.id)),byId=new Map(this.players.map(p=>[p.id,p]));
    for(const row of out.units){
      const p=byId.get(row.id);if(!p)continue;
      const shield=(p.skadiShields210||[]).reduce((sum,b)=>sum+(b.end>this.t+EPS?b.left:0),0);
      // Unit deltas merge keys, so an explicit zero removes the ring after expiry or a break.
      if(p.skadiShields210)row.skadiShield210=shield;
      if(shield>0)row.shield=Math.round((row.shield||0)+shield);
      if(!isSkadi(p))continue;const s=state(p),c=s.channel,e=s.chain,kit=config(this);
      const next=(e?.until>this.t?e.stage:0)+1===kit.e.stages?kit.e.final:kit.e;
      row.skadi210={qRemaining:Math.max(0,s.guard-this.t),eStage:e?.stage||0,eStages:kit.e.stages,eWindow:kit.e.window,
        eRadius:next.radius,eAngle:next.halfAngle*2,rRange:SkillKit.rank(kit.r.range,p.skillLv[2]),rRadius:kit.r.radius,eNextIn:Math.max(0,s.recovery-this.t),
        eWindowRemaining:e?Math.max(0,e.until-this.t):0,channelRemaining:c?Math.max(0,c.end-this.t):0,
        landingX:c?.x??p.x,landingZ:c?.z??p.z,tideRemaining:s.tide?Math.max(0,s.tide.end-this.t):0};
    }
    if(team){const sight=this.visionSources(team);
      out.events=out.events.filter(e=>e.type!=='skadi210'||e.team===team||
        seen.has(e.from)&&(!e.to||seen.has(e.to))&&[e,{x:e.tx,z:e.tz}].every(pt=>this.visible(team,{x:pt.x,z:pt.z,kind:'minion',team:e.team,alive:true},sight)));}
    return out;
  };
})(Match);
