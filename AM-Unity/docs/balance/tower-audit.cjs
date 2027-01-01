'use strict';
// node docs/balance/tower-audit.cjs [--combat] [--lanes] [--siege] [--recovery] [--all]
// 独立长测 node docs/balance/tower-audit.cjs --ten-waves，每场输出一行 JSON。可追加 --trace=forest-20-stepReset8。
// 所有对局和对照改动均在进程内，输出 JSON 到 stdout。相对目录用于复用主报告实验入口。
const assert = require('node:assert/strict');
const {runtime, digests, forest, arena, totalXp} = require('./match-lab.cjs');
let api;
const round = n => +n.toFixed(3);
const distance = (a,b) => Math.hypot(a.x-b.x,a.z-b.z);
const unit = (m,id) => m.units.find(u=>u.id===id);
const watch = (m,onEvent) => {
  const emit = m.emit;
  m.emit = function (e) {
    const result = emit.call(this,e);
    onEvent(e);
    return result;
  };
};
function begin(map=forest,solo=false,hero='chen') {
  // 刻意不传 scrim。普通单机会多执行一次 tick(.001)。
  api??=runtime(42205).begin({allHuman:true}).api;
  const roster = [hero,'gladiia','ceobe','exusiai','saria','ulpian','texas2','logos','schwarz','haruka'];
  const seats = roster.map((hero,i)=>({hero,id:i?'seat'+i:'local',team:i<5?'A':'E',bot:false}));
  (solo?api.ashBeginSolo87:api.ashBeginRoom)({map,grandSanctuary:true,hero,team:'A',seats});
  const {m,dt,grid} = api.live();
  assert.ok(grid.current() && m.c.unitySkills256 && m.players.length===10 && m.players.every(p=>!p.bot));
  assert.equal(dt,solo ? .05 : .025);
  if(map===forest) assert.equal(m.map.unityJungle,10);
  return {m,dt,step:()=>api.ashLocalTick()};
}

