'use strict';
// node docs/balance/p0-corners.cjs [project-or-snapshot] [--check]
// 46 fixed points near 30 arena walls, with the structures present in
// game 19 at 1620.275 s. No injected path, speed or steering overrides.
const path=require('node:path'),assert=require('node:assert/strict');
const points=require('./p0-corners.json'),game=require('./p0-wall-late.json');
const dir=process.argv.slice(2).find(v=>!v.startsWith('--'));
process.env.ASH_BALANCE_BASELINE='0';
process.env.ASH_BALANCE_ROOT=path.resolve(dir||path.join(__dirname,'../..'));
const {runtime,digests,arena}=require('./match-lab.cjs');
const roles=['costVagrant','costUrchin','costSpsbrR','melee','ranged'];
const distance=(a,b)=>Math.hypot(a.x-b.x,a.z-b.z);
const at=1620.275;
function sweep(solo){
  const {m,dt,grid}=runtime(game.seed).begin({map:arena,solo,heroes:game.heroes,allHuman:true});
  const structures=m.units.filter(u=>u.kind==='tower'||u.kind==='base');
  for(const [t,id] of game.towers){
    if(t>=at)continue;
    const tower=structures.find(u=>u.id===id);
    tower.alive=false;tower.hp=0;m.openTower255(tower);
  }
  assert.equal(structures.filter(u=>!u.alive).length,11);
  assert.ok(grid.current()&&m.c.balanceP0);
  m.t=at-20;m.wave=1e6;m.spawnWave();
  for(const team of ['A','E'])for(const tier of [50,100])m.deployCost147(team,tier);
  const troops=m.units.filter(u=>u.kind==='minion');
  m.players=[];m.t=at;m.tickNo=Math.round(at/dt);
  const summary={hz:1/dt,walkers:0,passed:0,combat:0,maxIdle:0,issues:[]};
  for(const site of points)for(const team of ['A','E'])for(const role of roles){
    const source=troops.find(u=>u.team===team&&u.lane===site.lane&&u.role===role);
    assert.ok(source,role);
    const index=site[team],p={...source,x:site.x,z:site.z,routeIndex:index};
    m.units=[...structures,p];
    // Check that the original waypoint is reachable before classifying
    // a non-arrival. No result is discarded for lack of a path.
    const goal=p.route[index],nodes=m.nav.walkLine24(p,goal)?[goal]:m.nav.path(p,goal);
    assert.ok(m.nav.walkClear24(p.x,p.z)&&nodes.length,site.wall);
    let q=p;
    for(const n of nodes){
      assert.ok(m.nav.walkClear24(n.x,n.z)&&m.nav.walkLine24(q,n),site.wall);
      q=n;
    }
    assert.ok(distance(q,goal)<.02,site.wall);
    let anchor={x:p.x,z:p.z},idle=0,worst=0,walked=0;
    for(let j=0;j<Math.round(16/dt)&&p.routeIndex===index;j++){
      const prev={x:p.x,z:p.z};
      m.t+=dt;m.tickNo++;
      m.minionTick170(p,dt);
      m.separateMinions189(dt);
      const step=distance(p,prev);
      assert.ok(m.nav.walkClear24(p.x,p.z)&&m.nav.walkLine24(prev,p),site.wall);
      assert.ok(step<=p.speed*dt+1e-6,site.wall);
      assert.ok(p.routeIndex===index||p.routeIndex===index+1,site.wall);
      if(p.target||p.laneTarget170||distance(anchor,p)>.25){
        anchor={x:p.x,z:p.z};idle=0;
      }else idle+=dt;
      worst=Math.max(worst,idle);walked+=step;
    }
    const combat=structures.some(u=>u.id===(p.target||p.laneTarget170)&&u.team!==team&&u.alive);
    summary.maxIdle=Math.max(summary.maxIdle,worst);
    summary.walkers++;
    if(worst<=8+1e-7&&p.routeIndex===index+1)summary.passed++;
    else if(worst<=8+1e-7&&combat)summary.combat++;
    else summary.issues.push({site:points.indexOf(site),team,role,wall:site.wall,
      idle:+worst.toFixed(3),walked:+walked.toFixed(3),net:+distance(p,site).toFixed(3)});
  }
  summary.maxIdle=+summary.maxIdle.toFixed(3);
  return summary;
}
assert.equal(points.length,46);
assert.equal(new Set(points.map(s=>s.wall)).size,30);
const runs=[sweep(true),sweep(false)];
console.log(JSON.stringify({digests,runs},null,2));
if(process.argv.includes('--check'))for(const r of runs){
  assert.equal(r.walkers,460);
  assert.equal(r.issues.length,0,r.hz+' Hz wall recovery failed');
}
