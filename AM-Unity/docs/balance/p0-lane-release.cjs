'use strict';
// node docs/balance/p0-lane-release.cjs <frozen-root> [trace.json] [results.json]
// Replay just the rear soldier with measured positions for its neighbours.
// The release variants hold the formation fixed and remove selected bodies
// after eight seconds. They test movement, not subsequent combat outcomes.
const fs=require('node:fs'),path=require('node:path'),assert=require('node:assert/strict');
const [root,file,out]=process.argv.slice(2);
if(root)process.env.ASH_BALANCE_ROOT=path.resolve(root);
process.env.ASH_BALANCE_BASELINE='0';
const lab=require('./match-lab.cjs');
const trace=JSON.parse(fs.readFileSync(file||path.join(__dirname,'p0-lane-queue.json'),'utf8').replace(/^\uFEFF/,''));
const round=x=>Number.isFinite(x)?+x.toFixed(7):null,dist=(a,b)=>Math.hypot(a.x-b.x,a.z-b.z);
const pos=p=>({x:p.x,z:p.z});
const subject=trace.unit;
const rows=require('./p0-lane-trace.cjs').expand(trace);
const alarm=rows.find(row=>row.tick===trace.first+8*trace.hz+1);
assert.equal(subject,trace.alert[0]);assert.equal(trace.hz,40);
assert.ok(alarm?.units&&rows.length>1);
for(let i=1;i<rows.length;i++)assert.equal(rows[i].tick,rows[i-1].tick+1);
const report={trace:trace.digests,simulated:lab.digests,subject,first:rows[0].tick,last:rows.at(-1).tick,alarm:alarm.tick,trials:[]};
const modes=['follow','held','sideOnly','frontOnly','both','allies','empty','single','frontNoEnemy'];
const run=lab.runtime(trace.seed);
for(const solo of [false,true])for(const mode of modes){
 const follow=mode==='follow',first=follow?rows[0]:alarm,main=first.units.find(u=>u.id===subject);
 const {m,dt,api,grid}=run.begin({map:trace.map||lab.arena,heroes:trace.heroes,solo,allHuman:true});
 const hz=Math.round(1/dt),stride=trace.hz/hz,release=['held','follow','single'].includes(mode)?null:8;
 const structures=m.units.filter(u=>['tower','base'].includes(u.kind)),players=m.players.slice(),opened=new Set();
 function open(row){
  for(const id of row.open)if(!opened.has(id)){
   const u=structures.find(u=>u.id===id);assert.ok(u,id);u.alive=false;u.hp=0;m.openTower255(u);opened.add(id);
  }
 }
 open(first);assert.ok(grid.current()&&m.c.balanceP0);
 m.wave=1e6;m.t=first.t-20;m.spawnWave();
 for(const team of ['A','E'])for(const fee of [50,100])m.deployCost147(team,fee);
 const kit=m.units.filter(u=>u.kind==='minion'),others=new Map();
 function actor(row){
  const v=row.kind==='hero'?players.find(u=>u.id===row.id)
   :kit.find(u=>u.team===row.team&&u.lane===row.lane&&u.role===row.role)||
    kit.find(u=>u.team===row.team&&u.lane===row.lane&&u.bodyRadius189===row.bodyRadius189);
  assert.ok(v,row.id+' '+row.role);
  if(row.id===subject)assert.equal(v.role,row.role);
  const u={...v,...row,walkTick24:-1,walkUsed24:0,ignoreHeroes170:{},cd:row.cd??0};
  if(v.route)u.route=v.route.map(pos);
  return u;
 }
 m.t=first.t;m.tickNo=Math.round(first.t/dt);
 const p=actor(main),start=pos(p),idx=p.routeIndex,goal=p.route[idx],f=m.laneForward194(p);
 assert.equal(idx,12);assert.equal(goal.x,trace.route[idx][0]);assert.equal(goal.z,trace.route[idx][1]);
 assert.equal(p.range,10);assert.equal(p.speed,6.38);assert.equal(p.bodyRadius189,1.85);
 const rowOut={mode,hz,start:round(m.t),release,terrain:m.nav.walkLine24(p,goal),positions:[],errors:[]};
 const max=follow?Math.floor((rows.length-1)/stride):14*hz;
 let travel=0,back=0,gap=Infinity;
 for(let k=1;k<=max;k++){
  const sample=follow?rows[k*stride]:first,elapsed=round(k*dt),delay=round(elapsed-(release??0));
  m.t=first.t+k*dt;m.tickNo++;open(sample);
  const neighbours=[];
  for(const row of sample.units){
   if(!row.alive||row.id===p.id||!['minion','hero'].includes(row.kind)||mode==='single')continue;
   if(mode==='frontNoEnemy'&&row.team!==p.team)continue;
   if(release!==null&&delay>0){
    if(['frontOnly','both','frontNoEnemy'].includes(mode)&&row.id==='m3456')continue;
    if(['sideOnly','both'].includes(mode)&&row.id==='m3457')continue;
    if(mode==='empty'||mode==='allies'&&row.team===p.team)continue;
   }
   if(!others.has(row.id))others.set(row.id,actor(row));
   const u=Object.assign(others.get(row.id),row,{root23:100});
   neighbours.push(u);
  }
  m.units=[...structures,p,...neighbours];m.players=neighbours.filter(u=>u.kind==='hero');
  const before=pos(p);m.minionTick170(p,dt);const walked=pos(p);m.separateMinions189(dt);
  if(!m.nav.walkLine24(before,p)||!m.nav.walkClear24(p.x,p.z)||dist(before,walked)>dt*p.speed+1e-6||dist(walked,p)>4*dt+1e-6)rowOut.errors.push([k,'step']);
  const delta=(start.x-p.x)*f.x+(start.z-p.z)*f.z;back=Math.max(back,delta);
  if(delta>1+1e-6)rowOut.errors.push([k,'reverse']);
  travel=Math.max(travel,dist(start,p));
  for(const u of neighbours)if(u.kind==='minion'){
   const r=p.bodyRadius189+u.bodyRadius189,clear=dist(p,u)-r;
   gap=Math.min(gap,clear);
   if(clear<Math.min(0,dist(before,u)-r)-1e-6)rowOut.errors.push([k,'gap',u.id]);
  }
  if(rowOut.firstMotion==null&&dist(p,start)>.25)rowOut.firstMotion=delay;
  if(k%hz===0)rowOut.positions.push([elapsed,round(p.x),round(p.z),p.routeIndex,p.target||null]);
  if(p.target){
   const foe=neighbours.find(q=>q.id===p.target);
   rowOut.acquired=[delay,p.target,round(dist(p,foe))];break;
  }
  if(p.routeIndex!==idx){rowOut.point=[delay,p.routeIndex,round(dist(before,goal))];break;}
 }
 Object.assign(rowOut,{maxBack:round(back),maxMovement:round(travel),nearest:round(gap),end:round(m.t),endPos:[round(p.x),round(p.z)],
  corrections:api.core.LaneNavigation176.lastCorrection(p)?.count||0});
 report.trials.push(rowOut);
}
require('./p0-lane-check.cjs').verifyRelease(trace,report,lab.digests);
if(out)fs.writeFileSync(out,JSON.stringify(report,null,2)+'\n');
else console.log(JSON.stringify(report,null,2));
