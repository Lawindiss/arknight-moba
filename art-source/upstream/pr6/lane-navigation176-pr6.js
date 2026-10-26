/* LANE_NAVIGATION176_BEGIN */
(function installLaneNavigation176(Match,Navigator){
 'use strict';
 const P=Match.prototype,N=Navigator.prototype,O={add:P.add,move:P.move,minionTick:P.minionTick170,setArena:N.setArena160};
 const D=(a,b)=>Math.hypot(a.x-b.x,a.z-b.z),finite=p=>p&&Number.isFinite(p.x)&&Number.isFinite(p.z),laneUnit=p=>p?.kind==='minion'&&p.route?.length>1;
 const states=new WeakMap(),version='1.9.5-forward-lane-path-1';
 function state(p){let s=states.get(p);if(!s)states.set(p,s={plan:null,safe:null,stall:0,retryAt:0});return s;}
 function signature(map){
  let h=2166136261;const mix=n=>{h=Math.imul(h^(n|0),16777619);};
  mix((map?.halfX||0)*10000);const walls=map?.walls23||[];mix(walls.length);
  for(const w of walls){mix(w.collision===false?1:0);mix(w.blocking28===false?1:0);mix(w.points?.length||0);for(const p of w.points||[]){mix(Math.round(p.x*1e6));mix(Math.round(p.z*1e6));}}
  return h>>>0;
 }
 // Geometry edits invalidate the grid-edge cache as well as per-unit plans.
 // A running match checks its mutable map twice a second, once for all minions.
 N.setArena160=function(map){const r=O.setArena.call(this,map);this.laneRevision176=(this.laneRevision176||0)+1;this.arenaSearch160=null;this.laneMapSignature176=signature(map);this.laneMap176=map;return r;};
 N.syncLaneGeometry176=function(map,time=0){
  if(!this.arenaWalls160)return;
  if(this.laneMap176===map&&time<(this.laneGeometryAt176??-Infinity))return;
  this.laneGeometryAt176=time+.5;const sig=signature(map);
  if(this.laneMap176!==map||this.laneMapSignature176!==sig)this.setArena160(map);
 };
 function candidates(nav,p){
  const out=[],seen=new Set(),put=q=>{if(!finite(q)||!nav.walkClear24(q.x,q.z))return;const key=Math.round(q.x*1000)+','+Math.round(q.z*1000);if(seen.has(key))return;seen.add(key);out.push({x:q.x,z:q.z,d:D(p,q)});};
  put(nav.resolve(p.x,p.z));
  if(nav.arenaWalls160)for(const w of nav.arenaBins160.get(Math.floor(p.x/6)+','+Math.floor(p.z/6))||[])for(let i=0;i<w.points.length;i++){
   const a=w.points[i],b=w.points[(i+1)%w.points.length],dx=b.x-a.x,dz=b.z-a.z,len=Math.hypot(dx,dz);if(len<1e-8)continue;
   const t=Math.max(0,Math.min(1,((p.x-a.x)*dx+(p.z-a.z)*dz)/(len*len))),x=a.x+dx*t,z=a.z+dz*t;
   for(const sign of [-1,1])put({x:x-dz/len*.8*sign,z:z+dx/len*.8*sign});
  }
  out.sort((a,b)=>a.d-b.d);return out.slice(0,24);
 }
 function reachable(nav,from,to){if(D(from,to)<.02||nav.walkLine24(from,to))return [to];return nav.path(from,to);}
 function makePlan(nav,from,raw){
  const clear=nav.walkClear24(raw.x,raw.z),choices=clear?[raw]:candidates(nav,raw);
  for(const goal of choices){const path=reachable(nav,from,goal);if(path.length)return {goal:{x:goal.x,z:goal.z},path:path.map(p=>({x:p.x,z:p.z})),index:0,projected:!clear};}
  return null;
 }
 function clearPlan194(p,s){s.plan=null;s.raw=null;s.stall=0;s.retryAt=0;s.failed=false;s.skipChecked=false;p.path=null;}
 function advanceProgress194(m,p,s){
  const route=p.route,choices=[];
  // Project onto the remaining lane, not the unit's old pre-combat destination.
  // The index can only increase; no spawn order or formation slot is restored.
  for(let i=p.routeIndex-1;i<route.length-1;i++){
   const a=route[i],b=route[i+1],dx=b.x-a.x,dz=b.z-a.z,dd=dx*dx+dz*dz;if(dd<1e-8)continue;
   const t=Math.max(0,Math.min(1,((p.x-a.x)*dx+(p.z-a.z)*dz)/dd)),q={x:a.x+dx*t,z:a.z+dz*t};
   choices.push({i,t,q,d2:(p.x-q.x)**2+(p.z-q.z)**2});
  }
  choices.sort((a,b)=>a.d2-b.d2||a.i-b.i);
  const closest=choices.find(v=>m.nav.walkClear24(v.q.x,v.q.z)&&m.nav.walkLine24(p,v.q));
  if(!closest)return;
  const index=Math.min(route.length-1,closest.i+1+(closest.t>=1-1e-6?1:0));
  if(index>p.routeIndex){p.routeIndex=index;clearPlan194(p,s);}
 }
 function onward(nav,p){
  const route=p.route,start=Math.max(1,Math.min(route.length-1,p.routeIndex||1)),out=[];
  for(let i=start;i<route.length&&out.length<3;i++)if(nav.walkClear24(route[i].x,route[i].z))out.push(route[i]);
  if(!out.length)for(let i=start;i<route.length&&out.length<3;i++)out.push(nav.resolve(route[i].x,route[i].z));
  return out;
 }
 function recover(m,p,spawn=false){
  const nav=m.nav,s=state(p);if(nav.walkClear24(p.x,p.z)){s.safe={x:p.x,z:p.z};return true;}
  if(!finite(p)||m.t<s.recoveryAt)return false;s.recoveryAt=m.t+.75;
  const origin={x:p.x,z:p.z},choices=candidates(nav,origin),anchors=onward(nav,p);
  // A recent legal position is the best recovery side after external displacement.
  if(!spawn&&finite(s.safe)&&D(origin,s.safe)<=12&&nav.walkClear24(s.safe.x,s.safe.z))choices.unshift({...s.safe});
  let q=null;for(const at of choices){if(!anchors.length||anchors.some(goal=>reachable(nav,at,goal).length)){q=at;break;}}
  if(!q)return false;
  p.x=q.x;p.z=q.z;s.safe={x:q.x,z:q.z};s.plan=null;s.stall=0;s.retryAt=0;p.path=null;
  if(!spawn)m.emit({type:'laneRecovery176',from:p.id,team:p.team,reason:'insideCollision',ox:origin.x,oz:origin.z,x:q.x,z:q.z});
  return true;
 }
 P.add=function(o){
  if(laneUnit(o)&&this.nav){this.nav.syncLaneGeometry176(this.map,this.t||0);recover(this,o,true);}
  return O.add.call(this,o);
 };
 P.minionTick170=function(p,dt){
  if(laneUnit(p)){if(p.target)state(p).combat194=true;this.nav.syncLaneGeometry176(this.map,this.t);if(!recover(this,p))return;}
  const result=O.minionTick.call(this,p,dt);
  if(laneUnit(p)&&p.target)state(p).combat194=true;return result;
 };
 P.laneForward194=function(p){
  if(!laneUnit(p))return null;const route=p.route,i=Math.max(1,Math.min(route.length-1,p.routeIndex||1)),a=route[i-1],b=route[i],d=D(a,b);
  return d>1e-8?{x:(b.x-a.x)/d,z:(b.z-a.z)/d}:null;
 };
 // Only lane minions use this path adapter. Operator walks, teleports and dashes
 // retain their existing movement rules and collision radius.
 P.move=function(p,tx,tz,dt,speed){
  if(!laneUnit(p))return O.move.call(this,p,tx,tz,dt,speed);
  if(!p.alive||p.stun>0||p.root23>0||!Number.isFinite(dt)||dt<=0)return false;
  this.nav.syncLaneGeometry176(this.map,this.t);if(!recover(this,p))return false;
  const s=state(p),raw={x:tx,z:tz},revision=this.nav.laneRevision176||0;
  if(!finite(raw))return false;
  // Combat goals change every tick. A clear chase must use today's target,
  // not a cached waypoint up to two units behind a moving opponent.
  if(p.target&&this.nav.walkLine24(p,raw)){
   s.plan=null;s.raw=null;s.stall=0;s.retryAt=0;s.failed=false;
   const result=O.move.call(this,p,raw.x,raw.z,dt,speed);
   if(this.nav.walkClear24(p.x,p.z))s.safe={x:p.x,z:p.z};return result;
  }
  const changed=!s.raw||D(s.raw,raw)>2||s.revision!==revision||s.route!==p.route||s.routeIndex!==p.routeIndex;
  if(changed){s.raw=raw;s.revision=revision;s.route=p.route;s.routeIndex=p.routeIndex;s.plan=null;s.stall=0;s.retryAt=0;s.failed=false;}
  if(!s.plan){if(this.t<s.retryAt)return false;s.plan=makePlan(this.nav,p,raw);s.retryAt=this.t+.75;s.failed=!s.plan;s.skipChecked=false;if(!s.plan)return false;}
  const plan=s.plan;
  while(plan.index<plan.path.length-1&&D(p,plan.path[plan.index])<.15)plan.index++;
  // Separation/steering can carry a unit past a cached grid node without ever
  // entering its tiny arrival radius. Continue to the furthest visible node
  // instead of walking back to touch that obsolete node. Visibility is against
  // terrain only; ordinary body avoidance still applies to the actual step.
  for(let i=plan.path.length-1;i>plan.index;i--)if(this.nav.walkLine24(p,plan.path[i])){plan.index=i;break;}
  const dest=plan.path[plan.index]||plan.goal,before={x:p.x,z:p.z},distance=D(p,plan.goal),out=O.move.call(this,p,dest.x,dest.z,dt,speed);
  if(this.nav.walkClear24(p.x,p.z))s.safe={x:p.x,z:p.z};
  const movement=D(before,p);
  // A clear unit never gets projected or snapped. Failure only invalidates its
  // plan; the next attempt still walks through normal collision and tick budget.
  if(movement<.001&&distance>.2)s.stall+=dt;else s.stall=0;
  if(s.stall>=.6){s.plan=null;s.stall=0;s.retryAt=this.t;s.failed=false;}
  return out;
 };
/* LANE_ENDPOINT193_BEGIN */
 const baseFootprints193=new WeakMap(),MAX_BASE_RADIUS193=10;
 function baseFootprint193(m,u){
  const nav=m.nav;if(!nav.arenaWalls160||!u||u.kind!=='base')return null;
  let cache=baseFootprints193.get(nav);if(!cache)baseFootprints193.set(nav,cache=new Map());
  const old=cache.get(u.id),revision=nav.laneRevision176||0;
  if(old&&old.x===u.x&&old.z===u.z&&old.revision===revision)return old.footprint;
  const candidates=[];
  for(const wall of nav.arenaWalls160){
   if(!wall.points?.length)continue;
   let radius=0,area=0;for(let i=0;i<wall.points.length;i++){const a=wall.points[i],b=wall.points[(i+1)%wall.points.length];radius=Math.max(radius,D(a,u));area+=a.x*b.z-b.x*a.z;}
   // A nexus-sized closed collision component is a hit footprint. A whole
   // highground perimeter or outer wall may contain the nexus but is not one.
   if(radius>MAX_BASE_RADIUS193||Math.abs(area)<1||!Arena160.inside(u,wall.points))continue;
   candidates.push({wall,radius,area:Math.abs(area)/2});
  }
  candidates.sort((a,b)=>a.area-b.area||a.radius-b.radius);
  const footprint=candidates[0]||null;cache.set(u.id,{x:u.x,z:u.z,revision,footprint});return footprint;
 }
 P.baseFootprint193=function(u){const f=baseFootprint193(this,u);return f?{id:f.wall.id,radius:f.radius,area:f.area,maxRadius:MAX_BASE_RADIUS193}:null;};
 P.minionAttackDistance193=function(p,u){
  const ordinary=D(p,u);if(p?.kind!=='minion'||u?.kind!=='base'||p.team===u.team)return ordinary;
  const f=baseFootprint193(this,u);if(!f)return ordinary;
  const choices=[];for(let i=0;i<f.wall.points.length;i++){const a=f.wall.points[i],b=f.wall.points[(i+1)%f.wall.points.length],dx=b.x-a.x,dz=b.z-a.z,t=Math.max(0,Math.min(1,((p.x-a.x)*dx+(p.z-a.z)*dz)/(dx*dx+dz*dz||1))),q={x:a.x+t*dx,z:a.z+t*dz},distance=D(p,q);if(distance<ordinary&&distance>.001)choices.push({q,distance});}
  choices.sort((a,b)=>a.distance-b.distance);
  for(const c of choices){const contact={x:c.q.x+(p.x-c.q.x)/c.distance*.66,z:c.q.z+(p.z-c.q.z)/c.distance*.66};if(this.nav.walkClear24(contact.x,contact.z)&&this.nav.walkLine24(p,contact))return c.distance;}
  return Infinity;
 };
 function laneEndpoint193(m,p,s,raw){
  const last=p.route.length-1,done=s.terminal193;
  if(p.routeIndex!==last){s.terminal193=null;return raw;}
  // Keep the completed checkpoint across ordinary attack/chase interruptions,
  // but invalidate it when an editor replaces or moves that lane endpoint.
  const remembered=done&&done.route===p.route&&done.index===last&&D(done.endpoint,raw)<.001;
  const projected=s.raw&&D(s.raw,raw)<.001&&s.plan?.projected&&D(p,s.plan.goal)<.2;
  const prev=p.route[last-1],passed=prev&&(p.x-raw.x)*(raw.x-prev.x)+(p.z-raw.z)*(raw.z-prev.z)>=0&&m.nav.walkLine24(p,raw);
  if(!remembered&&D(p,raw)>=2&&!projected&&!passed)return raw;
  const base=m.units.find(u=>u.alive&&u.kind==='base'&&u.team!==p.team&&u.team!=='N');
  if(!base)return raw;
  s.terminal193={route:p.route,index:last,endpoint:{x:raw.x,z:raw.z}};
  return {x:base.x,z:base.z};
 }
 module.exports.LaneNavigation193=Object.freeze({version:'1.9.3-lane-endpoint-1',completedLaneObjective:'enemy-base',usesExistingCollision:true,baseContact:'bounded-small-containing-collision',maxBaseRadius:MAX_BASE_RADIUS193});
/* LANE_ENDPOINT193_END */
 P.laneAdvance176=function(p,dt){
  const route=p.route;if(!route?.length)return;
  p.routeIndex=Math.max(1,Math.min(route.length-1,Number.isInteger(p.routeIndex)?p.routeIndex:1));
  const s=state(p);
  if(s.combat194){clearPlan194(p,s);s.combat194=false;}
  advanceProgress194(this,p,s);
  while(p.routeIndex<route.length-1){const raw=route[p.routeIndex],same=s.raw&&D(s.raw,raw)<.001&&s.revision===(this.nav.laneRevision176||0),projected=same&&s.plan?.projected&&D(p,s.plan.goal)<.2;
   if(D(p,raw)>=2&&!projected)break;p.routeIndex++;s.plan=null;s.raw=null;s.retryAt=0;
  }
  const raw=route[p.routeIndex]||route[route.length-1];
  let goal=laneEndpoint193(this,p,s,raw);
  if(!s.terminal193&&p.routeIndex===route.length-1){
   const prev=route[route.length-2],dx=goal.x-prev.x,dz=goal.z-prev.z;
   if((p.x-goal.x)*dx+(p.z-goal.z)*dz>=0){if(p.anim==='move'&&!this.attackMovementLocked153?.(p)){p.anim='idle';p.animUntil=0;}return;}
  }
  this.move(p,goal.x,goal.z,dt);
  // An entirely unreachable edited waypoint can be omitted only after finding
  // a real path to a later waypoint; no position is assigned in this branch.
  if(!s.plan&&s.failed&&!s.skipChecked&&s.raw&&D(s.raw,goal)<.001){s.skipChecked=true;
   for(let i=p.routeIndex+1;i<route.length;i++){const plan=makePlan(this.nav,p,route[i]);if(!plan)continue;p.routeIndex=i;s.routeIndex=i;s.raw={x:route[i].x,z:route[i].z};s.plan=plan;s.retryAt=0;s.stall=0;s.failed=false;break;}
  }
 };
 module.exports.LaneNavigation176=Object.freeze({version,geometryCheckInterval:.5,recoveryOnlyInsideCollision:true});
})(Match,Navigator);
/* LANE_NAVIGATION176_END */