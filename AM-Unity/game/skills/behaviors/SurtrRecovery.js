(function installSurtrRecovery171(Match){
 const P=Match.prototype,O={start:P.startAttackMovement153,attack:P.attack,snapshot:P.snapshot};
 const active=(m,p)=>p?.kind==='hero'&&p.hero==='surtr'&&m.surtrRActive170(p);
 P.startAttackMovement153=function(p,interval){
  const legacy=O.start.call(this,p,interval);
  if(!active(this,p)||!(legacy>0)){if(p?.hero==='surtr')p.surtrRecovery171=null;return legacy;}
  // Original Skill_3_Loop: 40 frames, OnAttack at frame 12. Preserve its
  // existing release time; compress only the 28-frame recovery, not cadence.
  const r=this.c.heroes.surtr.mechanics170.r,windup=legacy*(r.attackWindupRatio??.3),recovery=Math.min(r.maxRecovery??.24,legacy-windup),duration=windup+recovery;
  p.surtrRecovery171={legacyDuration:legacy,windup,recovery,duration};
  p.attackDuration153=duration;p.attackMoveUntil153=this.t+duration;p.animUntil=p.attackMoveUntil153;
  return duration;
 };
 P.attack=function(p,...args){
  const before=p?.cd||0,seq=this.eventSeq||0,out=O.attack.call(this,p,...args);
  if(active(this,p)&&(p.cd||0)>before&&p.surtrRecovery171){
   for(let i=this.events.length-1;i>=0&&this.events[i].id>seq;i--){const e=this.events[i];if(e.type==='attack'&&e.from===p.id){e.surtrRecovery171={...p.surtrRecovery171};settleReplayEvent165(this,e);}}
  }
  return out;
 };
 P.snapshot=function(...args){const out=O.snapshot.apply(this,args);for(const row of out.units){const p=SnapshotIndex173.find(this,'players',row.id);if(p?.hero==='surtr')row.surtrRecovery171=p.surtrRecovery171?{...p.surtrRecovery171}:null;}return out;};
})(Match);
