'use strict';
// Reproduce a turn at arena sr-wall-058 from match 17. The old stop
// detector was blind to a minion walking 48 units and ending near its start.
// node docs/balance/p0-reversals.cjs [root] [--check | --points]
const path=require('node:path'),assert=require('node:assert/strict');
const flags=process.argv.slice(2),root=flags.find(a=>!a.startsWith('--'));
process.env.ASH_BALANCE_BASELINE='0';
process.env.ASH_BALANCE_ROOT=path.resolve(root||path.join(__dirname,'../..'));
const {runtime,arena,digests,flip}=require('./match-lab.cjs');
const {specs,rosters}=require('./scrim-audit.cjs');
const id=17,[lineup,map]=specs[id>>1],heroes=flip(rosters[lineup]),seed=42205+lineup;
assert.equal(map,arena);
const removed=['A1','A2','A5','A9','A10','E1','E2','E3','E4','E5','E6','E7','E10'];
const roles=['costLamb','costBig','costVagrant','costSpsbr','melee','ranged','siege'];
const at=1333.5,waypoint=12,seconds=17,round=x=>+x.toFixed(3);
const dist=(p,q)=>Math.hypot(p.x-q.x,p.z-q.z);
function run(solo){
  const {m,dt,grid}=runtime(seed).begin({map,heroes,solo,allHuman:true});
  const structures=m.units.filter(u=>u.kind==='tower'||u.kind==='base');
  for(const id of removed){
    const b=structures.find(s=>s.id==='tower'+id);
    assert.ok(b?.alive);
    b.hp=0;b.alive=false;m.openTower255(b);
  }
  assert.ok(grid.current()&&m.c.balanceP0);
  m.t=1342.5-20;m.wave=1e6;m.spawnWave();
  for(const tier of [50,100])m.deployCost147('A',tier);
  const troops=roles.map(role=>{
    const u=m.units.find(v=>v.team==='A'&&v.lane==='top'&&v.role===role);
    assert.ok(u,role);return u;
  });
  m.players=[];
  const goal=troops[0].route[waypoint],points=[],blocked=[];
  // Classify starting positions with the map alone, before running any unit.
  for(let i=0;i<19;i++)for(let j=0;j<22;j++){
    const origin={x:93.8+.05*i,z:-34.1+.1*j};
    if(!m.nav.walkClear24(origin.x,origin.z)){blocked.push([round(origin.x),round(origin.z)]);continue;}
    const path=m.nav.walkLine24(origin,goal)?[goal]:m.nav.path(origin,goal);
    let prev=origin;
    for(const q of path){
      assert.ok(m.nav.walkClear24(q.x,q.z)&&m.nav.walkLine24(prev,q));
      prev=q;
    }
    assert.ok(dist(goal,prev)<.02,'unreachable control point '+JSON.stringify(origin));
    points.push(origin);
  }
  assert.equal(points.length,415);
  const result={hz:1/dt,points:points.length,blocked,series:[]};
  if(flags.includes('--points'))return result;
  for(const u of troops){
    const r={role:u.role,speed:u.speed,count:0,arrived:0,stopped:0,oscillated:0,maxIdle:0,maxDuration:0,examples:[]};
    for(const origin of points){
      const p={...u,...origin,routeIndex:waypoint};
      m.t=at;m.tickNo=Math.round(m.t/dt);m.units=[...structures,p];
      let travel=0,anchor=origin,worst=0,anchorT=at,loop=false,previous=false;
      const samples=[{...origin,d:0}];
      for(let step=1;step<=Math.round(seconds/dt)&&p.routeIndex===waypoint;step++){
        const prev={x:p.x,z:p.z};
        m.t+=dt;m.tickNo++;m.minionTick170(p,dt);m.separateMinions189(dt);
        const d=dist(p,prev);
        assert.ok(!p.target&&!p.laneTarget170,'unexpected engagement');
        assert.ok(m.nav.walkLine24(prev,p)&&m.nav.walkClear24(p.x,p.z),'illegal position');
        assert.ok(d<=p.speed*dt+1e-6,'over budget');
        assert.ok(p.routeIndex===waypoint||p.routeIndex===waypoint+1,'route index');
        if(dist(anchor,p)>.25){anchor={x:p.x,z:p.z};anchorT=m.t;}
        worst=Math.max(worst,m.t-anchorT);travel+=d;
        if(step%Math.round(.25/dt))continue;
        samples.push({x:p.x,z:p.z,d:travel});
        if(samples.length<=32)continue;
        const q=samples.shift(),repeat=dist(q,p)<1&&travel-q.d>=2;
        if(previous&&repeat)loop=true;
        previous=repeat;
      }
      r.count++;r.oscillated+=+loop;r.stopped+=+(worst>8+1e-7);
      r.arrived+=+(p.routeIndex===waypoint+1);
      r.maxIdle=Math.max(r.maxIdle,round(worst));
      r.maxDuration=Math.max(r.maxDuration,round(m.t-at));
      if((loop||worst>8+1e-7||p.routeIndex===waypoint)&&r.examples.length<4)
        r.examples.push({start:[round(origin.x),round(origin.z)],travel:round(travel),net:round(dist(p,origin)),idle:round(worst),loop,index:p.routeIndex});
    }
    result.series.push(r);
  }
  return result;
}
const runs=[run(true),run(false)];
assert.deepEqual(runs[0].blocked,runs[1].blocked);
console.log(JSON.stringify({digests,id,seed,heroes,wall:'sr-wall-058',seconds,runs},null,2));
if(flags.includes('--check'))for(const g of runs){
  assert.equal(g.series.length,roles.length);
  for(const r of g.series){
    assert.equal(r.arrived,g.points,r.role+' did not advance');
    assert.equal(r.oscillated,0,r.role+' was circling');
    assert.equal(r.stopped,0,r.role+' was stationary');
  }
}
