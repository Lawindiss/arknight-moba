(function operatorRulesP0(Match){
 const P=Match.prototype,skill=P.skill;
 P.attackReachP0=function(p,target=null,windup=false){
  if(p.hero==='typhon')return p.range;
  if(this.c.balanceP0&&p.hero==='ray')return this.rayReach209(p,target);
  const exact=this.c.balanceP0?(p.hero==='mon3tr'||p.hero==='kaltsit'||p.hero==='silence2'&&p.silence1512?.qEnd>this.t):windup&&p.hero==='mon3tr';
  return (p.range||0)+(exact?(p.hero==='mon3tr'?1e-8:0):1);
 };
 P.skill=function(p,i,...args){
  if(p?.hero==='exusiai'&&i===2&&p.buffs?.exusiai2){if(!p.alive||p.stun>0||p.silence23>0||this.result)return false;this.end23(p,2);this.stats(p);return true;}
  if(!this.c.balanceP0)return skill.call(this,p,i,...args);
  if(p?.silence23>0&&!(p.hero==='nearl2'&&i===1||p.hero==='duke234'&&i===0))return false;
  const result=skill.call(this,p,i,...args);
  if(result&&p?.alive&&p.kind==='hero')this.stats(p);
  return result;
 };
 // Visual slot may identify the active effect even on a basic-attack packet.
 P.hitKindP0=function(p,u,slot,fixed){
  if(slot>=3||fixed||this.itemProcDepth160||p.legacyExtra154||this.extra23)return 'proc';
  if(this.igniteP0?.p===p&&this.igniteP0.u===u)return 'summon';
  const primary=p.oldBasic154?.primary;
  if(primary&&primary!==u&&primary!==u.id&&primary.id!==u.id)return 'splash';
  if(slot!=null&&!p.basic23&&!primary)return 'skill';
  return slot!=null||p.oldBasic154?.skillActive||p.visualSlot13>=0&&p.visualSlot13!=null?'empowered':'basic';
 };
})(Match);