function gates(map,team) {
  const {m}=begin(map);
  const base=unit(m,'base'+team), towers=m.units.filter(u=>u.kind==='tower'&&u.team===team);
  const allowed=u=>!m.structureProtected41(u);
  const canHitBase=dead=>{
    for(const t of towers)t.alive=!dead.includes(+t.id.slice(6));
    return allowed(base);
  };
  const span=(i,j)=>distance(unit(m,'tower'+team+i),unit(m,'tower'+team+j));
  return {map,team,initial:towers.filter(allowed).map(t=>t.id),firstGoals:firstGoals(m,team,towers),
    distances:{midOuterInner:round(span(5,4)),midInnerHigh:round(span(4,3)),doors:round(span(6,7))},
    coreDistance:towers.filter(t=>t.lane==='core').map(t=>round(distance(base,t))),
    baseAfter_2_5_10_6:canHitBase([2,5,10,6]),baseAfter_2_5_10_7:canHitBase([2,5,10,7]),
    baseAfter_3_4_5_6_7:canHitBase([3,4,5,6,7])};
}
function incoming() {
  const {m}=begin(forest,false,'typhon'), p=m.players[0], t=unit(m,'towerE5');
  Object.assign(p,{x:t.x-8,z:t.z});
  m.spawnWave();
  const minion=m.units.find(u=>u.kind==='minion'&&u.team==='A'&&u.lane==='mid');
  const results=[];
  for(const sec of [15,90,120,179,240,605]) {
    m.t=sec;
    const row={sec};
    for(const present of [false,true]) {
      minion.x=t.x-(present?10:30); minion.z=t.z;
      // 直接调用伤害结算，比较完全相同的原伤包，不代表该干员的技能能选中建筑。
      row[present?'near':'empty']=[null,1].map(slot=>{
        t.hp=t.maxHp;
        m.damage(p,t,300,false,false,slot);
        return t.maxHp-t.hp;
      });
    }
    results.push(row);
  }
  return results;
}
function lock() {
  const {m,step}=begin(), p=m.players[0], t=unit(m,'towerE5');
  m.t=10;
  const start=m.t,hp=p.hp;
  const ranges=[20.01,20].map(d=>{
    Object.assign(p,{x:t.x-d,z:t.z});
    return [d,m.structureTargetValid154(t,p)];
  });
  m.structureTick154(t);
  const fired=m.events.some(e=>e.type==='attack'&&e.from===t.id&&e.to===p.id);
  p.x=t.x-29;
  for(let i=0;i<20;i++)step();
  const impact=m.events.find(e=>e.type==='structureHit154'&&e.from===t.id);
  return {ranges,fired,exit:round(distance(t,p)),afterSec:impact?round(impact.time-start):null,lost:hp-p.hp};
}
function typhon() {
  const {m,step,dt}=begin(forest,false,'typhon'), t=unit(m,'towerE5'), p=m.players[0];
  m.wave=1e6; m.t=300;
  Object.assign(p,{level:6,skillLv:[2,2,1],x:t.x-23/Math.SQRT2,z:t.z-23/Math.SQRT2});
  m.stats(p); p.hp=p.maxHp; p.mp=p.maxMp;
  assert.ok(m.nav.walkClear24(p.x,p.z));
  const cast=m.intent(p.id,{type:'skill',i:2,p:{x:t.x,z:t.z}});
  let peakStun=0,shots=0,attackRange=0,seatRange=null;
  const attack=m.attack;
  m.attack=function(actor,target,...args) {
    if(actor===p&&target===t)attackRange=Math.max(attackRange,p.range);
    return attack.call(this,actor,target,...args);
  };
  const damage=[];
  watch(m,e=>{
    if(e.type==='attack'&&e.from===t.id)shots++;
    if(e.type==='hit'&&e.from===p.id&&e.to===t.id)damage.push(e.n);
  });
  for(let i=0;i<15/dt;i++){
    step();peakStun=Math.max(peakStun,t.stun||0);
    if(i===0)seatRange=JSON.parse(api.ashUnitySeatView({team:p.team,player:p.id})).units.find(u=>u.id===p.id).range;
  }
  return {cast,dist:round(distance(p,t)),ad:p.ad,attackRange:round(attackRange),seatRange,damage,
    towerLoss:t.maxHp-t.hp,towerShots:shots,peakStun:round(peakStun)};
}
function payout(solo,allies,operator,tower=false) {
  const {m}=begin(forest,solo,'typhon'), near=m.players.slice(0,allies);
  m.t=10; m.spawnWave();
  const marker=unit(m,tower?'towerE5':'towerA5'), wave=m.units.filter(u=>u.kind==='minion'&&u.lane==='mid');
  const victims=tower?[marker]:wave.filter(u=>u.team==='E');
  const source=operator?near[0]:tower?wave.find(u=>u.team==='A'):marker;
  for(const p of near)Object.assign(p,{x:marker.x-7,z:marker.z});
  if(source.kind==='minion')Object.assign(source,{x:marker.x-4,z:marker.z});
  const before=near.map(p=>[p.gold,totalXp(p)]);
  for(const u of victims) {
    if(!tower)Object.assign(u,{x:marker.x-6,z:marker.z});
    m.damage(source,u,50000,false,true);
    assert.ok(!u.alive);
  }
  return {solo,allies,source:source.kind,victim:tower?'tower':'firstWave',
    gold:near.map((p,i)=>p.gold-before[i][0]),xp:near.map((p,i)=>totalXp(p)-before[i][1])};
}
function stationary(hero,level,variant) {
  const {m,step,dt}=begin(forest,false,hero),t=unit(m,'towerE5'), p=m.players[0];
  m.wave=1e6; m.t=10;
  if(variant!=='live'){
    const rules=m.c.structures154;
    m.c.structures154={...rules,tower:{...rules.tower,heroStep:.30,maxStacks:variant==='low'?4:8}};
  }
  Object.assign(p,{level,x:t.x-7,z:t.z-7});
  m.stats(p); p.hp=p.maxHp;
  const start=m.t, armor=p.armor, hp=p.hp, hits=[];
  watch(m,e=>{if(e.type==='structureHit154' && e.from===t.id && e.to===p.id)hits.push(round(m.t-start));});
  for(let i=0;i<30/dt&&p.alive;i++)step();
  return {hero,level,hp,armor:round(armor),variant,hits:hits.length,lethalSec:p.alive?null:hits.at(-1)};
}
// 只在实验对局里分别控制重新寻路、主动步进、单位间推挤。
// 不消除碰撞，不瞬移，仍走原移动函数和每帧的移动预算。
function probeRecovery(m,mode) {
  const towers=m.units.filter(p=>p.kind==='tower'),states=new WeakMap(),triggered={};
  const combined=mode==='stepReset8';
  const move=m.move,forward=m.laneForward194;
  let marching=null;
  m.move=function(p,...args){
    const previous=marching;
    marching=p;
    try {return move.call(this,p,...args);}
    finally {marching=previous;}
  };
  m.laneForward194=function(p) {
    if(states.get(p)?.until>this.t && ((mode==='step'||combined) && marching===p || mode==='separate' && marching!==p))return null;
    return forward.call(this,p);
  };
  return {triggered,check(p){
    const x=p.x,z=p.z,t=m.t,index=p.routeIndex;
    if(!states.has(p))states.set(p,{x,z,t,index,until:-1});
    const s=states.get(p);
    if(t-s.t<.75-1e-8)return;
    if(!p.target&&!p.laneTarget170&&!(p.stun>0||p.root23>0)&&s.index===index&&distance(s,p)<.8&&
       towers.some(q=>q.alive&&q.team===p.team&&distance(q,p)<(combined?8:5))) {
      s.until=t+.5;
      // 仅刷新路线对象的引用，触发游戏已有 changed 分支，所有实际坐标保持不变。
      if(mode==='reset'||combined)p.route=p.route.slice();
      triggered[p.id]=(triggered[p.id]||0)+1;
    }
    Object.assign(s,{x,z,t,index});
  }};
}
function lanes(map,solo,mode=null,oneSide=null) {
  const {m,step,dt}=begin(map,solo), spawned=[],contact={},firstDeath={},all=new Map(),anchor=new Map();
  const longest=new Map();
  if(oneSide){
    m.t=7; m.wave=1e6; m.players=[]; m.spawnWave();
    m.units=m.units.filter(u=>m.isStructure154(u)||(u.team===oneSide&&u.kind==='minion'));
    spawned.push(m.t);
    for(const p of m.units)if(p.kind==='minion')all.set(p.id,p);
  }
  const probe=mode?probeRecovery(m,mode):null;
  for(let i=0,last=0;i<65/dt;i++) {
    step();
    if((m.waveNo93||0)>spawned.length){
      spawned.push(round(m.t));
      for(const p of m.units)if(p.kind==='minion')all.set(p.id,p);
    }
    for(const e of m.events) {
      if(e.id<=last)continue;
      last=e.id;
      const to=all.get(e.to);
      if(e.type!=='hit'||!all.has(e.from)||!to||!(e.n>0))continue;
      contact[to.lane]??=round(m.t);
      if(!to.alive)firstDeath[to.lane]??=round(m.t);
    }
    // 每帧检查首波。无目标且未离开半径 0.25 的锚点超过 8 秒记作疑似停滞。
    for(const p of all.values())if(p.alive){
      if(probe)probe.check(p);
      if(!p.firstWave93)continue;
      const a=anchor.get(p);
      if(!a||p.laneTarget170||distance(a,p)>.25)anchor.set(p,{x:p.x,z:p.z,at:m.t});
      else longest.set(p,Math.max(longest.get(p)||0,m.t-a.at));
    }
  }
  const stalled=[];
  for(const [p,a] of anchor)if(p.alive&&m.t-a.at>8){
    const nearest=m.units.filter(u=>u.kind==='tower'&&p.team===u.team)
      .sort((a,b)=>distance(p,a)-distance(p,b))[0];
    stalled.push({id:p.id,lane:p.lane,team:p.team,role:p.role,x:round(p.x),z:round(p.z),
      stillSec:round(m.t-a.at),nearest:nearest.id,dist:round(distance(p,nearest)),
      routeIndex:p.routeIndex,pathNodes:m.nav.path(p,p.route[p.routeIndex]).length});
  }
  const stallsOver8=[...longest.entries()].filter(([,sec])=>sec>8).map(([p,sec])=>[p.id,round(sec)]);
  return {map,solo,mode,oneSide,spawned,contact,firstDeath,stalled,stallsOver8,triggered:probe?.triggered};
}
function firstGoals(m,team,towers) {
  return m.map.lanes.map(lane=>{
    const [a,b]=team==='A'?lane.points:lane.points.slice().reverse();
    const length=distance(a,b),tower=towers.slice().sort((u,v)=>distance(u,b)-distance(v,b))[0];
    const dx=(b.x-a.x)/length,dz=(b.z-a.z)/length,radii=[1.7,1.7,1.7,1.85];
    // 只检验普通兵出生点静态可走性与同列中心距，不修改任何单位。
    const formations=[0,2,-2].map(lateral=>{
      const points=(lateral?[9.45,7.15,4.85,2.55]:[9,7,5,3]).map((along,i)=>{
        const side=(i%2?-1:1)*lateral;
        return {x:a.x+along*dx-side*dz,z:a.z+along*dz+side*dx};
      });
      const margins=[];
      for(let i=0;i<points.length;i++)for(let j=0;j<i;j++)
        margins.push(distance(points[i],points[j])-radii[i]-radii[j]-1);
      return {lateral,blocked:points.flatMap((q,i)=>m.nav.walkClear24(q.x,q.z)?[]:[i]),
        minGapAfterComfort:round(Math.min(...margins))};
    });
    return {lane:lane.id,first:[b.x,b.z],walkable:m.nav.walkClear24(b.x,b.z),
      nearest:tower.id,distance:round(distance(tower,b)),segment:round(length),
      initialGaps:[9,7,5,3].map(offset=>round(length-offset)),formations};
  });
}
function spawnCorrections(map) {
  const {m}=begin(map),add=m.add,changed=[];
  let count=0;
  m.add=function(obj,...args){
    if(obj.kind!=='minion')return add.call(this,obj,...args);
    const before={x:obj.x,z:obj.z},valid=this.nav.walkClear24(obj.x,obj.z);
    const created=add.call(this,obj,...args);
    count++;
    if(!valid||distance(before,created)>1e-6)changed.push({id:created.id,team:created.team,lane:created.lane,
      before:[round(before.x),round(before.z)],valid,after:[round(created.x),round(created.z)],
      legal:this.nav.walkClear24(created.x,created.z),shift:round(distance(before,created))});
    return created;
  };
  m.t=7;
  m.spawnWave();
  assert.equal(count,24);
  return {map,count,changed};
}
function tenWaves(map,solo,mode,trace=false) {
  const {m,dt,step}=begin(map,solo),probe=mode?probeRecovery(m,mode):null;
  const towers=m.units.filter(p=>p.kind==='tower'), first=new Map(),live=new Map(),waves=[];
  const traces=[];
  const gauges={invalidPoint:0,invalidSegment:0,insideCollision:0,routeBack:0,routeSkip:0,overWalkBudget:0};
  const details={},front=new Map(),seconds=310;
  // 只计第 1 至 10 波。后续波继续正常生成，救援也继续生效。
  const record=(key,p)=>{
    gauges[key]++;
    details[key]??=[p.id,round(m.t),round(p.x),round(p.z)];
  };
  watch(m,e=>{
    if(e.type==='laneRecovery176'&&first.has(e.from))record('insideCollision',first.get(e.from).p);
  });
  for(let tick=0;tick<seconds/dt;tick++){
    step();
    if((m.waveNo93||0)>waves.length){
      const wave=m.waveNo93,slots={};
      assert.equal(wave,waves.length+1);
      for(const p of m.units)if(p.kind==='minion'&&p.alive&&!live.has(p)){
        const key=p.team+p.lane;
        (slots[key]??=[]).push(p.role);
        const s={p,key,wave,x:p.x,z:p.z,index:p.routeIndex,anchor:null,worst:0,reverse:0,maxReverse:0};
        live.set(p,s);
        if(wave<=10)first.set(p.id,s);
      }
      assert.equal(Object.keys(slots).length,6);
      for(const arr of Object.values(slots))assert.deepEqual(arr.sort(),['melee','melee','ranged','siege']);
      waves.push(round(m.t));
    }
    for(const [p,s] of live){
      if(!p.alive){live.delete(p);continue;}
      if(probe)probe.check(p);
      if(s.wave>10)continue;
      const dx=p.x-s.x,dz=p.z-s.z;
      if(!m.nav.walkClear24(p.x,p.z))record('invalidPoint',p);
      else if((dx||dz)&&!m.nav.walkLine24(s,p))record('invalidSegment',p);
      if(p.routeIndex<s.index)record('routeBack',p);
      if(p.routeIndex>s.index+1)record('routeSkip',p);
      // walkUsed24 是主动步行预算，避让推挤另有预算。倒退则看最终净位移在当前路段的投影。
      if(p.walkTick24===m.tickNo&&p.walkUsed24>p.speed*dt+1e-6)record('overWalkBudget',p);
      const f=p.routeIndex===s.index&&!p.target&&!p.laneTarget170?m.laneForward194(p):null;
      const forward=f?dx*f.x+dz*f.z:0;
      s.reverse=forward< -1e-6?s.reverse-forward:0;
      s.maxReverse=Math.max(s.maxReverse,s.reverse);
      Object.assign(s,{x:p.x,z:p.z,index:p.routeIndex});
      if(!s.anchor||p.laneTarget170||p.target||distance(s.anchor,p)>.25)s.anchor={x:p.x,z:p.z,t:m.t};
      if(m.t-s.anchor.t>s.worst){
        s.worst=m.t-s.anchor.t;
        if(s.worst>8){
          const nearest=towers.filter(q=>q.alive&&q.team===p.team).sort((a,b)=>distance(a,p)-distance(b,p))[0];
          s.where=[round(p.x),round(p.z),nearest?.id,nearest?round(distance(nearest,p)):null];
        }
      }
      // 同路同侧后波已有兵越过己侧检查线，前波仍有活兵从未越过。只数落后单位，避免重复。
      if(trace&&p.laneTarget170){
        s.firstTarget??=round(m.t);
        s.targetFrames=(s.targetFrames||0)+1;
      }
      if((p.team==='A'?1:-1)*(p.x+p.z)>=-40){
        s.passed=true;
        front.set(s.key,Math.max(front.get(s.key)||0,s.wave));
      }else if(!s.passed&&!s.overtaken&&front.get(s.key)>s.wave){
        s.overtaken=true;
        if(trace)traces.push({id:p.id,lane:s.key,role:p.role,wave:s.wave,byWave:front.get(s.key),
          at:round(m.t),age:round(m.t-waves[s.wave-1]),x:round(p.x),z:round(p.z),
          target:p.laneTarget170||null,firstTarget:s.firstTarget??null,targetSeconds:round((s.targetFrames||0)*dt),
          maxIdle:round(s.worst),triggers:probe?.triggered[p.id]||0});
      }
    }
  }
  assert.equal(first.size,240);
  assert.ok(m.t>=seconds-1e-5);
  const rows=[...first.values()],stalls=rows.filter(s=>s.worst>8);
  const triggers=rows.map(s=>probe?.triggered[s.p.id]||0);
  return {map,hz:1/dt,mode:mode||'live',end:round(m.t),waves,firstTen:first.size,
    stalledByWave:waves.slice(0,10).map((_,i)=>stalls.filter(s=>s.wave===i+1).length),
    stalls:stalls.length,worst:round(Math.max(...rows.map(s=>s.worst))),
    top:stalls.sort((a,b)=>b.worst-a.worst).slice(0,5).map(s=>[s.wave,s.p.id,s.key,round(s.worst),s.where]),
    overtaken:rows.filter(s=>s.overtaken).length,neverPassed:rows.filter(s=>!s.passed).length,
    reversed:rows.filter(s=>s.maxReverse>.01).length,maxReverse:round(Math.max(...rows.map(s=>s.maxReverse))),
    triggers:triggers.reduce((a,b)=>a+b,0),helped:triggers.filter(Boolean).length,maxTries:Math.max(...triggers),
    gauges,details,...(trace?{traces,unpassedWithTargetHistory:rows.filter(s=>!s.passed&&s.targetFrames).length,
      unpassedUnengaged:rows.filter(s=>!s.passed&&!s.targetFrames).map(s=>[s.p.id,s.key,
        round(s.x),round(s.z),s.index,round(s.worst),probe?.triggered[s.p.id]||0])}:{})};
}
function siege(map,team,at,rate) {
  // 单向压力。不改塔基与出生点，移除干员、野怪、对方兵线，关闭后续造兵。
  const {m,step,dt}=begin(map);
  m.t=at; m.wave=1e6; m.players=[]; m.spawnWave();
  m.units=m.units.filter(u=>m.isStructure154(u)||(u.team===team&&u.kind==='minion'));
  const tier=Math.floor(at/90);
  const out=m.map.lanes.map(l=>{
    const tower=m.units.find(u=>u.kind==='tower'&&!u.inner&&u.team!==team&&u.lane===l.id);
    // 此场只有普通兵，给外塔改 AD 可单独模拟对普通兵的加成。
    tower.ad*=1+Math.min(.48,rate*tier);
    return {id:tower.id,lane:l.id,shots:0,first:null,stop:null,loss:null};
  });
  watch(m,e=>{
    if(e.type!=='attack')return;
    const row=out.find(r=>r.id===e.from);
    if(row&&row.stop===null){row.shots++; row.first??=round(m.t-at);}
  });
  for(let i=0;i<105/dt&&out.some(r=>r.stop===null);i++){
    step();
    for(const r of out)if(r.stop===null){
      const t=unit(m,r.id);
      if(!t.alive||!m.units.some(q=>q.alive&&q.kind==='minion'&&q.lane===r.lane)){
        r.loss=t.maxHp-t.hp; r.stop=round(m.t-at);
      }
    }
  }
  const stragglers=m.units.filter(u=>u.alive&&u.kind==='minion').map(u=>[u.id,u.lane,round(u.x),round(u.z)]);
  return {map,team,at,tier,rate,out,stragglers};
}
function guardedTarget(immune,initial){
  const {m,step,dt}=begin(forest,false,'typhon'),t=unit(m,'towerE5'),p=m.players[0],q=m.players[1];
  m.wave=1e6;m.t=300;
  Object.assign(p,{level:6,skillLv:[2,2,1],x:t.x-23/Math.SQRT2,z:t.z-23/Math.SQRT2});
  m.stats(p);p.hp=p.maxHp;p.mp=p.maxMp;
  Object.assign(q,{x:t.x-7,z:t.z-7});
  assert.ok(m.nav.walkClear24(q.x,q.z)&&m.structureTargetValid154(t,q));
  t.cd=initial;
  // 仅本次攻击目标塔屏蔽普通眩晕写入。客户端实现应集中于控制结算入口。
  if(immune)Object.defineProperty(t,'stun',{get(){return 0;},set(){},configurable:true});
  assert.ok(m.intent(p.id,{type:'skill',i:2,p:{x:t.x,z:t.z}}));
  const fire=[],impact=[],inbound=[];
  watch(m,e=>{
    if(e.type==='attack'&&e.from===t.id){assert.equal(e.to,q.id);fire.push(round(m.t-300));}
    if(e.type==='structureHit154'&&e.from===t.id)impact.push(round(m.t-300));
    if(e.type==='hit'&&e.to===t.id)inbound.push([round(m.t-300),e.from,e.n]);
  });
  let stun=0;
  for(let i=0;i<15/dt;i++){
    q.hp=q.maxHp;
    step();
    assert.ok(q.alive);
    if(t.stun>0)stun++;
  }
  assert.equal(inbound.length,10);
  assert.equal(t.maxHp-t.hp,1400);
  return {immune,initial,fire,impact,stunFrames:stun};
}
module.exports={probeRecovery};
if(require.main===module&&process.argv.includes('--stun')){
  const results=[0,.3,.6,.9].map(cd=>{
    const active=guardedTarget(false,cd),immune=guardedTarget(true,cd);
    assert.equal(active.stunFrames,150);assert.equal(immune.stunFrames,0);
    assert.equal(active.fire.length,immune.fire.length);
    assert.equal(round(active.fire[0]-immune.fire[0]),cd===.9?.275:0);
    return {active,immune};
  });
  console.log(JSON.stringify({digests,results}));
}else if(require.main===module&&process.argv.includes('--typhon')){
  // 同一落点、同一重弹指令。300 秒时早期保护已结束，仅剩无兵条件。
  const before=typhon();
  const test=require('./policy-check.cjs').policy('guard');
  api=runtime(42205,test).begin({allHuman:true}).api;
  const after=typhon();
  assert.deepEqual([before.dist,after.dist,before.towerShots,after.towerShots],[23,23,0,0]);
  assert.equal(before.damage.length,10);assert.equal(after.damage.length,10);
  assert.equal(before.towerLoss,1400);assert.equal(after.towerLoss,280);
  console.log(JSON.stringify({digests,before,after}));
}else if(require.main===module&&process.argv.includes('--ten-waves')){
  const trace=process.argv.find(a=>a.startsWith('--trace='));
  let runs=0;
  for(const map of [arena,forest])for(const solo of [true,false])for(const mode of [null,'stepReset8']){
    const name=[map===arena?'arena':'forest',solo?20:40,mode||'live'].join('-');
    if(trace&&!trace.slice(8).split(',').includes(name))continue;
    console.log(JSON.stringify({digests,...tenWaves(map,solo,mode,!!trace)}));
    runs++;
  }
  assert.ok(runs,'--trace 的示例值为 forest-20-stepReset8 或 arena-40-live');
}else if(require.main===module){
  const enabled=k=>process.argv.includes('--all')||process.argv.includes('--'+k);
  const results={digests,gates:[],incoming:incoming(),lock:lock(),typhon:typhon(),payouts:[]};
  for(const map of [forest,arena])for(const team of ['A','E'])results.gates.push(gates(map,team));
  results.spawnCorrections=[forest,arena].map(spawnCorrections);
  for(const solo of [false,true])for(const operator of [false,true]){
    for(const n of [1,2])results.payouts.push(payout(solo,n,operator));
    results.payouts.push(payout(solo,2,operator,true));
  }
  if(enabled('lanes')){
    results.lanes=[];
    for(const map of [forest,arena])for(const solo of [false,true])results.lanes.push(lanes(map,solo));
  }
  if(enabled('recovery')){
    results.recovery=[];
    for(const mode of ['live','reset','separate','step'])for(const side of ['A','E'])
      results.recovery.push(lanes(arena,false,mode,side));
    for(const map of [forest,arena])for(const solo of [false,true])
      results.recovery.push(lanes(map,solo,'stepReset8'));
  }
  if(enabled('combat')){
    results.combat=[];
    for(const hero of ['typhon','eyja','chen','hsguma'])for(const level of [1,6,12,18])
      for(const variant of ['live','low','ramp'])results.combat.push(stationary(hero,level,variant));
  }
  if(enabled('siege')){
    results.siege=[];
    for(const team of ['A','E']) {
      results.siege.push(siege(arena,team,7,0));
      for(const at of [7,367,727,1087])for(const rate of at===7?[0]:[0,.04,.05])
        results.siege.push(siege(forest,team,at,rate));
    }
  }
  console.log(JSON.stringify(results,null,2));
}
