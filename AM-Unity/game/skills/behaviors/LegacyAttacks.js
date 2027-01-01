(function installLegacy169(Match){
 const P=Match.prototype,D=(a,b)=>Math.hypot(a.x-b.x,a.z-b.z);
 P.logosTarget169=function(p,u,r){return !!(u&&u!==p&&u.alive&&u.team!==p.team&&!u.chess23&&u.kind!=='support1512'&&!u.timeEnd159F?.until&&!(u.shop160?.stasis>this.t)&&!this.schwarzUntargetable149m?.(u)&&this.visible(p.team,u)&&D(p,u)<=r);};
 P.logosVolley169=function(p,u,n,magic,slot){
  const effective=v=>this.logosTarget169(p,v,this.committedBasic188(p,v)?Infinity:p.range+1)&&!(v.hero==='chen'&&v.chen152?.cast?.slot===2&&this.t<v.chen152.cast.end-1e-8)&&!(v.amiya1512?.rInvulnerable>this.t)&&!(v.mudrock1512?.channelEnd>this.t);
  const seen=new Set(),targets=[u,...this.enemies(p,p.range).sort((a,b)=>D(p,a)-D(p,b)||String(a.id).localeCompare(String(b.id)))].filter(v=>{if(seen.has(v.id)||!effective(v))return false;seen.add(v.id);return true;}).slice(0,4);
  for(const v of targets){
   const flight40=SkillKit.flight(SkillKit.hero(this,p).basicProjectile,D(p,v));
   this.pending13.push({at:this.t+flight40,flying195:this.projectileMeta195(p,v,flight40),run:()=>{
    if(!p.alive||p.timeEnd159F?.until||!v.alive)return;
    const ctx=p.oldBasic154,visual=p.visualSlot13;
    p.oldBasic154={primary:v,rewarded:false};p.visualSlot13=slot;
    try{this.damage(p,v,n,magic);}finally{p.oldBasic154=ctx;p.visualSlot13=visual;}
   }});
   this.emit({type:'attack',from:p.id,to:v.id,x:v.x,z:v.z,hero:p.hero,slot,hits:1,flight40,empowered:true,silent:v!==u});
  }
 };
})(Match);
