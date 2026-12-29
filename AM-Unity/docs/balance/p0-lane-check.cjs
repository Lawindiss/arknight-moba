'use strict';
// Independent checks on the lane at sr-wall-058. A blocked position must
// be supported by the full replay, a continuous collision barrier and the
// release controls. The unfiltered >8 s counter always remains in the report.
const assert=require('node:assert/strict');
const {expand,digest}=require('./p0-lane-trace.cjs');
const dist=(p,q)=>Math.hypot(p.x-q.x,p.z-q.z);
const round=v=>+v.toFixed(6);
const point=(x,z)=>({x,z});
// Optimistic local reachability with bodies held at measured positions.
// A free continuous route must touch an 8-connected sequence of grid cells.
// Ignore walls and the backwards limit. Relax each disk by half the cell
// diagonal, expand the goal and the search radius by the same amount.
function mayReach(p,target,bodies,reach,cell){
  const radius=3.25,pad=cell*Math.SQRT1_2,limit=(radius+pad)**2,hit=(reach+pad)**2;
  const half=Math.ceil((radius+pad)/cell),width=2*half+1;
  const blockers=[];
  for(const u of bodies)if(u!==p){
    const d=dist(p,u),r=p.bodyRadius189+u.bodyRadius189;
    if(d>radius+r)continue;
    blockers.push({x:u.x-p.x,z:u.z-p.z,r2:(Math.min(d,r)-pad-.0001)**2});
  }
  const x=target.x-p.x,z=target.z-p.z,center=half*(width+1);
  const visited=new Uint8Array(width*width),pending=[center];
  visited[center]=1;
  for(let at=0;at<pending.length;at++){
    const k=pending[at],a=k%width,b=(k-a)/width,dx=(a-half)*cell,dz=(b-half)*cell;
    if((dx-x)**2+(dz-z)**2<=hit)return true;
    for(let i=Math.max(a-1,0);i<=Math.min(a+1,width-1);i++){
      for(let j=Math.max(b-1,0);j<=Math.min(b+1,width-1);j++){
        const key=j*width+i;
        if(visited[key])continue;
        visited[key]=1;
        const sx=(i-half)*cell,sz=(j-half)*cell;
        if(sx*sx+sz*sz<=limit&&!blockers.some(o=>(sx-o.x)**2+(sz-o.z)**2<o.r2))pending.push(key);
      }
    }
  }
  return false;
}
function verifyFront(rows){
  const tested={},candidates=[];
  for(const [i,row] of rows.entries()){
    const bodies=row.units.filter(u=>u.kind==='minion'&&u.alive);
    for(const p of bodies){
      const enemy=row.units.find(u=>u.id===p.target);
      if(!enemy?.alive||p.stun||p.root23||p.attackMoveUntil153>row.t||row.tick-p.walkTick24<=12)continue;
      if(!['minion','hero'].includes(enemy.kind))continue;
      // Allow the 0.08 melee margin even to ranged attackers in this bound.
      const d=dist(p,enemy),reach=p.range+.08;
      if(d<=reach||d>reach+3)continue;
      tested[p.id]=(tested[p.id]||0)+1;
      if(!mayReach(p,enemy,bodies,reach,.04)||!mayReach(p,enemy,bodies,reach,.0125))continue;
      const next=rows[i+1].units.find(u=>u.id===p.id);
      const target=rows[i+1].units.find(u=>u.id===enemy.id);
      const shot=rows[i+2].units.find(u=>u.id===p.id);
      assert.equal(next.target,enemy.id);assert.equal(next.walkTick24,row.tick+1);
      assert.ok(next.walkUsed24>0&&dist(next,target)<=next.range);
      assert.ok(shot.target===enemy.id&&next.cd<=0&&shot.cd>0);
      candidates.push({tick:row.tick,id:p.id,target:enemy.id,range:p.range,nextDistance:round(dist(next,target))});
    }
  }
  const count=Object.values(tested).reduce((a,b)=>a+b,0);
  assert.equal(count,734);assert.equal(candidates.length,1);
  return {count,tested,candidates};
}
function verifyStop(game,trace){
  assert.equal(digest(game),trace.reference,'recording is for a different match');
  assert.deepEqual(game.digests,trace.digests);
  assert.deepEqual(game.heroes,trace.heroes);
  assert.equal(game.seed,trace.seed);assert.equal(game.id,trace.id);
  assert.deepEqual(game.p0.lateStalls,[trace.alert]);
  const [id,team,lane,start,x,z,duration]=trace.alert;
  assert.equal(id,trace.unit);assert.equal(trace.hz,40);assert.equal(game.dt,1/trace.hz);
  assert.ok(game.winner&&start>600&&duration>8);
  assert.equal(trace.first/trace.hz,start);assert.equal(trace.last/trace.hz,game.frames.at(-1).t);
  assert.equal((trace.last-trace.first)/trace.hz,duration);
  assert.equal(trace.sense,18);assert.ok(trace.radius>=28);
  const rows=expand(trace);
  assert.equal(rows.length,trace.last-trace.first+1);
  const anchor=rows[0].units.find(u=>u.id===id);
  assert.equal(+anchor.x.toFixed(3),x);
  assert.equal(+anchor.z.toFixed(3),z);
  const vertical=(id,x,lo,hi)=>{
    const vertices=trace.walls.find(w=>w.id===id).points;
    assert.ok(vertices.some(([ax,az],i)=>{
      const [bx,bz]=vertices[(i+1)%vertices.length];
      return ax===x&&bx===x&&Math.min(az,bz)<lo&&Math.max(az,bz)>hi;
    }),id);
  };
  const west=99.25828178,east=115.6353862,top=-27.17,bottom=-28.42;
  vertical('sr-wall-058',west,bottom,top);
  vertical('sr-wall-045',east,bottom,top);
  const left=west+.65-.0001,right=east-.65+.0001;
  // Use a slightly larger rectangle than the free pocket. Bound the
  // distance to unseen neighbours by the radius of the recorded sample.
  const xmin=99.90,xmax=101.18;
  assert.ok(xmin<left&&trace.radius>=30);
  const fromPocket=u=>Math.hypot(Math.max(0,xmin-u.x,u.x-xmax),Math.max(0,bottom-u.z,u.z-top));
  const corners=[xmin,xmax].flatMap(xx=>[bottom,top].map(zz=>point(xx,zz)));
  const gate=['m3456','m3457','m3455','c3549','c3547'];
  const goal=point(...trace.route[12]),old=point(...trace.route[11]);
  const fx=(goal.x-old.x)/dist(old,goal),fz=(goal.z-old.z)/dist(old,goal);
  assert.ok(fx>0&&fz>0&&goal.z-2>top);
  const last=new Map(),losses={};
  let enclosed=0,barrier=0,straight=0,maxShift=0,overlap=Infinity,nearest=Infinity;
  let minEnemyFromPocket=Infinity,minUnrecorded=Infinity;
  let consecutive=0,longest=0,first=null,lastBlocked=null,mutual=0;
  for(const row of rows){
    const units=new Map(row.units.map(u=>[u.id,u])),p=units.get(id);
    assert.ok(p.alive&&p.team===team&&p.lane===lane&&p.kind==='minion'&&p.routeIndex===12);
    assert.ok(!p.target&&!p.laneTarget170&&!(p.stun>0||p.root23>0));
    assert.ok(p.hp>0&&p.speed===6.38&&p.bodyRadius189===1.85);
    assert.ok(row.clear&&dist(anchor,p)<=.25);
    maxShift=Math.max(maxShift,dist(anchor,p));
    assert.ok(p.x>left&&p.x<xmax&&p.z>bottom&&p.z<top);
    for(const corner of corners)minUnrecorded=Math.min(minUnrecorded,trace.radius-dist(p,corner));
    for(const u of row.units)if(u.alive&&u.team!==team&&u.team!=='N'){
      nearest=Math.min(nearest,dist(p,u));
      minEnemyFromPocket=Math.min(minEnemyFromPocket,fromPocket(u));
    }
    for(const key of ['c3203','c3206','c3628','c3469']){
      const u=units.get(key),prev=last.get(key);
      if(u&&prev&&u.hp<prev.hp)losses[key]=(losses[key]||0)+1;
      last.set(key,u);
    }
    if(units.get('c3203')?.target==='c3628'&&units.get('c3628')?.target==='c3203')mutual++;
    // Shrink the effective collision disks slightly, even for an overlapping
    // start. This is conservative with respect to clearSegment's squared EPS.
    const bodies=gate.map(k=>{
      const u=units.get(k);
      assert.ok(u.alive&&u.team===p.team&&u.kind==='minion'&&u.bodyRadius189>0);
      const r=Math.min(dist(p,u),p.bodyRadius189+u.bodyRadius189)-.0001;
      const dx=Math.sqrt(r*r-(top-u.z)**2);
      return {u,r,lo:u.x-dx,hi:u.x+dx};
    });
    const [front,side]=bodies;
    const step=p.speed*game.dt/dist(p,goal);
    const ahead=point(p.x+(goal.x-p.x)*step,p.z+(goal.z-p.z)*step);
    if(dist(ahead,front.u)<front.r)straight++;
    // A disk is convex. Containing both endpoints proves an entire edge
    // impassable. West is the wall, south requires more than one unit back.
    const covered=(b,q1,q2)=>Math.max(dist(b.u,q1),dist(b.u,q2))<b.r;
    const box=covered(front,point(left,top),point(xmax,top))&&
      covered(side,point(xmax,top),point(xmax,bottom))&&
      (xmax-p.x)*fx+(bottom-p.z)*fz< -1-1e-6;
    if(box)enclosed++;
    // Check the entire horizontal cross-section, not only the two nearest
    // bodies. No body or marker is moved and no target is assigned.
    let through=left,margin=Infinity;
    for(const b of bodies){
      margin=Math.min(margin,through-b.lo);
      through=Math.max(through,b.hi);
    }
    margin=Math.min(margin,through-right);
    if(margin>0){barrier++;overlap=Math.min(overlap,margin);}
    if(box&&margin>0){
      first??=row.t;lastBlocked=row.t;consecutive++;longest=Math.max(longest,consecutive);
    }else consecutive=0;
  }
  assert.ok(Number.isFinite(nearest)&&nearest>trace.sense);
  assert.ok(minEnemyFromPocket>trace.sense&&minUnrecorded>trace.sense&&fromPocket(goal)>2);
  assert.ok(mutual>trace.hz&&(losses.c3203||0)>0&&(losses.c3628||0)>0);
  assert.ok((longest-1)/trace.hz>8&&consecutive===longest&&lastBlocked===rows.at(-1).t);
  assert.equal(longest,rows.length,'not continuously enclosed');
  assert.equal(straight,rows.length,'unobstructed direct step');
  return {id:game.id,unit:id,start,duration,endedWithMatch:true,frames:rows.length,first,lastBlocked,
    longestBlockedSeconds:(longest-1)/trace.hz,enclosed,barrier,straight,mutual,losses,
    minimumOverlap:round(overlap),maximumShift:round(maxShift),nearestEnemy:round(nearest),
    minEnemyFromPocket:round(minEnemyFromPocket),minUnrecorded:round(minUnrecorded),
    minWaypointFromPocket:round(fromPocket(goal)),front:verifyFront(rows)};
}
function verifyRelease(trace,report,digests){
  assert.deepEqual(report.trace,trace.digests);
  assert.deepEqual(report.simulated,digests);
  assert.equal(report.subject,trace.unit);
  assert.equal(report.alarm,trace.first+8*trace.hz+1);
  assert.equal(report.first,trace.first);assert.equal(report.last,trace.last);
  const expected=['follow','held','sideOnly','frontOnly','both','allies','empty','single','frontNoEnemy'];
  assert.equal(report.trials.length,expected.length*2);
  const summary=[];
  for(const hz of [20,40]){
    const subset=report.trials.filter(r=>r.hz===hz);
    assert.deepEqual(subset.map(r=>r.mode),expected);
    for(const r of subset){
      const key=r.mode+' '+hz;
      assert.equal(r.terrain,true,key);assert.deepEqual(r.errors,[],key);
      assert.ok(r.maxBack<=1+1e-6&&r.positions.length>0,key);
      assert.equal(r.release,['held','follow','single'].includes(r.mode)?null:8);
      if(['follow','held','sideOnly'].includes(r.mode))
        assert.ok(r.maxMovement<.25&&!r.acquired&&!r.point&&r.positions.at(-1)[3]===12,key);
      if(['frontOnly','both','allies'].includes(r.mode))
        assert.ok(r.firstMotion>0&&r.firstMotion<=.1&&r.acquired[0]>0&&r.acquired[0]<=.5&&r.acquired[2]<=trace.sense,key);
      if(['empty','single'].includes(r.mode))assert.ok(r.point[0]>0&&r.point[0]<=2.5&&r.point[1]===13&&r.point[2]<2,key);
      if(r.mode==='frontNoEnemy')assert.ok(r.firstMotion>0&&r.firstMotion<=.1&&!r.acquired,key);
    }
    const get=mode=>subset.find(r=>r.mode===mode);
    summary.push({hz,cases:subset.length,followMax:get('follow').maxMovement,
      motion:get('frontOnly').firstMotion,acquired:get('frontOnly').acquired,
      point:get('empty').point});
  }
  return summary;
}
module.exports={verifyStop,verifyRelease};
// Exercise the evidence checks independently of the match report. All
// negative controls mutate a private copy, never the recorded game.
if(require.main===module){
  const fs=require('node:fs'),path=require('node:path');
  const input=process.argv[2]||path.join(__dirname,'p0-congestion.ndjson');
  const trace=require('./p0-lane-queue.json'),release=require('./p0-lane-release.json');
  const game=fs.readFileSync(input,'utf8').trim().split(/\r?\n/).map(JSON.parse)
    .find(g=>digest(g)===trace.reference);
  assert.ok(game,'no matching game');
  const observed=verifyStop(game,trace);
  const results=verifyRelease(trace,release,game.digests);
  const change=(t,k,id,field,value)=>t.changes[k][3].push([id,t.fields.indexOf(field),value]);
  const negative=[
    t=>t.changes.splice(1,1),
    t=>change(t,80,'m3456','z',10),
    t=>{t.reference='another match';},
    t=>{t.changes[28][1]=false;},
    t=>change(t,293,t.unit,'target','local'),
    t=>change(t,94,'m3457','x',141),
    t=>change(t,65,t.unit,'root23',1),
    t=>change(t,66,t.unit,'x',101.1)
  ];
  for(const mutate of negative){
    const copy=structuredClone(trace);mutate(copy);
    assert.throws(()=>verifyStop(game,copy),assert.AssertionError);
  }
  const changed=structuredClone(game);
  changed.p0.lateStalls.push(trace.alert);
  assert.throws(()=>verifyStop(changed,trace),assert.AssertionError);
  const slow=structuredClone(release);
  slow.trials.find(u=>u.mode==='frontOnly').firstMotion=2;
  assert.throws(()=>verifyRelease(trace,slow,game.digests),assert.AssertionError);
  console.log(JSON.stringify({observed,results,invalidInputsRejected:negative.length+2},null,2));
}
