/* MINION_BODIES189_BEGIN */
(function installMinionBodies189(Match){
 'use strict';
 const P=Match.prototype,O={add:P.add,move:P.move,tick:P.tick,snapshot:P.snapshot};
 const CELL=6.4,MAX_RADIUS=2.4,ALLY_GAP=1.6,PUSH_SPEED=4,PASSES=3,EPS=1e-6,contexts=new WeakMap(),pursuits192=new WeakMap(),detours193=new WeakMap(),planning193=new WeakMap(),tickStarts198=new WeakMap();
 const body=u=>u?.kind==='minion'&&u.alive&&!u.chess23&&!u.trainingDummy176;
 // Wider bodies plus soft allied personal space for the oversized sprites.
 // Ordinary/siege opponents still fit inside their existing 4-unit melee range.
 const radius=u=>u.role==='harvester'||u.role==='harvester171'||u.harvester171?2.4:u.role==='siege'||u.costElite?2:1.9;
 const attackReach193=(p,u,margin=.08)=>Math.max(p.range+margin,body(u)?radius(p)+radius(u)+margin:0);
 const order=(a,b)=>String(a.id)<String(b.id)?-1:String(a.id)>String(b.id)?1:0;
 const key=(x,z)=>Math.floor(x/CELL)+','+Math.floor(z/CELL);
 function build(m){
  const c={tick:m.tickNo,rows:m.units.filter(body).sort(order),bins:new Map(),cells:new Map()};
  for(const u of c.rows){u.bodyRadius189=radius(u);insert(c,u);}contexts.set(m,c);return c;
 }
 function insert(c,u){const k=key(u.x,u.z);let bin=c.bins.get(k);if(!bin)c.bins.set(k,bin=new Set());bin.add(u);c.cells.set(u,k);}
 function update(c,u){const k=key(u.x,u.z),old=c.cells.get(u);if(old===k)return;c.bins.get(old)?.delete(u);insert(c,u);}
 function grid(m){const c=contexts.get(m);return c?.tick===m.tickNo?c:build(m);}
 function near(c,p,r){
  const rows=[];for(let x=Math.floor((p.x-r)/CELL);x<=Math.floor((p.x+r)/CELL);x++)for(let z=Math.floor((p.z-r)/CELL);z<=Math.floor((p.z+r)/CELL);z++){
   const bin=c.bins.get(x+','+z);if(bin)for(const u of bin)if(u!==p&&body(u))rows.push(u);
  }return rows;
 }
 const movable=(m,u)=>body(u)&&!(u.stun>0||u.root23>0)&&!((m.c.training176||m.c.devSandbox)&&m.trainingState176?.controls?.minions===false)&&m.nav.walkClear24(u.x,u.z);
 function clearSegment(p,q,neighbors){
  const dx=q.x-p.x,dz=q.z-p.z,dd=dx*dx+dz*dz;
  for(const u of neighbors){
   const sx=p.x-u.x,sz=p.z-u.z,r=radius(p)+radius(u),minimum=Math.min(r*r,sx*sx+sz*sz)-EPS;
   const t=dd>0?Math.max(0,Math.min(1,((u.x-p.x)*dx+(u.z-p.z)*dz)/dd)):0;
   const x=p.x+dx*t-u.x,z=p.z+dz*t-u.z;if(x*x+z*z<minimum)return false;
  }return true;
 }
 P.add=function(...args){const u=O.add.apply(this,args);if(u?.kind==='minion')u.bodyRadius189=radius(u);contexts.delete(this);return u;};
 P.minionReach193=function(p,target){return attackReach193(p,target);};
 P.minionFriendlyBlocked192=function(p,target){
  const d=Math.hypot(p.x-target.x,p.z-target.z),travel=Math.max(0,d-Math.max(0,attackReach193(p,target,-.02)));
  const q={x:p.x+(target.x-p.x)*travel/(d||1),z:p.z+(target.z-p.z)*travel/(d||1)};
  return near(grid(this),p,travel+MAX_RADIUS+radius(p)).some(u=>u.team===p.team&&!clearSegment(p,q,[u]));
 };
 P.selectMinionTarget192=function(p,list,current,rank){
  if(!list.length){pursuits192.delete(p);return null;}
  const distance=u=>Math.hypot(p.x-u.x,p.z-u.z),inRange=u=>this.minionAttackDistance193(p,u)<=attackReach193(p,u);
  const choose=u=>{if(pursuits192.get(p)?.id!==u.id)pursuits192.set(p,{id:u.id,at:this.t,distance:distance(u),stall:0,nextScan:this.t+.2});return u;};
  // Stability applies to opponents we can actually hit, not an unreachable lock.
  const hittable=list.find(inRange);
  if(current&&inRange(current)&&(current.kind==='tower'||!hittable||rank(current)===rank(hittable)))return choose(current);
  if(hittable)return choose(hittable);
  const detour=detours193.get(p);if(current&&detour?.id===current.id&&detour.path&&this.t<detour.expires)return current;
  // Range/death checks stay immediate; crowded route scoring is bounded to 5 Hz.
  const cached=pursuits192.get(p);if(current&&cached?.id===current.id&&this.t<cached.nextScan)return current;
  if(cached)cached.nextScan=this.t+.2;
  const candidates=[...list.filter(u=>rank(u)===rank(list[0])).slice(0,8),...list.filter(u=>rank(u)!==rank(list[0])).slice(0,8)];
  if(current&&!candidates.includes(current))candidates.push(current);
  const sense=Math.max(...candidates.map(distance)),neighbors=near(grid(this),p,sense+MAX_RADIUS+radius(p));
  const scores=new Map();
  for(const target of candidates){
   const d=distance(target),travel=Math.max(0,d-Math.max(0,attackReach193(p,target,-.02))),q={x:p.x+(target.x-p.x)*travel/(d||1),z:p.z+(target.z-p.z)*travel/(d||1)};
   let blocked=this.nav.walkLine24(p,q)?0:100;
   for(const u of neighbors)if(u!==target&&!clearSegment(p,q,[u]))blocked++;
   scores.set(target,blocked);
  }
  const clear=candidates.find(u=>scores.get(u)===0);
  if(clear){
   if(current&&rank(current)===rank(clear)&&scores.get(current)===0&&distance(current)<=distance(clear)+1)return choose(current);
   return choose(clear);
  }
  // A short lateral sidestep is useful progress, but never hold a stalled target
  // forever when a less obstructed enemy is available.
  if(current&&scores.has(current)){
   const state=pursuits192.get(p),d=distance(current);
   if(state?.id===current.id){const elapsed=Math.min(.5,Math.max(0,this.t-state.at));state.stall=d<state.distance-.015?0:state.stall+elapsed;state.at=this.t;state.distance=d;if(state.stall<.6)return current;}
  }
  candidates.sort((a,b)=>scores.get(a)-scores.get(b)||rank(a)-rank(b)||distance(a)-distance(b)||order(a,b));
  return choose(candidates[0]);
 };
 P.rangedSpacing190=function(p,target,dt){
  if(!body(p)||!(p.role==='ranged'||p.ranged===true)||!target?.alive||!Number.isFinite(p.range)||p.range<=4)return false;
  const distance=Math.hypot(p.x-target.x,p.z-target.z),attackDistance=this.minionAttackDistance193(p,target),margin=Math.min(.35,p.range*.04),standOff=p.range-margin+Math.max(0,distance-attackDistance);
  // Never kite backwards: acquire the range edge on approach, then hold and fire.
  if(attackDistance<=p.range+1e-8)return false;
  if(this.attackMovementLocked153?.(p))return false;
  // Travel only to the range edge, never to the target's center or away from it.
  const dx=distance>EPS?(p.x-target.x)/distance:p.team==='A'?-1:1,dz=distance>EPS?(p.z-target.z)/distance:0;
  const x=p.x,z=p.z;this.move(p,target.x+dx*standOff,target.z+dz*standOff,dt);
  // Out-of-range units wait or pursue; there is no retreat state.
  return Math.hypot(p.x-x,p.z-z)>EPS||distance>p.range+1e-8;
 };
 function planDetour193(m,p,target,neighbors,state){
  let budget=planning193.get(m);if(budget?.tick!==m.tickNo)planning193.set(m,budget={tick:m.tickNo,left:2});
  if(budget.left<=0)return false;budget.left--;state.retryAt=m.t+.6;
  const ox=p.x,oz=p.z,d=Math.hypot(target.x-ox,target.z-oz)||1,fx=(target.x-ox)/d,fz=(target.z-oz)/d,sx=-fz,sz=fx;
  const step=1,forward=Math.ceil(Math.min(22,d+4)),lateral=12,reach=(p.role==='ranged'||p.ranged===true)?p.range-.15:attackReach193(p,target,.04);
  const back=Math.min(1,radius(p)*.5),point=(i,j)=>({x:ox+(fx*i+sx*j)*step,z:oz+(fz*i+sz*j)*step});
  const anchor=state.anchor||(state.anchor={x:ox,z:oz,fx,fz});
  const allowed=q=>(q.x-anchor.x)*anchor.fx+(q.z-anchor.z)*anchor.fz>=-back-EPS;
  const legal=(a,b)=>allowed(b)&&m.nav.walkLine24(a,b)&&clearSegment(a,b,neighbors);
  const base=target.kind==='base',contactDistance=q=>m.minionAttackDistance193({...p,x:q.x,z:q.z},target);
  const heuristic=q=>Math.max(0,(base?Math.hypot(q.x-target.x,q.z-target.z)-(m.baseFootprint193(target)?.radius||0):Math.hypot(q.x-target.x,q.z-target.z))-reach);
  const start={i:0,j:0,x:ox,z:oz,g:0,f:heuristic(p),previous:null},open=[start],nodes=new Map([['0,0',start]]),closed=new Set();
  // Bounded, deterministic local A*: find a free attack position around the
  // whole crowd, including a brief sideways/backwards step out of a wedge.
  for(let expanded=0;open.length&&expanded<240;expanded++){
   let best=0;for(let i=1;i<open.length;i++)if(open[i].f<open[best].f-EPS)best=i;
   const at=open.splice(best,1)[0],key=at.i+','+at.j;if(closed.has(key)){expanded--;continue;}closed.add(key);
   const td=Math.hypot(at.x-target.x,at.z-target.z),goal={x:target.x+(at.x-target.x)/td*reach,z:target.z+(at.z-target.z)/td*reach};
   if(base?contactDistance(at)<=reach:td<=reach||td<=reach+2&&legal(at,goal)){
    const path=[];let n=at;while(n.previous){path.push({x:n.x,z:n.z});n=n.previous;}path.reverse();if(!base&&td>reach)path.push(goal);
    if(!path.length)return false;state.path=path;state.index=0;state.goal={x:target.x,z:target.z};state.expires=m.t+Math.min(5,2+at.g/Math.max(1,p.speed||5));return true;
   }
   for(const [di,dj] of [[1,0],[1,1],[1,-1],[0,1],[0,-1],[-1,1],[-1,-1],[-1,0]]){
    const i=at.i+di,j=at.j+dj,k=i+','+j;if(i< -1||i>forward||Math.abs(j)>lateral||closed.has(k))continue;
    const q=point(i,j),g=at.g+Math.hypot(di,dj);let node=nodes.get(k);if(node&&node.g<=g+EPS||!legal(at,q))continue;
    if(!node){node={i,j,...q};nodes.set(k,node);open.push(node);}Object.assign(node,{g,f:g+heuristic(q),previous:at});
   }
  }return false;
 }
 function followDetour193(m,c,p,target,state,step,dt,speed){
  if(!state.path)return null;
  if(m.t>state.expires||Math.hypot(target.x-state.goal.x,target.z-state.goal.z)>1){state.path=null;state.retryAt=m.t;return null;}
  while(state.index<state.path.length&&Math.hypot(p.x-state.path[state.index].x,p.z-state.path[state.index].z)<.06)state.index++;
  const next=state.path[state.index];if(!next){state.path=null;state.retryAt=m.t;return null;}
  const d=Math.hypot(next.x-p.x,next.z-p.z),n=Math.min(step,d),q={x:p.x+(next.x-p.x)/d*n,z:p.z+(next.z-p.z)/d*n};
  if(!m.nav.walkLine24(p,q)||!clearSegment(p,q,near(c,p,n+radius(p)+MAX_RADIUS))){state.path=null;state.retryAt=m.t+.15;return false;}
  const result=O.move.call(m,p,next.x,next.z,dt,speed);update(c,p);return result;
 }
 P.move=function(p,tx,tz,dt,speed=p?.speed||7){
  if(!body(p))return O.move.call(this,p,tx,tz,dt,speed);
  if(!Number.isFinite(dt)||dt<=0||!movable(this,p)||this.attackMovementLocked153?.(p))return false;
  const dx=tx-p.x,dz=tz-p.z,d=Math.hypot(dx,dz);if(!Number.isFinite(d)||d<.02)return false;
  const rate=Math.max(0,speed)*(p.buffs?.sprint23?1.15:1)*Math.max(0,p.slow>0?1-(p.slowPct23??.4):1);
  const step=Math.max(0,Math.min(d,rate*dt)-(p.walkTick24===this.tickNo?(p.walkUsed24||0):0));if(step<=0)return false;
  const c=grid(this),neighbors=near(c,p,step+radius(p)+MAX_RADIUS);
  const target=p.target&&this.units.find(u=>u.id===p.target&&u.alive),contact=target&&this.minionAttackDistance193(p,target)<=attackReach193(p,target)+.42;
  if(target&&target.team!==p.team&&this.minionAttackDistance193(p,target)>attackReach193(p,target)&&(this.nav.walkLine24(p,target)||target.kind==='base')){
   const distance=Math.hypot(p.x-target.x,p.z-target.z);let state=detours193.get(p);
   if(state?.id!==target.id)detours193.set(p,state={id:target.id,path:null,retryAt:0,stall:0,lastDistance:distance,lastTime:this.t,lastTick:this.tickNo});
   if(state.lastTick!==this.tickNo){state.stall=distance<state.lastDistance-.015?0:state.stall+Math.min(.1,Math.max(0,this.t-state.lastTime));state.lastDistance=distance;state.lastTime=this.t;state.lastTick=this.tickNo;}
   const active=followDetour193(this,c,p,target,state,step,dt,speed);if(active!==null)return active;
   const routeNeighbors=near(c,p,Math.min(24,distance)+radius(p)+MAX_RADIUS),reach=attackReach193(p,target,.04),travel=Math.max(0,distance-reach),approach={x:p.x+(target.x-p.x)/distance*travel,z:p.z+(target.z-p.z)/distance*travel};
   const blockers=routeNeighbors.filter(u=>u.team===p.team&&!clearSegment(p,approach,[u]));
   if(blockers.length>=2||blockers.length&&state.stall>=.2||target.kind==='base'&&state.stall>=.2){
    if(this.t>=state.retryAt&&planDetour193(this,p,target,routeNeighbors,state)){const walked=followDetour193(this,c,p,target,state,step,dt,speed);if(walked!==null)return walked;}
    // Do not enter a multi-body pocket while waiting for a planning slot.
    if(blockers.length>=2)return false;
   }
  }else detours193.delete(p);
  // Stop on the contact ring instead of testing a full step that would overshoot
  // a large body and then rejecting every direction forever.
  const stopRange=(p.role==='ranged'||p.ranged===true)?p.range-.15:target?attackReach193(p,target,.04):0;
  const walkStep=target?Math.min(step,Math.max(0,Math.hypot(p.x-target.x,p.z-target.z)-stopRange)):step;
  if(walkStep<=EPS)return false;
  // Once combat ends, collision avoidance must not choose a backwards diagonal
  // merely because it is perpendicular to a nearby, off-center lane waypoint.
  const march=!target&&this.laneForward194?.(p);
  // Slide around a blocker within the existing walking budget, without adding speed.
  const angles=[0,Math.PI/8,-Math.PI/8,Math.PI/4,-Math.PI/4,Math.PI/2,-Math.PI/2];
  // Include exact lane tangents: coarse steering angles can otherwise reject
  // every sideways escape beside a wall on a slightly diagonal lane segment.
  if(march){const relative=Math.atan2(march.z,march.x)-Math.atan2(dz,dx);angles.push(relative+Math.PI/2,relative-Math.PI/2,relative);}
  for(const angle of angles){
   const cs=Math.cos(angle),sn=Math.sin(angle),vx=(dx*cs-dz*sn)/d,vz=(dx*sn+dz*cs)/d,q={x:p.x+vx*walkStep,z:p.z+vz*walkStep};
   if(march&&vx*march.x+vz*march.z<-EPS)continue;
   // At the contact edge, wait rather than orbit sideways around the opponent.
   if(contact&&Math.hypot(q.x-target.x,q.z-target.z)>=Math.hypot(p.x-target.x,p.z-target.z)-EPS)continue;
   if(!this.nav.walkLine24(p,q)||!clearSegment(p,q,neighbors))continue;
   const used=p.walkTick24===this.tickNo?(p.walkUsed24||0):0,result=O.move.call(this,p,p.x+vx*(walkStep+used),p.z+vz*(walkStep+used),dt,speed);update(c,p);return result;
  }return false;
 };
 function push(m,c,u,dx,dz,amount,budgets,soft){
  const n=Math.min(amount,budgets.get(u)||0);if(n<=EPS)return 0;
  // A planned sidestep already respects hard bodies. Comfort separation must
  // not push it away from each waypoint and cancel the same step every tick.
  const detour=soft&&detours193.get(u);if(detour?.path&&m.t<detour.expires)return 0;
  const enemy=u.target&&m.units.find(v=>v.id===u.target&&v.alive),target=soft&&enemy;
  // Personal space must not make engaged minions back off or shuffle mid-attack.
  if(target&&m.minionAttackDistance193(u,target)<=attackReach193(u,target))return 0;
  // Hard overlap correction is not an exception to post-combat forward motion.
  // Move the front unit or separate laterally instead of pushing the rear back.
  const forward=target?{x:target.x-u.x,z:target.z-u.z}:!enemy?m.laneForward194?.(u):null;
  if(forward){const tx=forward.x,tz=forward.z,d=Math.hypot(tx,tz),away=(dx*tx+dz*tz)/(d||1);if(away<0){dx-=away*tx/(d||1);dz-=away*tz/(d||1);}const len=Math.hypot(dx,dz);if(len<=EPS)return 0;dx/=len;dz/=len;}
  const neighbors=soft?near(c,u,n+radius(u)+MAX_RADIUS):null;
  for(const scale of [1,.5,.25]){
   const x=dx*n*scale,z=dz*n*scale;
   for(const q of [{x:u.x+x,z:u.z+z},{x:u.x+x,z:u.z},{x:u.x,z:u.z+z}]){
    const length=Math.hypot(q.x-u.x,q.z-u.z);if(length<=EPS||!m.nav.walkLine24(u,q)||(soft&&!clearSegment(u,q,neighbors)))continue;
    // Keep the complete movement + separation step outside sharp wall corners.
    const origin=tickStarts198.get(m)?.get(u);if(origin&&m.nav.walkClear24(origin.x,origin.z)&&!m.nav.walkLine24(origin,q))continue;
    if(forward&&(q.x-u.x)*forward.x+(q.z-u.z)*forward.z<-EPS)continue;
    u.x=q.x;u.z=q.z;budgets.set(u,Math.max(0,(budgets.get(u)||0)-length));update(c,u);
    if(u.anim!=='attack'&&!m.attackMovementLocked153?.(u)){u.anim='move';u.animUntil=0;}
    return length;
   }
  }return 0;
 }
 P.separateMinions189=function(dt=.05){
  if(!Number.isFinite(dt)||dt<=0)return;
  let c=build(this);const budgets=new Map(c.rows.map(u=>[u,movable(this,u)?PUSH_SPEED*Math.min(.1,dt):0]));
  for(let pass=0;pass<PASSES;pass++){
   let changed=false;
   for(const a of c.rows)for(const b of near(c,a,a.bodyRadius189+MAX_RADIUS+ALLY_GAP)){
    if(order(a,b)>=0)continue;
    const ba=budgets.get(a)||0,bb=budgets.get(b)||0;if(ba+bb<=EPS)continue;
    let dx=a.x-b.x,dz=a.z-b.z;const hard=a.bodyRadius189+b.bodyRadius189,sum=hard+(a.team===b.team?ALLY_GAP:0);if(dx*dx+dz*dz>=(sum-EPS)*(sum-EPS))continue;
    let d=Math.hypot(dx,dz),overlap=sum-d;
    const soft=d>=hard-EPS;
    // Soft spacing yields to walls and opposing bodies rather than breaking combat.
    if(!soft)overlap=hard-d;
    if(d<EPS){let hash=2166136261;for(const ch of String(a.id)+':'+String(b.id))hash=Math.imul(hash^ch.charCodeAt(0),16777619);const angle=(hash>>>0)/4294967296*Math.PI*2;dx=Math.cos(angle);dz=Math.sin(angle);d=1;}
    dx/=d;dz/=d;
    const share=Math.min(ba,bb>EPS?overlap/2:overlap),moved=push(this,c,a,dx,dz,share,budgets,soft);
    const movedB=push(this,c,b,-dx,-dz,Math.min(bb,overlap-moved),budgets,soft);
    if(moved+movedB>EPS)changed=true;
   }
   if(!changed||!c.rows.some(u=>(budgets.get(u)||0)>EPS))break;
  }
 };
 P.tick=function(...args){const before=this.t;tickStarts198.set(this,new Map(this.units.filter(body).map(u=>[u,{x:u.x,z:u.z}])));try{const result=O.tick.apply(this,args);if(this.t>before&&!this.result)this.separateMinions189(this.t-before);return result;}finally{tickStarts198.delete(this);}};
 P.snapshot=function(...args){const out=O.snapshot.apply(this,args);for(const row of out.units)if(row.kind==='minion')row.bodyRadius189=radius(row);return out;};
 module.exports.MinionBodies189=Object.freeze({version:'1.9.5-forward-crowd-motion-1',normalRadius:1.9,siegeRadius:2,maxRadius:MAX_RADIUS,allyGap:ALLY_GAP,separationSpeed:PUSH_SPEED,inspectDetour(p){const s=detours193.get(p);return s?{target:s.id,index:s.index,path:s.path?.map(q=>({...q}))||null,retryAt:s.retryAt,expires:s.expires,stall:s.stall,anchor:s.anchor?{...s.anchor}:null}:null;}});
})(Match);
/* MINION_BODIES189_END */