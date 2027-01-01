(function installInjector(P){
 const EPS=1e-8;
 const excluded=new Set(['tower','base','construct','sentry','support1512','treasure','trialChest','hexPoint206','chess167']);
 function eligible(m,p,u){
  if(!u.alive||u===p||u.chess23||u.protectedObjective||u.timeEnd159F?.until>m.t||u.shop160?.stasis>m.t||
     m.schwarzUntargetable149m(u))return false;
  if(u.team===p.team)return u.kind==='hero' && u.hp<u.maxHp-EPS;
  return !excluded.has(u.kind);
 }
 function firstContact(m,b,step){
  let hit=null,enter=Infinity;
  for(const u of m.units){
   const x=u.x-b.x,z=u.z-b.z;
   if(Math.abs(x)>step+b.radius||Math.abs(z)>step+b.radius)continue;
   const d=x*b.dx+z*b.dz,side=x*b.dz-z*b.dx;
   if(d < -EPS||d>step+b.radius||b.distance+d>b.max+EPS||Math.abs(side)>b.radius+EPS)continue;
   if(!eligible(m,b.p,u))continue;
   const near=Math.max(0,d-Math.sqrt(Math.max(0,b.radius*b.radius-side*side)));
   if(near<=step+EPS && (near<enter-EPS || Math.abs(near-enter)<=EPS && u.id<hit.id)){
    hit=u;enter=near;
   }
  }
  return hit;
 }
 function contact(m,b,u){
  const p=b.p;
  if(u.team===b.team){
   m.heal(u,b.heal,p,'ability',0);
   return;
  }
  const hp=u.hp,shield=u.shield||0;
  m.damage(p,u,b.damage,true,false,0);
  if(u.alive && (u.hp<hp || (u.shield||0)<shield))m.control23(u,'stun',b.stun,p);
 }
 P.injectorTarget=function(p,u){return eligible(this,p,u);};
 P.fireInjector=function(p,pt,sk,heal){
  const distance=dist(p,pt),dx=(pt.x-p.x)/distance,dz=(pt.z-p.z)/distance;
  const id=p.id+':injector:'+this.eventSeq;
  const shot=BrushImpact2513.remember(this,{id,p,owner:p.id,team:p.team,slot:0,dx,dz,
   distance:0,max:sk.range,radius:sk.radius,speed:sk.speed,stun:sk.stun,heal,
   damage:sk.damage[p.skillLv[0]-1]+p.ad*sk.attackRatio,lastAt:this.t+sk.windup});
  p.saria1511.readyAt=this.t+sk.shotGap;
  if(Math.abs(dx)>EPS)p.face=Math.sign(dx);
  this.pending13.push({at:shot.lastAt,run:()=>{
   if(!p.alive||p.team!==shot.team||p.hero!=='saria'||this.result)return;
   shot.x=p.x;shot.z=p.z;
   (this.sariaDarts??=[]).push(shot);
  }});
 };
 P.advanceInjectors=function(){
  const active=this.sariaDarts;
  if(!active?.length)return;
  let n=0;
  for(const b of active){
   if(b.logosCleared195||!b.p.alive||b.p.team!==b.team||b.p.hero!=='saria')continue;
   const step=Math.min(b.max-b.distance,this.projectileStep195(b,Math.max(0,this.t-b.lastAt)));
   b.lastAt=this.t;
   const hit=firstContact(this,b,step);
   if(hit){
    BrushImpact2513.resume(this,b,()=>this.with149k(b.p,0,()=>contact(this,b,hit)));
    continue;
   }
   b.x+=b.dx*step;b.z+=b.dz*step;b.distance+=step;
   if(b.distance<b.max-EPS)active[n++]=b;
  }
  active.length=n;
 };
 // A bot may heal its most injured teammate instead of spending both charges
 // on the same enemy. The round still collides with the first eligible body.
 P.injectorAim=function(p,r,fallback){
  let target=fallback,lowest=1;
  for(const u of this.players){
   if(u.team!==p.team || !eligible(this,p,u) || dist(p,u)>r || dist(p,u)<.001)continue;
   const fraction=u.hp/u.maxHp;
   if(fraction<lowest){lowest=fraction;target=u;}
  }
  return target;
 };
})(Match.prototype);
