(function typhonHunt(Match){
 const P=Match.prototype,stats=P.stats,tick=P.tick,visible=P.visible,attack=P.attack;
 const quivers=new WeakMap(),hunts=new WeakMap(),silt=new WeakMap(),warnings=new WeakMap();
 const rank=(p,i)=>Math.max(0,(p.skillLv?.[i]||1)-1);
 const enemy=(p,u)=>u?.alive&&u.team!==p.team&&u.kind!=='tower'&&u.kind!=='base';
 const prey=(p,u)=>enemy(p,u)&&u.kind==='hero'&&u.team!=='N';
 const epic=u=>u.team==='N'&&(u.boss23||u.objective||u.epic163);
 const recharge=(p,cd)=>cd*100/(100+(p.haste||0));
 function armed(p){return p?.hero==='typhon'&&p.buffs?.typhon2;}
 function finish(m,p,h){
   if(hunts.get(p)!==h)return;
   hunts.delete(p);m.typhonHunters.delete(p);delete p.buffs.typhon2;
   p.skillCd[2]=SkillKit.rank(SkillKit.slot(m,p,2).cooldowns,h.rank+1)*100/(100+(p.haste||0)+(m.items160(p).fx.ultHaste||0));
   m.stats(p);
 }
 P.stats=function(p,...args){
   const out=stats.call(this,p,...args);
   if(p?.hero==='typhon'&&p.kind==='hero'){
     const lv=rank(p,0)+1,bonus=p.range-this.baseRange149k(p),q=SkillKit.slot(this,p,0);
     if(armed(p)){const r=SkillKit.slot(this,p,2);p.range=r.followRange;p.speed*=r.moveSpeedMultiplier;p.as=1/r.interval;}
     else if(p.typhonFar){p.range=SkillKit.rank(q.farRange,lv)+bonus;p.as/=q.farIntervalMultiplier;}
     else{p.range=q.nearRange+bonus;p.as=Math.min(q.attackSpeedCap,p.as*(1+SkillKit.rank(q.nearAttackSpeedRatio,lv)));}
     p.atkCd=1/p.as;
   }
   return out;
 };
 P.attack=function(p,...args){if(armed(p))return false;return attack.call(this,p,...args);};
 P.visible=function(team,u,...args){
   if(team&&this.typhonHunters?.size&&u?.alive&&u.team!==team&&!u.untargetable&&!(u.trioBlinkUntil209>this.t)){
     for(const p of this.typhonHunters){
       const h=hunts.get(p);
       if(p.team===team&&p.alive&&h&&h.end>this.t&&(h.mark?dist(h.mark,u)<=SkillKit.slot(this,p,2).markRadius:h.target===u))return true;
     }
   }
   return visible.call(this,team,u,...args);
 };
 // Releasing the hunt is not another ability use. Bypass cast-cost and item triggers.
 const skill=P.skill;
 P.skill=function(p,i,...args){
   if(i===2&&armed(p)&&p.alive&&!(p.stun>0)&&hunts.has(p))return this.castTyphon(p,i);
   return skill.call(this,p,i,...args);
 };
 P.castTyphon=function(p,i,point){
   if(p.air149y>0||p.shop160?.stasis>this.t||p.silence23>0)return false;
   const active=hunts.get(p),sk=this.c.heroes.typhon.skills[i];
   if(active){if(i!==2)return false;finish(this,p,active);return true;}
   if(p.skillCd[i]>1e-7||p.mp<sk.mana)return false;
   let target;
   if(i===2){
     if(!validPoint(point))return false;
     target=this.players.filter(u=>prey(p,u)&&dist(u,p)<=sk.range&&this.visible(p.team,u)&&
       (point.id!=null?u.id===point.id:dist(u,point)<=sk.selectionRadius)).sort((a,b)=>dist(a,point)-dist(b,point))[0];
     if(!target)return false;
   }
   p.mp-=sk.mana;
   if(i===0){
     p.typhonFar=!p.typhonFar;p.skillCd[0]=sk.cd;
   }else if(i===1){
     p.buffs.typhon1={slot:1,t:sk.duration,duration:sk.duration,charges:sk.charges,maxCharges:sk.charges};
     quivers.set(p,{seen:new WeakSet(),rank:rank(p,1)});
     p.skillCd[1]=recharge(p,SkillKit.rank(sk.cooldowns,rank(p,1)+1));
   }else{
     p.buffs.typhon2={slot:2,t:sk.duration,duration:sk.duration,charges:sk.volleys,maxCharges:sk.volleys};
     const h={target,seen:new WeakSet(),rank:rank(p,2),next:this.t,end:this.t+sk.duration};
     hunts.set(p,h);(this.typhonHunters??=new Set()).add(p);
     p.target=null;p.attackUntil=0;
   }
   this.stats(p);
   this.emit({type:'skill',from:p.id,hero:p.hero,slot:i,x:target?.x??p.x,z:target?.z??p.z});
   return true;
 };
 P.typhonDouble=function(p,u){
   const e=p.buffs.typhon1,cast=quivers.get(p);
   if(!e||e.t<=0||!cast)return null;
   const sk=SkillKit.slot(this,p,1);
   const other=this.enemies(p,sk.secondaryRange,u).filter(v=>v!==u&&enemy(p,v)).sort((a,b)=>dist(a,u)-dist(b,u))[0];
   const last=--e.charges===0;
   if(last)delete p.buffs.typhon1;
   const ratio=other ? (sk.secondaryAdRatio??.60) : (sk.repeatAdRatio??.45);
   return {cast,last,target:other||u,damage:p.ad*(ratio+sk.arrowRatioPerRank*cast.rank)};
 };
 function arrow(m,p,u,n,slot,cast,splash=false){
   if(!u.alive||m.opBlock250(p,u,true))return;
   const old=m.typhonArrow,crit=m.critContext1517,basic=m.basicItem160;
   m.typhonArrow={p,u,slot,cast,splash};m.critContext1517=null;m.basicItem160=null;
   try{m.damage(p,u,n,false,false,slot);}
   finally{m.typhonArrow=old;m.critContext1517=crit;m.basicItem160=basic;}
 }
 P.typhonSecondary=function(p,q,flight){
   const u=q.target;
   // The pending queue settles newest first. Enqueue the secondary before the primary.
   this.pending13.push({at:this.t+flight,flying195:this.projectileMeta195(p,u,flight),run:()=>arrow(this,p,u,q.damage,1,q.cast)});
   const crit=this.critContext1517;this.critContext1517=null;
   try{this.emit({type:'attack',from:p.id,to:u.id,hero:p.hero,slot:1,x:u.x,z:u.z,flight40:flight,empowered:true});}
   finally{this.critContext1517=crit;}
 };
 P.typhonOpener=function(p,u,cast){
   if(!cast||cast.seen.has(u))return false;
   return (silt.get(p)?.get(u)??-1)<=this.t+1e-7;
 };
 P.typhonSilt=function(p,u,cast,boost){
   if(!cast)return;
   cast.seen.add(u);
   if(!boost)return;
   if(!silt.has(p))silt.set(p,new WeakMap());
   const effect=SkillKit.talent(this,p,1);
   silt.get(p).set(u,this.t+effect.internalCooldown);
   if(!u.alive||epic(u))return;
   const old=u.slow>0?u.slowPct23??.4:0;
   this.withHeroSource170(p,()=>this.control23(u,'slow',effect.slowDuration,p));
   if(u.slow>0){u.slowPct23=Math.max(old,effect.slowRatio);this.recordHeroDebuff170(p,u,u.slow,effect.slowRatio);}
 };
 function fire(m,p,h,u){
   const r=SkillKit.slot(m,p,2),level=h.rank+1;
   const point={x:u.x,z:u.z},ad=SkillKit.rank(r.baseDamage,level)+p.ad*SkillKit.rank(r.activeAdRatio,level);
   warnings.set(p,{...point,end:m.t+r.windup});
   m.emit({type:'attack',hero:p.hero,from:p.id,slot:2,x:point.x,z:point.z,flight40:r.windup,empowered:true});
   m.pending13.push({at:m.t+r.windup-1e-8,run:()=>{
     for(const v of m.units.filter(v=>enemy(p,v)&&dist(v,point)<=r.radius)){
       for(let shot=0;shot<r.tickCount&&v.alive;shot++){
         const bonus=prey(p,v)?Math.min(r.maxDamageBonus,r.missingHealthRatio*(1-v.hp/v.maxHp)):0;
         arrow(m,p,v,ad*(1+bonus),2,h,v!==u);
       }
     }
   }});
   h.next=m.t+r.interval;
   if(--p.buffs.typhon2.charges<=0)finish(m,p,h);
 }
 function update(m,p){
   const h=hunts.get(p);
   if(!h)return;
   if(!p.alive||!armed(p)||m.t>=h.end-1e-7){finish(m,p,h);return;}
   const r=SkillKit.slot(m,p,2);
   if(!h.mark&&!h.target.alive){
     const s=p.legacy154;
     if(s?.typ?.id===h.target.id)s.typ=null;
     s?.typByUnit?.delete(h.target);
     h.mark={x:h.target.x,z:h.target.z};h.target=null;
     h.end=Math.min(h.end,m.t+r.markDuration);p.buffs.typhon2.t=h.end-m.t;
   }
   if(m.t+1e-7<h.next||p.stun>0||p.air149y>0||p.shop160?.stasis>m.t)return;
   let v=h.target;
   if(h.mark){
     if(dist(p,h.mark)>r.range)return;
     v=m.units.filter(u=>enemy(p,u)&&(prey(p,u)||epic(u))&&dist(u,h.mark)<=r.markRadius)
       .sort((a,b)=>dist(a,h.mark)-dist(b,h.mark))[0];
   }else if(dist(p,v)>r.followRange)return;
   if(v)fire(m,p,h,v);
 }
 P.tick=function(...args){
   const out=tick.apply(this,args);
   if(this.typhonHunters?.size&&!this.winner)for(const p of this.typhonHunters)update(this,p);
   return out;
 };
 P.typhonView=function(p,row){
   row.typhonFar=!!p.typhonFar;
   if(p.buffs.typhon2){
     row.typhonShotsP0=p.buffs.typhon2.charges;
     row.typhonRemaining=p.buffs.typhon2.t;
   }
 };
 P.typhonFields=function(view){
   for(const p of this.players)if(p.hero==='typhon'){
     const h=hunts.get(p),warn=warnings.get(p);
     if(h?.mark&&h.end>this.t)(view.typhonFields??=[]).push({...h.mark,end:h.end,mark:true});
     if(warn?.end>this.t)(view.typhonFields??=[]).push({...warn});
   }
 };
})(Match);
