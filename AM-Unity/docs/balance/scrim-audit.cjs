'use strict';
// node docs/balance/scrim-audit.cjs 0 300
// 只向 stdout 写一行 JSON，进度写 stderr。使用席位自带的 AI，未加速或跳过战斗 tick。
const assert = require('node:assert/strict');
if(require.main===module)process.env.ASH_BALANCE_BASELINE=process.argv.includes('--working')?'0':'1';
const {runtime,digests,scrim,flip,totalXp,forest,arena} = require('./match-lab.cjs');
const rosters = [
  scrim,
  ['mudrock','bagpipe','gdglow','typhon','silence2','hellagur','ascln','dusk','wisdel','lee'],
  ['chongyue','crownslayer','ceobe','cqbw','magallan','zuole','viviana','dionysus','ray','swire2']
];
const specs = [
  [0,forest,false],[1,forest,false],[2,forest,false],
  [0,forest,true],[0,arena,false],[1,forest,true],[2,forest,true],[0,arena,true],
  [1,arena,false],[2,arena,false],[1,arena,true],[2,arena,true]
];
const round = x => +x.toFixed(3);
function run(id,limit,tag='base',trace=false,observer=null) {
  assert.ok(Number.isInteger(id) && id>=0 && id<specs.length*2 && Number.isInteger(limit) && limit>0);
  const [lineup,map,solo] = specs[id>>1], mirrored = Boolean(id%2);
  const heroes = mirrored ? flip(rosters[lineup]) : rosters[lineup];
  const seed = 42205 + lineup;
  const assistTest=['ward','aid','purse'].includes(tag);
  const pressure=tag==='pressure';
  const experiment = ['base','march','ward'].includes(tag)?null:
    require('./policy-check.cjs').policy(pressure?'guard':tag==='aid'?'purse':tag);
  // 原伤害复跑。保留时间与兵线观测，锁定倍率为 1，逐帧从建筑血条读取净变化。
  const wouldTake=pressure?experiment.taken:null;
  if(pressure)experiment.taken=()=>1;
  const {m,dt,step} = runtime(seed,experiment).begin({solo,map,heroes});
  assert.ok(m.players.every(p=>p.bot));
  observer?.begin(m);
  // 仍从每个辅助原有 650 金中扣款，余款由 AI 自行处理。
  if(['ward','aid'].includes(tag))for(const k of [4,9])assert.ok(m.purchase(m.players[k],'arena_3865'));
  const data = {id,seed,digests,map,solo,dt,lineup,mirrored,heroes,limit,frames:[],towers:[],epics:[],orders:[],firstKill:null};
  if(tag!=='base')data.variant=tag;
  const structures=pressure?m.units.filter(u=>['tower','base'].includes(u.kind)).map(u=>({u,hp:u.hp})):[];
  if(pressure){assert.equal(structures.length,24);data.pressure=[];}
  const marching = tag==='march';
  const passed = marching && map===forest ? require('./map-audit.cjs').installGate(m) : {};
  const recovery = marching ? require('./tower-audit.cjs').probeRecovery(m,'stepReset8') : null;
  let priorXp = trace ? m.players.map(totalXp) : null;
  const campsInPlay=()=>m.units.filter(u=>u.kind==='camp'&&u.alive);
  let previousCamps=trace?campsInPlay():null;
  if(trace)data.campTrace=[];
  const prices = new Map(m.c.items.map(i=>[i.id,i.cost]));
  const players = new Map(m.players.map(p=>[p.id,{p,camps:[],levels:{},share:0}]));
  const emit = m.emit;
  m.emit = function(e) {
    const result = emit.call(this,e), rec = players.get(e.to);
    observer?.event(m,e);
    if(e.type==='towerDestroyed') data.towers.push([round(m.t),e.tower]);
    if(e.type==='objective163') data.epics.push([round(m.t),e.objective,e.action,e.team]);
    if(e.type==='costWave') data.orders.push([round(m.t),e.team,e.cost]);
    if(e.type==='heroKill36' && data.firstKill===null && e.killerKind==='hero') data.firstKill=round(m.t);
    if(e.type==='level' && rec) rec.levels[e.level]=round(m.t);
    if(e.type==='laneShare256' && rec) rec.share+=e.n;
    return result;
  };
  const snapshot = () => {
    const rows = Array.from(players.values(),({p,share})=>{
      // 库存按全价折算，和 costRate100 一致。不是累计入账金币。
      const worth = p.gold+p.items.reduce((sum,k)=>sum+(prices.get(k)||0),0);
      return [p.level,round(totalXp(p)),round(worth),p.cs,p.kills,p.deaths,p.assists||0,p.shop160?.jungle||0,share];
    });
    data.frames.push({t:round(m.t),wave:m.waveNo93||0,rows});
    console.error(id,round(m.t),'s',data.towers.length,'towers down',rows[1][7],rows[6][7],'jungle stacks');
  };
  for(let i=1;i<=Math.round(limit/dt) && !m.result;i++){
    step();
    observer?.frame(m,i,dt);
    if(pressure)for(const ref of structures){
      const u=ref.u,hp=Math.max(0,u.hp);
      if(ref.hp!==hp){
        data.pressure.push([round(m.t),u.id,round(ref.hp-hp),+wouldTake(m,u).toFixed(7)]);
        ref.hp=hp;
      }
    }
    if(marching)for(const u of m.units)if(u.alive&&u.kind==='minion'&&Array.isArray(u.route))recovery.check(u);
    for(const {p,camps} of players.values()) {
      if((p.shop160?.jungle||0)>camps.length){
        camps.push(round(m.t));
        if(trace)data.campTrace.push({t:round(m.t),hero:p.hero,team:p.team,stacks:camps.length,
          camps:previousCamps.filter(u=>!u.alive).map(u=>u.camp),
          xp:m.players.map((q,i)=>[q.hero,round(totalXp(q)-priorXp[i])]).filter(a=>a[1]>1)});
      }
    }
    if(trace){priorXp=m.players.map(totalXp);previousCamps=campsInPlay();}
    if(i%(60/dt)===0 || i===Math.round(limit/dt) || m.result) snapshot();
  }
  data.levels=Array.from(players.values(),a=>a.levels);
  data.stacks=Array.from(players.values(),a=>a.camps);
  if(marching){
    const values=Object.values(recovery.triggered);
    data.march={passed:Object.keys(passed).length,assisted:values.length,
      total:values.reduce((s,x)=>s+x,0),max:Math.max(0,...values)};
  }
  if(assistTest)data.aid=[4,9].map(k=>{const p=m.players[k];return {hero:p.hero,quest:p.shop160.quest,items:p.items};});
  data.winner=m.result||null;
  if(observer)data.p0=observer.finish(m);
  return data;
}
if(require.main===module){
  if(process.argv.includes('--openers')){
    for(const [id,heroes] of rosters.entries()){
      const {m,dt,step}=runtime(42205+id).begin({heroes});
      for(let i=0;i<1/dt;i++)step();
      console.log(JSON.stringify([1,4,6,9].map(k=>{const p=m.players[k];return [id,p.team,p.draftRole163,p.hero,p.items];})));
    }
    process.exit(0);
  }
  const args=process.argv.slice(2).filter(s=>!s.startsWith('--'));
  console.log(JSON.stringify(run(Number(args[0]||0),Number(args[1]||300),args[2],process.argv.includes('--trace'))));
}
module.exports = {run,rosters,specs};
