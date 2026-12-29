'use strict';
// 随附数据与报告数值的离线自检。无须启动 Unity，不读取游戏内存或 Git，不写入文件。
const fs=require('node:fs');
const path=require('node:path');
const assert=require('node:assert/strict');
const {load,validate,summarize}=require('./scrim-summary.cjs');
const lines=file=>fs.readFileSync(path.join(__dirname,file),'utf8').replace(/^\uFEFF/,'').trim().split(/\r?\n/);
const records=file=>lines(file).map(row=>JSON.parse(row));
const sum=values=>values.reduce((a,b)=>a+b,0);
const unique=values=>new Set(values).size;
const atLeast=(list,p)=>list.filter(p).length;
function roster(){
  // 本次导出的每个字段都不含英文逗号。若格式变更，35 列断言会中止。
  const rows=lines('operator-roster.csv').slice(1).map(s=>s.split(',').map(v=>v.replace(/^"|"$/g,'')));
  const budgets={1:650,6:3500,11:8500,18:18000};
  assert.equal(rows.length,176);
  assert.equal(unique(rows.map(r=>r[0])),44);
  assert.equal(unique(rows.map(r=>[r[0],r[5]].join('/'))),176);
  assert.equal(atLeast(rows,r=>r[2]==='试炼解锁'),8);
  for(const r of rows){
    assert.equal(r.length,35);
    assert.equal(+r[8],budgets[r[5]]);
    assert.ok(+r[9]>=0 && +r[9]<=+r[8]);
    assert.ok(r.slice(11).every(x=>x!==''&&Number.isFinite(Number(x))));
  }
  return {operators:44,stages:rows.length,budgets};
}
function tenWaves(){
  const data=records('tower-ten-waves.ndjson');
  assert.equal(unique(data.map(r=>[r.map,r.hz,r.mode].join('/'))),8);
  assert.equal(data.length,8);
  for(const r of data){
    assert.equal(r.digests.core,'b39a65e92001');
    assert.equal(r.firstTen,240);assert.equal(r.stalledByWave.length,10);
    assert.equal(r.stalls,sum(r.stalledByWave));
    if(r.mode==='stepReset8')for(const k of ['invalidPoint','invalidSegment','insideCollision','routeBack','overWalkBudget'])
      assert.equal(r.gauges[k],0);
  }
  const out=['live','stepReset8'].map(mode=>{
    const g=data.filter(r=>r.mode===mode);
    return [sum(g.map(r=>r.firstTen)),sum(g.map(r=>r.stalls)),sum(g.map(r=>r.overtaken))];
  });
  assert.deepEqual(out,[[960,75,52],[960,0,3]]);
  return {unitsStallsOvertaken:out};
}
const modes=['route','active','frog','active-frog'];
function routes(input=records('jungle-routes.ndjson')){
  const key=r=>[r.mode,r.side,r.hero,Number(r.starter)].join('/');
  const byKey=new Map(input.map(r=>[key(r),r]));
  assert.equal(byKey.size,120);assert.equal(input.length,120);
  const heroes=[...new Set(input.map(r=>r.hero))];assert.equal(heroes.length,12);
  const result={};
  for(const side of ['A','E'])for(const mode of modes){
    const frog=mode.endsWith('frog'),active=mode.startsWith('active');
    const order=(frog?['wolf','gromp','blue']:['wolf','blue','gromp']).concat(['raptor','red','golem']);
    for(const starter of (side==='A'&&!frog?[false,true]:[true])){
      const group=heroes.map(hero=>byKey.get(key({mode,side,hero,starter})));
      for(const r of group){
        assert.ok(r,mode+side);
        assert.equal(r.start.includes('arena_1103'),starter);
        assert.equal(Boolean(r.accepted),active);
        if(active)assert.ok(r.accepted.length===2 && r.accepted.every(v=>Number.isInteger(v)&&v>=0));
        const n=r.camps.length;
        assert.deepEqual(r.camps.map(c=>c.key),order.slice(0,n));
        for(const [i,c] of r.camps.entries()){
          assert.ok(c.start<=c.inRange && c.inRange<=c.at && c.at<=300);
          assert.ok(c.hp>0 && c.hp<=100 && c.xp>0);
          assert.equal(c.stacks,starter?i+1:0);
          if(i)assert.equal(c.start,r.camps[i-1].at);
        }
        if(n===6)assert.ok(!r.stop);
        else {assert.equal(r.stop.reason,'death');assert.equal(r.stop.key,order[n]);}
      }
      // 包含营地死亡的当步和下一个模拟步。较早已升级也计入。
      const done=group.filter(r=>r.camps.length>=2);
      result[[side,mode,starter?'gear':'auto'].join('/')]=[done.length,
        atLeast(done,r=>r.levels[2]<=r.camps[1].at+.0250001),atLeast(group,r=>r.camps.length===6)];
    }
  }
  for(const side of ['A','E']){
    assert.deepEqual(result[side+'/route/gear'],[10,0,2]);
    assert.deepEqual(result[side+'/active/gear'],[5,0,2]);
    assert.deepEqual(result[side+'/frog/gear'],[12,12,2]);
    assert.deepEqual(result[side+'/active-frog/gear'],[5,5,2]);
  }
  const stopAt=r=>r.stop?.at??r.camps.at(-1).at;
  const differences=input.filter(r=>r.side==='A'&&r.starter).map(a=>{
    const b=byKey.get(key({...a,side:'E'}));
    assert.equal(a.camps.length,b.camps.length);
    assert.equal(a.levels[2],b.levels[2]);
    return Math.abs(stopAt(a)-stopAt(b));
  });
  assert.equal(differences.length,48);assert.equal(Math.max(...differences).toFixed(3),'1.800');
  return {count:input.length,twoCampsLevelTwoSixCamps:result};
}
function scrims(){
  const games=load();validate(games);
  const out=summarize(games),sets=Object.values(out.groups);
  const total=f=>sum(sets.map(f));
  const counts=[total(g=>g.n),total(g=>g.firstDragon.reached),total(g=>g[600].paid),total(g=>g[600].teamWaves)];
  assert.deepEqual(counts,[24,1,503,1104]);
  assert.equal(games.length,52);
  assert.equal(out.mapComparison.room.result.gapPct600.negative,6);
  assert.equal(out.mapComparison.solo.result.gapPct600.positive,5);
  assert.deepEqual(sets.map(r=>r.n),[6,6,6,6]);
  assert.equal(out.mapComparison.room.rows.length,6);
  assert.equal(out.mapComparison.solo.rows.length,6);
  assert.deepEqual(out.j2.result.atSecondStack,[3,11]);
  assert.equal(out.groups.forestRoom.lv6.support.reached,5);
  assert.equal(out.movement.length,4);assert.equal(out.long.length,8);
  assert.equal(out.long[0].unlock[1].early.toFixed(3),'321.925');
  assert.equal(atLeast(out.long,g=>!g.winner&&g.elapsed===1800),5);
  assert.ok(out.long.every(g=>g.epics.length===3&&g.epics.every(e=>e[1]==='dragon')));
  for(const id of [0,1]){
    const a=out.long.find(g=>g.id===id&&g.variant==='base');
    const b=out.long.find(g=>g.id===id&&g.variant==='gate');
    const c=out.long.find(g=>g.id===id&&g.variant==='guard');
    assert.deepEqual(a.first,b.first);
    assert.equal((c.first[0]-a.first[0]).toFixed(1),id?'2.9':'20.2');
  }
  assert.equal(out.supports.contrasts[2].pairedMedian.toFixed(2),'80.46');
  assert.equal(out.supports.contrasts[0].pairedMedian,0);
  const {all,early,none,lossFrames,weightedReductionPct}=out.pressure.total.t600;
  assert.deepEqual([all,early,none,lossFrames],[98806,35490,0,2257]);
  assert.equal(weightedReductionPct.toFixed(2),'8.24');
  const replay=atLeast(games,g=>g.variant==='pressure');
  return {baseline:counts[0],interventions:games.length-replay-counts[0],replay,tenMinuteDragonKills:counts[1],
    paid:counts[2],teamWaves:counts[3],secondStackLv2:out.j2.result.atSecondStack};
}
if(require.main===module){
  const checks={roster,tenWaves,routes,scrims};
  const names=process.argv.slice(2);
  for(const name of (names.length?names:Object.keys(checks))){
    assert.ok(Object.hasOwn(checks,name),name);
    console.log(name,JSON.stringify(checks[name]()));
  }
}
module.exports={roster,tenWaves,routes,scrims};
