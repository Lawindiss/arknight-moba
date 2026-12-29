'use strict';
// Intermediate failures are retained independently of the release sample.
// Run without arguments to check the archived data. Add the directory of
// four p0-lane-trace.cjs replays to recompute every movement measurement.
const fs=require('node:fs'),path=require('node:path'),assert=require('node:assert/strict');
const {expand,digest}=require('./p0-lane-trace.cjs');
const D=(a,b)=>Math.hypot(a.x-b.x,a.z-b.z),R=x=>+x.toFixed(6);
const read=f=>fs.readFileSync(f,'utf8').replace(/^\uFEFF/,'').trim();
const cases=read(path.join(__dirname,'p0-congestion.ndjson')).split(/\r?\n/).map(JSON.parse);
const subjects=['c2195','c3548','m3596','m4149'];
const log=path.join(__dirname,'p0-congestion.json');
function checkGroup(trace,rows){
 const {hz,sense,walls}=trace,route=trace.route.map(([x,z])=>({x,z}));
 assert.equal(hz,20);assert.equal(sense,18);
 // Sufficient static geometry only. Each disk is slightly smaller than the true
 // hard radius and capped by initial separation. Soft ally spacing is excluded.
 function ring(origin,r,list){
  const spans=[];
  for(const b of list){
   const dx=b.x-origin.x,dz=b.z-origin.z,d=Math.hypot(dx,dz);
   if(d+r<b.r)return [b.id];
   if(d<=1e-6||Math.abs(d-r)>=b.r)continue;
   const a=Math.atan2(dz,dx),h=Math.acos(Math.max(-1,Math.min(1,(d*d+r*r-b.r*b.r)/(2*d*r))));
   for(let j=-1;j<=1;j++)spans.push([a-h+2*Math.PI*j+1e-9,a+h+2*Math.PI*j-1e-9,b.id]);
  }
  return cover(0,Math.PI*2,spans);
 }
 function cover(left,right,spans){
  const used=[];spans.sort((a,b)=>a[0]-b[0]);
  for(const [a,b,id]of spans){if(a>left)return null;if(b<=left)continue;left=b;used.push(id);if(left>right)return [...new Set(used)];}
  return null;
 }
 // Wall-only evidence is available in the full trace. Select real vertical
 // edges. The 0.649 margin is strictly below the 0.65 terrain radius.
 function edge(id,x){
  const points=walls.find(w=>w.id===id)?.points||[];
  for(let i=0;i<points.length;i++){
   const a=points[i],b=points[(i+1)%points.length];
   if(Math.abs(a[0]-x)<1e-5&&a[0]===b[0]&&Math.abs(a[1]-b[1])>16)
    return {x:a[0],lo:Math.min(a[1],b[1]),hi:Math.max(a[1],b[1])};
  }
  return null;
 }
 const west=edge('sr-wall-044',-115.3679808),east=edge('sr-wall-032',-98.12892361);
 function barrier(p,g,bodies){
  if(!west||!east||g.x-2<=west.x||g.x+2>=east.x)return null;
  // On the last crossing of this horizontal line before arrival, a route
  // bypassing the disks must be outside a side wall. To re-enter below
  // the line it must pass south of that wall's lower endpoint.
  const south=Math.max(west.lo,east.lo)-.649;
  const bound=p.z-south+g.z-2-south;
  if(g.z-2<=south||bound<=p.speed*4.95)return null;
  for(let j=0;j<18;j++){
   const z=6.4+j*.1;
   if(z>=p.z||z<=g.z+2||z>=Math.min(west.hi,east.hi)||z<=Math.max(west.lo,east.lo))continue;
   const spans=[];
   for(const b of bodies){
    const d=Math.sqrt(b.r*b.r-(b.z-z)**2);
    if(d>0)spans.push([b.x-d,b.x+d,b.id]);
   }
   const ids=cover(west.x+.649,east.x-.649,spans);
   if(ids)return {z:R(z),ids,bound:R(bound),budget:R(p.speed*4.95)};
  }
  return null;
 }
 function observe(p,units){
  const g=route[p.routeIndex],d=D(p,g),step=Math.max(0,Math.min(p.speed/hz,d-2))/(d||1);
  const dx=(g.x-p.x)*step,dz=(g.z-p.z)*step,dd=dx*dx+dz*dz;
  const blockers=[],inside=[],bodies=[];
  for(const u of units.values()){
   if(!u.alive||u.id===p.id)continue;
   const dist=D(p,u);
   if(u.team!==p.team&&u.team!=='N'&&['hero','minion','summon','construct','sentry','tower','base','theresisClone'].includes(u.kind)&&dist<=sense+1e-8)
    inside.push([u.id,R(dist),u.brushId??null]);
   if(u.kind!=='minion'||!(u.bodyRadius189>0))continue;
   const r=p.bodyRadius189+u.bodyRadius189,sx=p.x-u.x,sz=p.z-u.z;
   const t=dd>0?Math.max(0,Math.min(1,-(sx*dx+sz*dz)/dd)):0;
   if((sx+dx*t)**2+(sz+dz*t)**2<Math.min(r*r,sx*sx+sz*sz)-1e-6)blockers.push(u.id);
   bodies.push({id:u.id,x:u.x,z:u.z,r:Math.min(r,dist)-.0001});
  }
  const disks=bodies.filter(u=>D(g,u)<u.r);
  const arrival=d>2&&disks.length?ring(g,2,disks):null;
  let local=null;
  if(!arrival)for(const r of [.04,.1,.2,.4,.7,1,1.5,2,3]){
   if(r>=d-2)break;
   const ids=ring(p,r,bodies);if(ids){local={r,ids};break;}
  }
  const gate=!arrival&&!local?barrier(p,g,bodies):null;
  return {inside,blockers,arrival,local,gate};
 }
 const sample=trace.group.map(([id,team,lane,start,,,duration])=>{
  const first=Math.round(start*hz),last=Math.round((start+duration)*hz);
  const result={id,ticks:0,blocked:0,arrival:0,local:0,gate:0};
  let previous,firstTarget;
  for(const {tick,units}of rows){
   if(tick<=first)continue;
   const p=units.get(id);
   if(tick===last+1){
    assert.ok(p?.target&&units.get(p.target)?.alive);
    firstTarget={t:tick/hz,id:p.target};
    assert.ok(previous.includes(p.target));
    break;
   }
   assert.ok(p?.alive&&p.team===team&&p.lane===lane&&!p.target&&!p.laneTarget170&&!p.stun&&!p.root23);
   const o=observe(p,units);result.ticks++;
   assert.equal(o.inside.length>0,tick===last);
   previous=o.inside.map(v=>v[0]);
   if(o.blockers.length)result.blocked++;
   for(const k of ['arrival','local','gate'])if(o[k])result[k]++;
  }
  assert.ok(firstTarget);
  assert.equal(result.ticks,last-first);
  assert.equal(result.blocked,result.ticks);
  assert.equal(result.arrival+result.local+result.gate,result.ticks);
  return {...result,firstTarget};
 });
 const total=k=>sample.reduce((n,x)=>n+x[k],0);
 return {sample,blocked:total('blocked'),arrival:total('arrival'),local:total('local'),gate:total('gate')};
}
function movement(trace,rows){
 const points=rows.map(q=>q.units.get(trace.unit));
 assert.ok(points.every(p=>p?.alive));
 const start=points[0],last=points.at(-1),length=(p,i)=>i?D(p,points[i-1]):0;
 const lengthAll=points.reduce((sum,p,i)=>sum+length(p,i),0);
 const out={walk:R(lengthAll),net:R(D(start,last)),maxDisplacement:R(Math.max(...points.map(p=>D(p,start)))),
  start:[start.x,start.z],end:[last.x,last.z],firstHp:R(start.hp),lastHp:R(last.hp)};
 if(trace.id===4){
  const foe=rows.map(q=>q.units.get('c2086'));
  assert.ok(foe.every(v=>v?.alive&&D(v,foe[0])<1e-8));
  assert.ok(rows.every(q=>q.clear));
  assert.equal(points[0].target,'c2086');
  assert.ok(points.slice(1).every(p=>!p.target&&!p.laneTarget170&&!p.stun&&!p.root23&&p.routeIndex===13));
  out.positions=new Set(points.map(p=>p.x+','+p.z)).size;
  out.enemy=[foe[0].x,foe[0].z];
  out.damage=points.flatMap((p,i)=>i&&p.hp<points[i-1].hp?[[rows[i].tick,points[i-1].hp-p.hp]]:[]);
 }
 if(trace.id===23){
  const at=Math.round(trace.alert[5]*trace.hz)-trace.first;
  const window=points.slice(at-8*trace.hz,at+1);
  assert.equal(window.length,161);
  assert.ok(window.every(p=>p.routeIndex===12&&!p.target&&!p.laneTarget170&&!p.stun&&!p.root23));
  const walk=window.slice(1).reduce((n,p,i)=>n+D(p,window[i]),0);
  out.window=[R(walk),R(D(window[0],window.at(-1)))];
  out.ticksMoving=window.filter((p,i)=>i&&p.walkTick24===rows[i+at-160].tick).length;
  assert.deepEqual(out.window.map(x=>+x.toFixed(3)),trace.alert.slice(8));
 }
 return out;
}
function measures(dir){
 return cases.map((g,i)=>{
  const trace=JSON.parse(read(path.join(dir,'trace-after-10-'+subjects[i]+'.json')));
  assert.equal(trace.id,g.id);assert.equal(trace.unit,subjects[i]);
  assert.equal(trace.reference,digest(g));assert.deepEqual(trace.digests,g.digests);
  assert.equal(trace.hz,1/g.dt);assert.equal(trace.limit,g.limit);
  assert.deepEqual(trace.alert,(trace.loop?g.p0.loops:g.p0.lateStalls)[0]);
  if(g.id===22)assert.deepEqual(trace.group,g.p0.lateStalls);
  const data=expand(trace);
  assert.equal(data.length,trace.last-trace.first+1);
  const raw=data.map(q=>({...q,units:new Map(q.units.map(u=>[u.id,u]))}));
  const stats=g.id===22?checkGroup(trace,raw):movement(trace,raw);
  return {id:g.id,unit:trace.unit,hz:trace.hz,game:trace.reference,trace:digest(trace),
    first:trace.first,last:trace.last,frames:raw.length,stats};
 });
}
function verify(logs){
 assert.deepEqual(cases.map(g=>g.id),[4,17,22,23]);assert.equal(logs.length,4);
 assert.deepEqual(cases.map(g=>g.p0.lateStalls.length),[1,1,7,0]);
 assert.deepEqual(cases.map(g=>g.p0.loops.length),[1,0,0,1]);
 for(const [i,g]of cases.entries()){
  const row=logs[i];
  assert.equal(g.digests.core,'ede6535b9c12');assert.equal(g.limit,1800);
  assert.equal(row.game,digest(g));assert.equal(row.id,g.id);assert.equal(row.unit,subjects[i]);
  assert.equal(row.hz,1/g.dt);assert.equal(row.frames,row.last-row.first+1);
  assert.match(row.trace,/^[0-9a-f]{64}$/);
 }
 const [brush,wall,group,side]=logs;
 assert.equal(brush.frames,1205);assert.equal(brush.stats.positions,2);
 assert.equal(brush.stats.walk,187.7315);assert.equal(brush.stats.maxDisplacement,.1595);
 assert.equal(brush.stats.damage.length,10);assert.ok(brush.stats.damage.every(v=>v[1]===63));
 assert.equal(brush.stats.firstHp-brush.stats.lastHp,630);
 assert.equal(wall.frames,535);assert.equal(wall.trace,digest(require('./p0-lane-queue.json')));
 assert.equal(group.stats.sample.length,7);
 for(const [i,item] of group.stats.sample.entries()){
  const event=cases[2].p0.lateStalls[i];
  assert.equal(item.id,event[0]);assert.equal(item.ticks,Math.round(event[6]*20));
  assert.equal(item.blocked,item.ticks);assert.equal(item.arrival+item.local+item.gate,item.ticks);
  assert.equal(item.firstTarget.t,R(event[3]+event[6]+.05));
 }
 for(const k of ['blocked','arrival','local','gate'])assert.equal(group.stats[k],group.stats.sample.reduce((n,x)=>n+x[k],0));
 assert.deepEqual([group.stats.blocked,group.stats.arrival,group.stats.local,group.stats.gate],[1529,1485,22,22]);
 assert.deepEqual(side.stats.window.map(x=>+x.toFixed(3)),[6.092,.646]);
 return logs.map(g=>({id:g.id,unit:g.unit,frames:g.frames}));
}
// Frame-level interventions retain external events from the failed match.
// These diagnostics do not replace any complete game in the paired cohort.
function checkFormations(data,logs){
 const {tower,side}=data;
 for(const [q,ref] of [[tower,logs[2]],[side,logs[3]]]){
  assert.equal(q.match,ref.game);assert.equal(q.trace,ref.trace);
  assert.equal(q.id,ref.id);assert.equal(q.hz,20);
  assert.ok(q.first>=ref.first&&q.first<q.last&&q.last<=ref.last);
 }
 const {base:b,adjusted:a}=tower;
 assert.equal(side.adjusted,a.core);
 assert.equal(side.base.slice(0,12),cases[3].digests.core);
 assert.equal(b.core.slice(0,12),'99e87c7cc612');
 for(const v of [a,b]){
  assert.match(v.core,/^[a-f0-9]{64}$/);
  assert.deepEqual(v.issues,[]);assert.equal(v.loops,0);
  for(const times of Object.values(v.attacks))
   for(const [i,[n,id]]of times.entries())
    assert.ok(n>tower.first&&n<=tower.last&&(!i||n>times[i-1][0])&&id);
 }
 assert.deepEqual(b.stalls.slice().sort(),logs[2].stats.sample.map(u=>u.id).sort());
 assert.deepEqual(a.stalls,[]);assert.equal(a.steps.length,9);assert.equal(b.steps.length,0);
 assert.equal(a.risk.length,1);assert.deepEqual(a.risk[0].entered,[]);
 let distance=0;
 for(const [i,[n,d,cd,after,lock,target]]of a.steps.entries()){
  assert.equal(n,a.risk[0].tick+i+1);assert.ok(d>0&&d<=.2755);
  assert.ok(!lock&&after>0&&Math.abs(cd-after-1/tower.hz)<1e-6);
  assert.equal(target,'towerA1');distance+=d;
 }
 assert.ok(Math.abs(distance-2.25)<1e-6);
 assert.equal(a.attacks.c3085.length,4);assert.deepEqual(a.attacks.c3085,b.attacks.c3085);
 assert.deepEqual(b.attacks.m3594,[]);assert.equal(a.attacks.m3594.length,7);
 assert.ok(a.attacks.m3594.every(([,id])=>id==='towerA1'));
 const changes=a.attacks.c3270.filter(([n,id],i)=>n===b.attacks.c3270[i][0]&&id!==b.attacks.c3270[i][1]);
 assert.equal(changes.length,3);assert.deepEqual(a.attacks.m3719,[]);
 assert.equal(a.rear.locked,a.rear.through-a.rear.from+1);assert.equal(a.rear.positions,1);
 assert.equal(a.rear.sameSince,a.rear.from);assert.equal(a.rear.through,tower.last);
 const rearSeconds=(a.rear.through-a.rear.sameSince)/tower.hz;
 for(const mode of [side.alternating,side.fixed]){
  assert.equal(mode.base.loopTicks[0],31855);
  assert.deepEqual(mode.adjusted.loopTicks,[]);
  for(const v of [mode.base,mode.adjusted]){
   const t=v.maxStopped;
   assert.ok(Math.abs((t.last-t.first)/side.hz-t.seconds)<1e-6&&v.idle>=t.seconds);
   assert.ok(v.checkpoints.length>=2);
   const windows=v.checkpoints.filter((x,i,list)=>x.qualifies&&list[i-1]?.qualifies).map(x=>x.tick);
   assert.deepEqual(windows,v.loopTicks);
  }
 }
 // Keep the fixed-order failure visible. It is a different stepping
 // model and is never mixed with the actual alternating-order runs.
 const fixed=side.fixed.adjusted,closure=side.fixed.closure,alt=side.alternating.adjusted;
 assert.ok(fixed.firstStall&&fixed.idle>8&&alt.idle<=8&&!alt.firstStall);
 assert.equal(closure.frames,fixed.maxStopped.last-fixed.maxStopped.first+1);
 assert.equal(closure.closed,closure.frames);assert.equal(closure.blocked,closure.frames);
 assert.ok(closure.minReverse>1);
 return {core:a.core.slice(0,12),distance:R(distance),retargeted:changes.length,rearSeconds,
  alternatingIdle:alt.idle,fixedIdle:fixed.idle};
}
if(require.main===module){
 const [dir,mode]=process.argv.slice(2);
 if(mode==='--collect'){
  const rows=measures(dir);
  verify(rows);
  fs.writeFileSync(log,JSON.stringify(rows,null,2)+'\n');
 }
 const archived=JSON.parse(read(log));
 if(dir)assert.deepEqual(measures(dir),archived);
 console.log(JSON.stringify({records:verify(archived),formations:checkFormations(require('./p0-formations.json'),archived)}));
}
module.exports={verify,measures,cases,checkFormations};
