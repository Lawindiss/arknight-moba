(function installCovenantDeaths(P){
 const damage=P.damage;
 P.damage=function(p,u,...args){
  const live=u?.kind==='hero'&&u.alive,q=live&&u.hero==='exusiai'&&u.buffs?.exusiai0,r=live&&u.hero==='exusiai'&&u.buffs?.exusiai2;
  const out=damage.call(this,p,u,...args);
  if(live&&!u.alive){
   if(q)this.end23(u,0);
   if(r)this.end23(u,2);
   this.covenantDeath(u);
  }
  return out;
 };
})(Match.prototype);
