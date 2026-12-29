'use strict';
// 仅用于这两张 5v5 图的内存对照。实验政策按名称单独加载，绝不写回 Core 或 Config。
const assert = require('node:assert/strict');
const {runtime,forest,arena,totalXp,scrim,flip} = require('./match-lab.cjs');
const lanes = {bot:[2,1,0], mid:[5,4,3], top:[10,9,8]}, doors = [6,7];
const chains = Object.values(lanes);
function maskFor(m,team) {
  const towers = m.units.filter(u=>u.kind==='tower' && u.team===team);
  assert.equal(towers.length,11);
  for(const [lane,ids] of Object.entries({...lanes,core:doors}))for(const i of ids)
    assert.equal(towers.find(t=>t.id==='tower'+team+i)?.lane,lane);
  return towers;
}
// 实验表绑定当前两个版本的塔 ID。产品应在地图层写明每座塔的前置条件。
function protectedByOrder(u,units) {
  const prefix='tower'+u.team;
  const alive = i=>units.some(v=>v.id===prefix+i && v.alive);
  const laneOpen = chains.some(chain=>chain.every(i=>!alive(i)));
  if(u.kind==='base')return !laneOpen || doors.some(alive);
  if(u.lane==='core')return !laneOpen;
  const ids=lanes[u.lane], n=ids.indexOf(Number(u.id.slice(prefix.length)));
  return ids.slice(0,n).some(alive);
}
function policy(tag) {
  const phases = new Set(tag.split('+'));
  for(const k of phases)assert.ok(['gate','guard','purse','j2'].includes(k),k);
  const support = new WeakMap(), awarded = new WeakMap();
  return {
    transform(text) {
      function replace(before,after) {
        assert.equal(text.split(before).length,2,'实验锚点变化，需复核 '+before);
        text=text.replace(before,()=>after);
      }
      if(phases.has('gate')) {
        const start='function gate41(u,units,map){';
        replace(start,start+'if(map?.teamSize===5 && (u.kind==="tower"||u.kind==="base"))return labPolicy.locked(u,units);');
      }
      if(phases.has('guard')) {
        const t='this.t+=dt;this.updateFlying195?.();';
        replace(t,t+'labPolicy.observe(this);');
        const d='/* v52 技能对建筑减伤：普攻不受影响 */';
        replace(d,d+'if(u.kind==="tower"||u.kind==="base")n*=labPolicy.taken(this,u);');
      }
      if(phases.has('purse')){
        // 把收入从约 .25 s 的装备扫描中移出。其余装备、贡品计时及死亡规则保持现状。
        replace('if(fx.support)p.gold+=step*(fx.support===1&&s.quest<500?.3:.5);','');
        const k='/* COOLDOWN_CLOCK149X */';
        replace(k,k+`if(p.kind==='hero' && p.alive){
          const support=this.items160(p).fx.support;
          if(support)this.credit(p,dt*(support===1 && p.shop160.quest<500 ? .3 : .5),p,true);
        }`);
      }
      if(phases.has('j2')) {
        const d='this.bountyBaseDeathCredit1953(h,killer170,u);';
        replace(d,d+'labPolicy.bonus(this,h,killer170,u);');
      }
      return text;
    },
    locked: protectedByOrder,
    observe(m) {
      // 兵线在场每个 tick 记时。只算小兵及正式购买的攻城单位。
      const troops=m.units.filter(v=>v.alive && v.kind==='minion' && v.lane && !v.chess23 && !v.noBounty149f);
      for(const u of m.units)if(u.alive && (u.kind==='base'||u.kind==='tower')){
        if(troops.some(v=>v.team!==u.team && (u.kind==='base'||u.lane==='core'||v.lane===u.lane) &&
           (v.x-u.x)**2+(v.z-u.z)**2<=400+1e-8))support.set(u,m.t);
      }
    },
    taken(m,u) {
      const isOuter=u.kind==='tower' && lanes[u.lane] && u.id==='tower'+u.team+lanes[u.lane][0];
      const time=isOuter ? .65+.35*Math.min(1,Math.max(0,(m.t-120)/120)) : 1;
      return Math.min(time,m.t-(support.get(u)??-Infinity)<=2+1e-8?1:.2);
    },
    bonus(m,p,killer,victim) {
      if(p!==killer || !p.alive || m.t>150 || !p.summons.includes('smite') || !m.items160(p).fx.jungle ||
          victim.kind!=='camp' || !victim.neutral163 || victim.epic163 || victim.boss23)return;
      const n=awarded.get(p)||0;
      if(n<2){awarded.set(p,n+1);p.xp+=25;}
    }
  };
}
function compare() {
  const live=runtime(),test=runtime(42205,policy('gate'));
  const results=[];
  for(const map of [forest,arena]) {
    const old=live.begin({map,allHuman:true}).m,newM=test.begin({map,allHuman:true}).m;
    for(const team of ['A','E']){
      const sets=[old,newM].map(m=>({m,ts:maskFor(m,team),base:m.units.find(u=>u.id==='base'+team)}));
      const oldLocks=[2,5,(map===arena&&team==='A'?7:6),10];
      const out={map,team,oldLocks,masks:0,baseOpenTooSoon:0,baseClosedTooLong:0,doorDiff:0,laneDiff:0};
      for(let mask=0;mask<2048;mask++){
        for(const {ts} of sets)for(const u of ts)u.alive=!!(mask & (1<<Number(u.id.slice(6))));
        out.masks++;
        const through=[0b111,0b111000,0b11100000000].some(bits=>(mask&bits)===0);
        const expectedBase=!through || !!(mask&0b11000000);
        const [a,b]=sets.map(({m,base})=>m.structureProtected41(base));
        assert.equal(b,expectedBase);
        // 旧版顺序在两图的实际结果，供逐场塔倒时间重建对照。换地图时必须重测。
        assert.equal(a,oldLocks.some(i=>!!(mask&(1<<i))));
        if(!a&&b)out.baseOpenTooSoon++;
        if(a&&!b)out.baseClosedTooLong++;
        for(let i=0;i<11;i++)if(mask&(1<<i)){
          const [oldGate,newGate]=sets.map(({m,ts})=>m.structureProtected41(ts.find(v=>v.id==='tower'+team+i)));
          const chain=chains.find(ids=>ids.includes(i));
          const expected=chain ? chain.find(n=>mask&(1<<n))!==i : !through;
          assert.equal(newGate,expected);
          if(oldGate!==newGate)out[chain?'laneDiff':'doorDiff']++;
        }
      }
      results.push(out);
    }
  }
  return results;
}
function guard() {
  const rules=policy('gate+guard');
  const {m,local:p}=runtime(42205,rules).begin({allHuman:true});
  const tower=m.units.find(u=>u.id==='towerE5');
  const door=m.units.find(u=>u.id==='towerE6');
  m.spawnWave();
  const minion=m.units.find(u=>u.team==='A' && u.kind==='minion' && u.lane==='mid');
  const hit=(t,d,slot=null,target=tower)=>{
    m.t=t;minion.x=tower.x+d;minion.z=tower.z;
    rules.observe(m);target.hp=target.maxHp;
    m.damage(p,target,300,false,false,slot);
    return +(target.maxHp-target.hp).toFixed(4);
  };
  const hpLoss=[hit(30,21),hit(90,20),hit(92,21),hit(92.025,21),hit(120,19),hit(180,19),hit(240,19),hit(270,19,0),hit(300,19,null,door)];
  assert.deepEqual(hpLoss,[40,130,130,40,130,165,200,110,0]);
  return hpLoss;
}
function jungle() {
  const test=runtime(42205,policy('j2'));
  return [true,false].map(gear=>{
    const {m,local:p}=test.begin({allHuman:true,local:1});
    if(gear)assert.ok(m.purchase(p,'arena_1103'));
    m.t=70;
    const xp=['wolf','raptor','gromp'].map(key=>{
      const u=m.units.find(v=>v.camp===key);
      u.alive=true;u.waiting163=false;m.neutralStats163(u);
      p.x=u.x+2;p.z=u.z;
      m.damage(p,u,1e6,false,true,null,true);
      return totalXp(p);
    });
    assert.deepEqual(xp,gear?[143.75,287.5,456.25]:[95,190,325]);
    return xp;
  });
}
// 只改变试验时钟、兵位与建筑存活。每次恢复目标满血，测试同一物理包。
function boundaryMatrix(){
  const tests=[],rules=policy('gate+guard'),test=runtime(42205,rules);
  // 使用同一个裸装提丰为两边发包。陈的技能包会让后续物理包受到剑意增幅。
  const lineup=['typhon',...scrim.slice(1)];
  for(const map of [forest,arena])for(const solo of [false,true])for(const side of ['A','E']){
    const team=side==='A'?'E':'A';
    const {m,dt}=test.begin({map,solo,allHuman:true,heroes:team==='A'?lineup:flip(lineup)});
    const p=m.players.find(h=>h.team===team&&h.hero==='typhon');
    assert.ok(p&&p.items.length===0);
    const tower=i=>m.units.find(u=>u.id==='tower'+side+i);
    const outer=tower(5),inner=tower(4),door=tower(6),base=m.units.find(u=>u.id==='base'+side);
    m.spawnWave();
    for(const amount of [50,100,200,500])m.deployCost147(team,amount);
    m.departHarvester171(team,{count:1,lane:'mid',grantId:1,buyer:p.id,queuedAt:0});
    const all=m.units.filter(u=>u.kind==='minion');
    const lane=all.filter(u=>u.team===team&&u.lane==='mid');
    const ordinary=lane.find(u=>!u.costWave),cross=all.find(u=>u.team===team&&u.lane==='top');
    const ally=all.find(u=>u.team===side&&u.lane==='mid');
    let num=0,error=0;
    const hit=(t,target,troop,dist,expected,slot=null,truth=false)=>{
      for(const u of all)u.alive=false;
      assert.ok(troop);
      Object.assign(troop,{alive:true,x:target.x+dist,z:target.z});
      m.t=t;rules.observe(m);target.hp=target.maxHp;
      m.damage(p,target,300,false,truth,slot);
      const actual=target.maxHp-target.hp;
      assert.ok(Math.abs(actual-expected)<=1+1e-6,JSON.stringify({map,side,dt,t,target:target.id,troop:troop.role,dist,expected,actual}));
      error=Math.max(Math.abs(actual-expected),error);num++;
    };
    hit(15,outer,ordinary,20.01,40);
    hit(16,outer,cross,1,40);
    hit(17,outer,ally,1,40);
    ordinary.noBounty149f=true;hit(18,outer,ordinary,1,40);delete ordinary.noBounty149f;
    ordinary.chess23=true;hit(19,outer,ordinary,1,40);delete ordinary.chess23;
    hit(20,outer,ordinary,19.99,130);
    hit(30,outer,ordinary,20,130);
    hit(32-dt,outer,ordinary,20.01,130);
    hit(32,outer,ordinary,20.01,130);
    hit(32+dt,outer,ordinary,20.01,40);
    hit(35,outer,ordinary,21,22,0);
    hit(36,outer,ordinary,21,60,null,true);
    hit(40,inner,ordinary,1,0);
    hit(41,door,ordinary,1,0);
    hit(42,base,ordinary,1,0);
    const paid=new Map(lane.filter(u=>u.costWave).map(u=>[u.role,u]));
    assert.ok(paid.has('costHarvester')&&paid.has('costStone')&&paid.has('costCleaner'));
    let paidAt=50;
    for(const u of paid.values()){
      hit(paidAt,outer,u,20,130);
      paidAt+=3; // 每种兵都隔开 2 秒宽限，避免沿用上一种兵的状态。
    }
    for(const t of [120-dt,120,120+dt,180,240-dt,240,240+dt])
      hit(t,outer,ordinary,19,130+70*Math.max(0,Math.min(120,t-120))/120);
    hit(250,outer,ordinary,19,110,1);
    hit(251,outer,ordinary,19,300,null,true);
    hit(254,outer,ordinary,21,40);
    outer.alive=false;
    hit(260,inner,ordinary,21,40);
    hit(261,inner,ordinary,19,200);
    inner.alive=false;tower(3).alive=false;
    hit(262,door,cross,19,200);
    hit(263,tower(7),cross,19,200);
    door.alive=false;hit(264,base,ordinary,19,0);
    tower(7).alive=false;hit(265,base,cross,19,187.5);
    hit(268,base,cross,21,37.5);
    tests.push({map,side,hz:1/dt,num,paid:[...paid.keys()],maxError:+error.toFixed(6)});
  }
  // 同一单位前后两次裸物理包之间，技能槽伤害包可给陈叠一层剑意。
  // 直接调用 damage 的诊断，不代表 Q 在实战中能以防御塔为施法目标。
  const {m,local:p}=test.begin({allHuman:true});
  const tgt=m.units.find(u=>u.id==='towerE5');
  m.t=90;m.spawnWave();
  const troop=m.units.find(v=>v.kind==='minion'&&v.team==='A'&&v.lane==='mid');
  Object.assign(troop,{x:tgt.x,z:tgt.z+18});rules.observe(m);
  const calibration=[null,0,null].map(slot=>{
    tgt.hp=tgt.maxHp;m.damage(p,tgt,300,false,false,slot);return tgt.maxHp-tgt.hp;
  });
  assert.deepEqual(calibration,[130,72,132]);
  return {tests,chen:calibration};
}
if(require.main===module){
  const result=process.argv.includes('--boundaries')?boundaryMatrix():{gates:compare(),guard:guard(),jungle:jungle()};
  console.log(JSON.stringify(result,null,2));
}
module.exports={policy,compare,guard,jungle};
