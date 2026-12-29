'use strict';
// 受控结算、自动购买与一级清野样本。只改本进程中的试验场，不写游戏文件。
const assert = require('node:assert/strict');
const {runtime,digests,scrim,totalXp,arena,forest,flip} = require('./match-lab.cjs');
const {begin,config} = runtime(42205,process.argv[3]==='purse'?require('./policy-check.cjs').policy('purse'):null);
const pool = ['crownslayer','texas2','gladiia','ines','mlynar','ascln','bagpipe','zuole','chen','viviana','ray','skadi'];
const camps = ['wolf','blue','gromp','raptor','red','golem'];
const r = v => +v.toFixed(4);
function setup(hero='gladiia',solo=false,map=forest,mirror=false) {
  const hs = scrim.filter(h=>h!==hero);
  hs.splice(1,0,hero);
  const heroes=hs.slice(0,10);
  return begin({heroes:mirror?flip(heroes):heroes,allHuman:true,local:mirror?6:1,solo,map});
}
function prepare(m,p,key) {
  const u=m.units.find(v=>v.team==='N' && [v.camp,v.kind,v.epic163].includes(key));
  u.alive=true;u.respawn=0;u.waiting163=false;m.neutralStats163(u);
  Object.assign(p,{x:u.x+3,z:u.z});
  return u;
}
function ledger({item=null,ally=false,map=forest}={}) {
  const {m,step,local:p}=setup('gladiia',false,map);
  if(item)assert.ok(m.purchase(p,item));
  step();
  // 将中立目标置于最低成长档，冻结时钟，排除持续收入。直接触发致死结算，不代表实际清野时间。
  m.t=70;
  const q=m.players[2];
  const wallet = () => [p.gold,totalXp(p),q.gold,totalXp(q),m.pool100.A];
  return [...camps,'crab','dragon','baron'].map(key=>{
    const u=prepare(m,p,key);
    if(ally)Object.assign(q,{x:u.x+2,z:u.z+2});
    const prev=wallet();
    m.damage(p,u,1e6,false,true,null,true);
    assert.ok(!u.alive);
    const [gold,xp,friendGold,friendXp,cost]=wallet().map((n,i)=>r(n-prev[i]));
    return {key,gold,xp,friendGold,friendXp,cost,spawn:u.first163,respawn:u.respawn};
  });
}
function open(hero,starter,solo=false,mirror=false) {
  const x=setup(hero,solo,forest,mirror), {api,m,step,local:p}=x;
  if(starter)assert.equal(m.purchase(p,'arena_1103'),true);
  else assert.equal(api.ashOrder({type:'autoEquip171',enabled:true}),'ok');
  step();
  assert.ok(p.summons.includes('smite'));
  return x;
}
function wolf(hero,starter) {
  const {m,dt,local:p,api,step}=open(hero,starter);
  // 同等级、无加点、无队友协助，首击前摆在狼旁。保留固有被动、装备和野怪反击。
  m.t=55;m.wave=1e4;
  const u=prepare(m,p,'wolf');
  m.stats(p);p.hp=p.maxHp;
  const startGold=p.gold;
  let smite=false;
  for(let i=0;i<60/dt&&p.alive&&u.alive;i++) {
    if(!p.target || i%40===0)api.ashOrder({type:'attack',target:u.id,p:{x:u.x,z:u.z}});
    if(u.hp<=m.itemSmiteDamage160(p) && !smite)
      smite=m.summon(p,1,u,u.id);
    if(u.alive)step();
  }
  return {hero,starter,buy:p.items.slice(),startGold,seconds:u.alive?null:r(m.t-55),hpPct:r(p.hp/p.maxHp*100),
    smite,xp:r(totalXp(p)),stacks:p.shop160.jungle};
}
function support(solo) {
  const {m,step,dt}=setup('gladiia',solo);
  const p=m.players[4],q=m.players[9],late=m.players[3];
  assert.ok(m.purchase(p,'arena_3865'));
  assert.ok(m.purchase(late,'arena_3865'));
  late.shop160.quest=500; // 只模拟第二档判定条件，不附加任务金币。
  const before=[p.gold,q.gold,late.gold];
  // 过掉基础收入起算点，两人均静止在泉水。无兵、无贡品、无自动购买。
  m.t=30.1;m.wave=1e4;
  for(let i=0;i<120/dt;i++)step();
  assert.equal(p.shop160.quest,0);
  const result={hz:1/dt,normal:r(q.gold-before[1]),withSupport:r(p.gold-before[0]),at500:r(late.gold-before[2])};
  if(process.argv[3]==='purse')assert.deepEqual([result.normal,result.withSupport,result.at500],[192,228,252]);
  return result;
}
function check() {
  const plain=ledger(), gear=ledger({item:'arena_1103'}), pair=ledger({item:'arena_1103',ally:true});
  for(const item of ['arena_1101','arena_1102'])assert.deepEqual(ledger({item}),gear);
  assert.deepEqual(ledger({item:'arena_1103',map:arena}),gear);
  const six=rows=>['gold','xp','friendGold','friendXp','cost'].map(k=>rows.slice(0,6).reduce((n,o)=>n+o[k],0));
  assert.deepEqual(six(plain),[530,670,0,0,40]);
  assert.deepEqual(six(gear),[530,837.5,0,0,40]);
  assert.deepEqual(six(pair),[530,418.75,48,418.75,40]);
  const auto=pool.map(hero=>{
    const {m,local:p}=open(hero,false);
    return [hero,p.items.join('+'),p.gold,!!m.items160(p).fx.jungle];
  });
  const builtIn=Object.entries(config.heroes).filter(([,h])=>
    h.recommendedBuild149m?.some(i=>/^arena_(110[123]|3865)$/.test(i))).map(([k])=>k);
  return {digests,gear,plainSix:six(plain),gearSix:six(gear),pairSix:six(pair),auto,builtIn};
}
// 六营行进对照。以十个无 AI 席位从出生点出发，禁刷兵，使用玩家移动和攻击指令。
// route 只用普攻与惩戒。active 单独增加第一、第二技能的固定尝试顺序，不做第二次购买。
function route(hero,starter,active=false,frog=false,mirror=false) {
  const {m,api,step,local:p}=open(hero,starter,false,mirror);
  assert.equal(p.team,mirror?'E':'A');assert.equal(p.hero,hero);
  m.wave=1e5;
  if(!starter)assert.equal(api.ashOrder({type:'autoEquip171',enabled:false}),'ok');
  const start=p.items.slice(),record={hero,starter,start,levels:{},camps:[],minHP:100};
  if(active)record.accepted=[0,0];
  const order=frog ? ['wolf','gromp','blue',...camps.slice(3)] : camps;
  for (const key of order) {
    const u=m.units.find(a=>a.camp===key && (mirror?-1:1)*(a.home.x+a.home.z)<0);
    assert.ok(u?.neutral163,key);
    const distance=()=>Math.hypot(p.x-u.x,p.z-u.z);
    const row={key,start:r(m.t)};
    let lastOrder=-Infinity,smite=false,seen=false;
    while (p.alive && m.t<300) {
      // waiting163 同时表示尚未首刷与已死待重生，必须确认见过存活态。
      if(u.alive)seen=true;
      else if(seen)break;
      if(m.t-lastOrder>=.25-1e-8){
        if(active)while(p.points>0 && [0,1,2,3].some(i=>m.learn(p,i))){}
        if(!u.alive || distance()>Math.min(9,p.range)){
          if(!p.dest && distance()>.5)api.ashOrder({type:'moveTo',x:u.home.x,z:u.home.z});
        }else{
          let cast=false;
          if(active)for(const i of [0,1]){
            if(!(p.skillLv[i]>0) || p.skillCd[i]>0)continue;
            if(api.ashOrder({type:'skill',i,target:u.id,p:{x:u.x,z:u.z,target:u.id}})==='ok'){
              record.accepted[i]++;cast=true;break;
            }
          }
          if(!cast && (!p.target || p.target!==u.id))api.ashOrder({type:'attack',target:u.id,p:{x:u.x,z:u.z}});
          row.inRange??=r(m.t);
        }
        lastOrder=m.t;
      }
      if(u.alive && !smite && u.hp<=m.itemSmiteDamage160(p) && distance()<=10.8)smite=!!m.summon(p,1,u,u.id);
      if(seen && !u.alive)break;
      step();
      record.minHP=Math.min(record.minHP,r(p.hp/p.maxHp*100));
      if(p.level>1)record.levels[p.level]??=r(m.t);
    }
    if(!p.alive || u.alive || !seen) {
      record.stop={reason:p.alive?'timeout':'death',key,at:r(m.t),x:r(p.x),z:r(p.z),gap:r(distance())};
      break;
    }
    Object.assign(row,{at:r(m.t),smite,xp:r(totalXp(p)),hp:r(p.hp/p.maxHp*100),stacks:p.shop160.jungle});
    record.camps.push(row);
  }
  assert.deepEqual(p.items,start);
  return record;
}
const mode=process.argv[2]||'ledger';
const routes=['route','active','frog','active-frog'];
assert.ok(['wolf','support','ledger',...routes].includes(mode));
if(routes.includes(mode)){
  const selected=process.argv.slice(3).filter(v=>!v.startsWith('--'));
  const autoOnly=process.argv.includes('--auto-only'),stamp=process.argv.includes('--stamp');
  const mirror=process.argv.includes('--mirror'),gearOnly=(!autoOnly&&mode.endsWith('frog'))||process.argv.includes('--gear-only');
  assert.ok(!(gearOnly&&autoOnly),'choose one opening build');
  for(const hero of (selected.length?selected:pool)){
    assert.ok(pool.includes(hero));
    // frog 默认使用打野装。--auto-only 以同一系统首购比较蓝第二和蛙第二。
    for(const starter of (gearOnly?[true]:autoOnly?[false]:[false,true]))
      console.log(JSON.stringify({mode,side:mirror?'E':'A',...(stamp?{digests}:{}),
        ...route(hero,starter,mode.startsWith('active'),mode.endsWith('frog'),mirror)}));
  }
}else{
  const result=mode==='wolf'?pool.flatMap(h=>[wolf(h,false),wolf(h,true)]):mode==='support'?[support(false),support(true)]:check();
  console.log(JSON.stringify(result,null,2));
}
