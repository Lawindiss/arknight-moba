'use strict';
// node docs/balance/p0-probes.cjs <AM-Unity or a frozen resource tree> [--quick]
// No gameplay source is patched. Synthetic positions and clocks isolate each rule.
const assert=require('node:assert/strict');
const {execFileSync}=require('node:child_process');
const path=require('node:path');
process.env.ASH_BALANCE_ROOT=path.resolve(process.argv[2]||'.');
process.env.ASH_BALANCE_BASELINE='0';
const {runtime,digests,forest,arena,scrim}=require('./match-lab.cjs');
const {begin}=runtime();
const round=n=>+n.toFixed(4);
const world=(map=forest,solo=false,heroes=scrim,local=0)=>begin({map,solo,heroes,local,allHuman:true});
function full(map){
  const {m}=world(map),result={map,states:0,checks:0,falseOpen:0,falseClosed:0,initiallyOpen:[]};
  for(const team of ['A','E']){
    const objects=[...Array(11)].map((_,i)=>m.units.find(u=>u.id==='tower'+team+i));
    const base=m.units.find(u=>u.id==='base'+team);
    for(const u of [...objects,base])if(!m.structureProtected41(u))result.initiallyOpen.push(u.id);
    function check(u,locked){
      const actual=!!m.structureProtected41(u);
      result.checks++;
      if(actual&&!locked)result.falseClosed++;
      if(!actual&&locked)result.falseOpen++;
    }
    for(let mask=0;mask<2048;mask++){
      objects.forEach((u,i)=>{u.alive=!!(mask&(1<<i));});
      const lanes=[[2,1,0],[5,4,3],[10,9,8]];
      const through=lanes.some(row=>row.every(i=>!objects[i].alive));
      for(const lane of lanes)lane.forEach((i,k)=>{
        if(objects[i].alive)check(objects[i],lane.slice(0,k).some(j=>objects[j].alive));
      });
      for(const i of [6,7])if(objects[i].alive)check(objects[i],!through);
      check(base,!through||objects[6].alive||objects[7].alive);
      result.states++;
    }
    for(const o of objects)o.alive=true;
  }
  return result;
}
function sight(map){
  const {m,local:p}=world(map);
  m.t=10;
  const [x,z,end]=map===forest?[-104,42,-120]:[76,-51,60];
  assert.ok(m.purchase(p,'arena_3865'));
  Object.assign(p,{x,z});
  const cast=!!m.itemActive160(p,0,{x:end,z}),w=m.wards160?.[0];
  const brushes=m.map.brushes;
  return {map,centers:brushes.length,invalid:brushes.filter(b=>!m.nav.walkClear24(b.x,b.z)).map(b=>b.id),
    cast,distance:w?round(Math.hypot(w.x-p.x,w.z-p.z)):null,cooldown:(p.shop160.cd.arena_3865||m.t)-m.t};
}
function ward(solo){
  const {m,local:p}=world(forest,solo);
  m.t=10;
  const [a,b]=m.players.slice(5,7);
  assert.ok(m.purchase(p,'arena_3865'));
  Object.assign(p,{x:0,z:0});Object.assign(a,{x:0,z:12});Object.assign(b,{x:0,z:14});
  assert.ok(m.itemActive160(p,0,{x:0,z:12}));
  const w=m.wards160[0];
  const visibleOnTop=!!m.itemWardVisible160(a.team,w);
  a.cd=1;
  b.items=['arena_3179'];m.stats(b);
  const old=[a.gold,b.gold];
  assert.ok(m.intent(b.id,{type:'attack',p:{x:w.x,z:w.z}}));
  m.itemUpdate160(.5);
  assert.ok(w.hp<=0);
  return {hz:solo?20:40,visibleOnTop,bystander:a.gold-old[0],finisher:b.gold-old[1]};
}
function combat(solo){
  const {m,dt,local:p,api}=world(forest,solo,['ascln',...scrim.slice(1)]);
  m.tick(dt);m.t=30;m.wave=9999;
  const u=m.players[5];
  for(const q of [p,u]){
    for(let level=1;level<=6;level++){
      if(level>1){q.xp=280+100*(level-2);m.levelUp(q);}
      while(q.points>0)assert.ok([2,0,1,3].some(i=>m.learn(q,i)));
    }
    m.stats(q);q.hp=q.maxHp;q.mp=q.maxMp;
  }
  u.gold+=10000;assert.ok(m.purchase(u,'arena_3111'));
  p.x=p.z=u.z=0;u.x=6;m.tick(dt);
  assert.equal(api.ashOrder({type:'skill',i:1,p:{x:u.x,z:u.z,target:u.id},target:u.id}),'ok');
  for(let i=0;i<12&&!(u.stun>0);i++)m.tick(dt);
  assert.ok(u.stun>0);
  const stun=round(u.stun);
  const {m:s,local:t}=world(forest,solo);
  s.t=10;t.summons=['barrier','heal'];
  s.shield23(t,t,400,4);
  assert.ok(s.summon(t,0));
  return {hz:1/dt,tenacity:u.itemStats160.tenacity,stun,afterBarrier:round(t.shield)};
}
function tribute(solo){
  const {m,dt,local:p}=world(forest,solo,scrim,4);
  assert.ok(m.purchase(p,'arena_3865'));
  Object.assign(m.players[3],{x:p.x+1,z:p.z});
  const marks=[];
  for(let i=1;i<=900/dt&&marks.length<2;i++){
    m.t=i*dt;m.itemUpdate160(dt);
    if(m.t<32||p.shop160.tributes<1)continue;
    m.supportQuest160(p);
    if([500,1000].includes(p.shop160.quest))marks.push(round(m.t));
  }
  return {hz:1/dt,marks};
}
const out={digests,buildings:[forest,arena].map(full),sight:[forest,arena].map(sight),
  ward:[false,true].map(ward),combat:[false,true].map(combat),tribute:[false,true].map(tribute)};
if(!process.argv.includes('--quick')){
  const run=(file,...args)=>execFileSync(process.execPath,[path.join(__dirname,file),...args],
    {encoding:'utf8',windowsHide:true,maxBuffer:4*1024*1024}).trim();
  for(const mode of ['support','ledger','wolf'])out[mode]=JSON.parse(run('jungle-audit.cjs',mode));
  const names=['arena-20','arena-40','forest-20','forest-40'].map(s=>s+'-live').join(',');
  out.march=run('tower-audit.cjs','--ten-waves','--trace='+names).split(/\r?\n/).map(s=>JSON.parse(s));
  assert.deepEqual(out.ledger.digests,digests);
  assert.equal(out.march.length,4);
  for(const row of out.march)assert.deepEqual(row.digests,digests);
}
console.log(JSON.stringify(out,null,2));
