'use strict';
// node tools/tests/unity-combat-parity254.cjs [2.5.4/game] [new-report.json]
// Recorded order payloads correspond to LocalPlay.AttackTarget and MobileAttacks.
// Runs production rules, embedded bridge, team projection and real navigation.
// No Unity/QuickJS launch, frame rendering or native input injection.
const fs=require('node:fs'),path=require('node:path'),assert=require('node:assert/strict'),vm=require('node:vm'),crypto=require('node:crypto');
const dir=path.resolve(process.argv[2]||process.env.ASH254_GAME||'D:/CodexBuild/ark-moba-sync197/.local/rel254/b3/game');
const assets=path.resolve(__dirname,'../../unity/Assets/Resources');
const sha=x=>crypto.createHash('sha256').update(x).digest('hex');
const read=(d,p)=>fs.readFileSync(path.join(d,p),'utf8');
const official=f=>read(dir,f),port=f=>read(assets,f);
const runtime=official('moba_single.html').match(/data-runtime-05="([^"]+)"/)[1];
const bundle=official(runtime),server=official('lan-core.cjs'),cfgText=official('lan-config.json');
assert.equal(sha(server),'8df4dafc4f560401eb86c93f00dc6a09f78182625954fca68fe7046508f24061');
assert.equal(sha(cfgText),'94b37f22537b58b773b64142cb0fe664efae3667481c0db4436c11f32a8f9b74');
assert.equal(sha(bundle),'f600154772715d40c0d3d67545cb4e20c20b3fe701246ce9e851e928a0b4387e');
const offline=bundle.split('const CORE23=(()=>{const module={exports:{}};')[1].split('return module.exports;})();')[0];
const live=['Match/Core.bytes','Match/Draft.bytes','Match/Studio.bytes','LocalMatch.js.txt','Match/Config.bytes'];
const files=Object.fromEntries(live.map(f=>[f,port(f)]));
const cfg=JSON.parse(cfgText),unityConfig=JSON.parse(files['Match/Config.bytes']);
assert.deepEqual(cfg.heroes,unityConfig.heroes);
const duel='prts-duel149h',arena='summoners-rift-14-1',forest='sanctuary-forest-185';
const copy=o=>JSON.parse(JSON.stringify(o));
const context=(str,bridge=false)=>{
  const x=vm.createContext({module:{exports:{}},Math:Object.create(Math)});
  vm.runInContext("let seed254=0;Math.random=()=>((seed254=(Math.imul(seed254,1664525)+1013904223)>>>0)/4294967296)",x);
  if(bridge){for(const f of live.slice(0,-1))vm.runInContext(files[f],x,{filename:f});x.ashCatalog(unityConfig);}
  else vm.runInContext(str,x,{filename:'official.cjs'});
  return x;
};
const engines=[context(server),context(offline),context('',true)];
const coord=u=>({x:u.x,z:u.z});
function setup(index,hero,map=duel,team='A',grand=false,shared=false){
  const vmx=engines[index],embedded=index===2;
  const against=team==='A'?'E':'A';
  const seats=[{id:'local',hero,team,theresisTrialUnlocked:true,summons:['flash','ignite']},
    {id:'other',hero:'chen',team:against,summons:['flash','heal']}];
  vm.runInContext('seed254=42205',vmx);
  let m;
  if(embedded){
    vmx.ashBegin({map,seats,team,grandSanctuary:grand});
    m=vm.runInContext('battle',vmx);
  }else{
    const c=shared?unityConfig:cfg;
    const base={...c,...copy(c.maps17[map]),training176:false,devSandbox:false};
    if(grand)engines[2].ashGrandSanctuary(base);
    if(shared)engines[2].ashTowerHulls254(base);
    m=new vmx.module.exports.Match(base,seats,{fillAI:true});
  }
  m.t=20;m.wave=1e9;m.init23=true;
  // Keep non-participants at spawn. No hit, path, attack, visibility or skill is mocked.
  m.ai=()=>{};
  const p=m.players.find(v=>v.id==='local'),u=m.players.find(v=>v.id==='other');
  for(const [j,v] of [p,u].entries()){
    Object.assign(v,{x:j*5,z:0,level:18,skillLv:[5,5,3],passiveLv:5,points:0});
    m.stats(v);v.hp=v.maxHp;v.mp=v.maxMp;
  }
  for(const v of m.units)if(v.kind==='tower')v.cd=100;
  const order=cmd=>embedded?vmx.ashOrder(copy(cmd))==='ok':!!m.intent(p.id,copy(cmd));
  const cast=(i,aim=u,id)=>order({type:'skill',i,p:coord(aim),...(id?{target:id}:{})});
  const attack=(v,cursor=true)=>order({type:'attack',target:v.id,p:coord(v),...(cursor?{action:'cursorAttack'}:{})});
  const step=ticks=>{if(embedded)vmx.ashStep(ticks);else for(let j=0;j<ticks;j++)m.tick(.05);};
  const snapshot=()=>embedded?JSON.parse(vmx.ashUnityTeamView(team)):copy(m.snapshot(team));
  const row=v=>snapshot().units.find(x=>x.id===v.id);
  return {m,p,u,order,cast,attack,step,snapshot,row,vmx,embedded};
}

function findWall(m,key){
 const points=m.map.walls23;
 for(const w of points){
  if(w.collision===false||w.blocking28===false)continue;
  if(key && w.id!==key)continue;
  for(let i=0;i<w.points.length;i++){
   const a=w.points[i],b=w.points[(i+1)%w.points.length],dx=b.x-a.x,dz=b.z-a.z,L=Math.hypot(dx,dz);
   if(L<2)continue;
   const x=(a.x+b.x)/2,z=(a.z+b.z)/2;
   if(!key&&Math.hypot(x,z)>80)continue;
   for(const dir of [-1,1]){
    const at=d=>({x:x+dir*d*dz/L,z:z-dir*d*dx/L});
    const clear=d=>m.nav.walkClear24(at(d).x,at(d).z);
    if(clear(3)&&clear(5)&&clear(7)&&!clear(-1)&&!clear(-2)&&!clear(-3))return {id:w.id,start:at(3),aim:at(-3),retreat:at(7)};
   }
  }
 }throw Error('No interior wall segment on '+m.map.id);
}
function wallCase(o,hero,key){
 const {m,p,u,order,cast,row,step}=o;
 const w=findWall(m,key);
 Object.assign(p,w.start);Object.assign(u,{x:0,z:0});
 const slot=hero==='ulpian'?2:1;
 const ok=cast(slot,w.aim);assert(ok,'cast '+hero+' near '+w.id);
 const points=[];let anchor;
 for(let i=0;i<22;i++){
   if(i===13 && hero==='ulpian'){
     anchor=coord(p.anchor);
     assert(m.nav.walkClear24(anchor.x,anchor.z),'anchor inside '+w.id);
     if(o.embedded){assert.equal(row(p).ulpianR,2);assert.deepEqual(row(p).anchor,anchor);}
     assert(cast(2,w.aim),'R2');
   }
   step(1);points.push(coord(p));assert(m.nav.walkClear24(p.x,p.z),hero+' stuck on tick '+i+' in '+w.id);
 }
 const end=coord(p);
 assert(order({type:'moveTo',...w.retreat}));
 step(24);
 const moved=Math.hypot(p.x-end.x,p.z-end.z);
 assert(moved>1,'no exit '+w.id);
 return {hero,wall:w.id,start:w.start,aim:w.aim,anchor,end,exit:coord(p),path:sha(JSON.stringify(points))};
}

const out={task:'UNITY-MIG-03-R4',version:'2.5.4',engines:['server','offline','embedded'],seed:42205,tickMs:50,
  sha256:{runner:sha(fs.readFileSync(__filename)),runtime:sha(bundle),server:sha(server),offline:sha(offline),config:sha(cfgText),
    ...Object.fromEntries(live.map(f=>[f,sha(files[f])]))},maps:{},cases:[],
  limitations:['Deterministic Node VM, not native QuickJS, device input or rendered indicators.',
    '5v5 terrain differs. Wall replay uses the same exported Unity terrain in both reference cores, plus separate original-board checks.',
    'Fixtures set combatants, levels, cooldowns for unattended towers, and suppress AI decisions and waves. No changes to skills or damage.']};
function run(id,options,exercise,idx=[0,1,2]){
 const data={};
 for(const i of idx){
   const context=setup(i,...options);
   try{data[out.engines[i]]=copy(exercise(context));}
   catch(e){console.error(id,out.engines[i]);throw e;}
 }
 for(const i of idx.slice(1))assert.deepEqual(data[out.engines[i]],data[out.engines[idx[0]]],id+' '+out.engines[i]);
 out.cases.push({id,data});console.log('PASS',id);
}
const hits=(m,u)=>m.events.filter(e=>e.type==='hit'&&e.to===u.id).map(e=>e.n);
const remaining=(row,v)=>{const w=row(v);assert(w,'target missing in view');assert(Math.abs(w.hp-v.hp)<1.001,'stale hp');return w.hp};
for(const map of [duel,arena,forest]){
 const before=cfg.maps17[map].map,after=unityConfig.maps17[map].map;
 out.maps[map]={wallCounts:[before.walls23.length,after.walls23.length],sameGeometry:JSON.stringify(before)===JSON.stringify(after)};
 for(const team of ['A','E'])for(const cursor of [false,true]){
   run('wisdel/'+map+'/'+team+'/'+(cursor?'cursor':'direct'),['wisdel',map,team],({m,p,u,attack,step,row})=>{
     const towers=m.units.filter(x=>x.kind==='tower'&&x.team!==team);
     const t=towers[5]||towers[0],d=team==='A'?-1:1;
     p.x=t.x+d*9;p.z=t.z+d*9;u.x=t.x+d;u.z=t.z+d;
     assert(m.nav.walkClear24(p.x,p.z)&&m.ewLegalTarget195(p,t)&&row(t));
     const hp=t.hp;assert(attack(t,cursor));step(12);
     const targets=m.events.filter(e=>e.type==='ew195'&&e.action==='launch').map(e=>e.target);
     assert.deepEqual(copy(targets),[t.id]);assert.equal(hp-t.hp,55);
     return {targets,loss:hp-t.hp,shown:remaining(row,t),bystanderLoss:u.maxHp-u.hp};
   });
 }
}
for(const [slot,values] of [[0,[112,126,141,155,170]],[1,[95,107,119,131,143]],[2,[369,432,498]]]){
 for(const [j,want] of values.entries())run('gladiia/'+'QER'[slot]+'/'+(j+1),['gladiia'],({m,p,u,cast,step,row})=>{
   p.skillLv[slot]=j+1;assert(cast(slot,u,slot===2?u.id:undefined));step(slot===2?100:8);
   const loss=u.maxHp-u.hp;
   assert.equal(loss,want);assert.equal(hits(m,u).length,slot===2?3:1);
   return {loss,damage:hits(m,u),shown:remaining(row,u),position:coord(u)};
 });
}
for(const z of [2.1,-2.2,2.21,-2.35])run('gladiia/hook/'+z,['gladiia'],({p,u,cast,step})=>{
 u.z=z;assert(cast(0,{x:5,z:0}));step(12);
 const loss=u.maxHp-u.hp;
 assert.equal(loss,Math.abs(z)<=2.2?170:0);assert.equal(u.x<5,loss>0);return {loss,position:coord(u)};
});
run('gladiia/R/tower-rejected',['gladiia'],({m,p,u,cast})=>{
 const t=m.units.find(v=>v.kind==='tower'&&v.team!==p.team);
 p.x=t.x-4;p.z=t.z-4;const mana=p.mp;
 assert(!cast(2,t,t.id));assert.equal(mana,p.mp);return {target:t.id,spent:mana-p.mp};
});
run('gladiia/R/stun',['gladiia'],({m,p,u,cast,step})=>{
 assert(cast(2,u,u.id));step(10);m.control23(p,'stun',.5);step(92);
 const cancelled=m.events.some(e=>e.type==='gladiia171'&&e.stage==='rCancel');
 assert(cancelled);assert.equal(u.hp,u.maxHp);assert(p.skillCd[2]>0);return {cancelled,damage:hits(m,u),cooldown:p.skillCd[2]};
});
for(const clones of [false,true])for(const dir of [-1,1])run('theresis/'+(clones?'RQ':'Q')+'/'+dir,['theresis'],({m,p,u,cast,step,row})=>{
 u.x=5*dir;if(clones)assert(cast(2));assert(cast(0));step(20);
 const n=m.events.filter(e=>e.type==='theresisQ'&&e.phase==='hit'&&e.to===u.id).length;
 assert.equal(n,clones?4:1);assert.equal(u.maxHp-u.hp,clones?663:498);
 return {count:n,damage:hits(m,u),shown:remaining(row,u)};
});
run('theresis/E/shield-orb',['theresis',forest],({m,p,u,cast,step})=>{
 const v=m.players.find(x=>x.id!==u.id&&x.team===u.team);
 Object.assign(v,{x:0,z:6,bot:false,connected:true,level:18,skillLv:[5,5,3]});
 m.stats(v);v.hp=v.maxHp;u.hp=1;assert(cast(1));assert.equal(v.hp,v.maxHp);
 assert(cast(0));step(17);assert(!u.alive);assert(cast(1,v));step(18);
 const stages=m.events.filter(e=>e.type==='theresisE').map(e=>e.phase);
 assert(stages.includes('shieldStart')&&stages.includes('recastReady')&&stages.includes('orbHit'));
 assert.equal(hits(m,v).length,1);assert(v.hp<v.maxHp);
 return {stages,damage:hits(m,v),shield:m.events.find(e=>e.phase==='shieldStart').value};
});
run('ulpian/Q',['ulpian'],({m,p,u,cast,step,row})=>{
 assert(cast(0));step(16);assert.equal(u.maxHp-u.hp,194);return {damage:hits(m,u),shown:remaining(row,u)};
});
run('ulpian/E/empower',['ulpian'],({m,p,u,cast,attack,step})=>{
 p.hp-=600;u.x=2;const hp=p.hp;assert(cast(1));assert(attack(u));step(16);
 assert.equal(u.maxHp-u.hp,110);assert.equal(p.hp-hp,318);return {damage:hits(m,u),recovery:p.hp-hp};
});
run('ulpian/R/return',['ulpian'],({m,p,u,cast,step,row,embedded})=>{
 assert(cast(2));step(16);const anchor=coord(p.anchor);
 if(embedded){assert.equal(row(p).ulpianR,2);assert.deepEqual(row(p).anchor,anchor);}
 const mana=p.mp;assert(cast(2));assert.equal(p.mp,mana);step(12);
 assert.deepEqual(copy(hits(m,u)),[179,203]);assert.deepEqual(coord(p),anchor);
 if(embedded)assert.equal(row(p).ulpianR,1);
 return {anchor,end:coord(p),damage:hits(m,u),shown:remaining(row,u)};
});
for(const map of [arena,forest])for(const hero of ['ines','gladiia','ulpian']){
 run('walls/official/'+map+'/'+hero,[hero,map],o=>wallCase(o,hero),[0,1]);
 run('walls/port/'+map+'/'+hero,[hero,map,'A',false,true],o=>wallCase(o,hero));
 if(map===forest)run('walls/grand/'+hero,[hero,map,'A',true,true],o=>wallCase(o,hero,'top-headrace'));
}

function towerPath(index,map,grand){
 const {m,p,u,order,attack,step,vmx,embedded}=setup(index,'wisdel',map,'A',grand);
 const grid=embedded && map!==duel?vm.runInContext('walkGrid',vmx):null;
 if(embedded && map!==duel)assert(grid && grid.current(),'missing walk grid '+map);
 const towers=m.units.filter(v=>v.kind==='tower'),t=towers.find(v=>v.id===(map===duel?'towerE0':'towerE5'));
 const missing=towers.filter(v=>!m.constructor.towerHull255(m.nav,v)).map(v=>v.id);
 const open=towers.filter(v=>m.nav.walkClear24(v.x,v.z)).map(v=>v.id);
 p.x=t.x-5;p.z=t.z-5;
 assert(order({type:'moveTo',x:t.x+5,z:t.z+5}));
 let closest=Infinity;
 for(let j=0;j<35;j++){step(1);closest=Math.min(closest,Math.hypot(p.x-t.x,p.z-t.z));}
 assert(order({type:'move',x:0,z:0}));step(1);
 p.x=t.x-9;p.z=t.z-9;t.hp=1;
 assert(attack(t));step(18);assert(!t.alive&&t.hp===0);
 const after=m.nav.walkClear24(t.x,t.z);
 if(grid){
   assert(grid===vm.runInContext('walkGrid',vmx)&&grid.current(),'discarded walk grid after tower death');
   for(let x=-5;x<=5;x+=.5)for(let z=-5;z<=5;z+=.5){
     assert.equal(grid.point(t.x+x,t.z+z),m.nav.walkClear24(t.x+x,t.z+z),'stale walk grid');
   }
   assert(grid.point(t.x,t.z)&&grid.segment(p,t),'tower still blocked');
 }
 return {board:map,grand,tower:t.id,total:towers.length,missing,open,closest,after};
}
out.movement=[];
for(const map of [duel,arena,forest]){
 const a=towerPath(0,map,false),b=towerPath(1,map,false);
 assert.deepEqual(copy(a),copy(b));
 const migration=map===forest?[false,true]:[false];
 for(const grand of migration){
   const modern=towerPath(2,map,grand);
   const passed=modern.missing.length===a.missing.length && modern.open.length===a.open.length &&
      modern.after && (map===duel||modern.closest>1);
   out.movement.push({server:a,offline:b,embedded:modern,passed});
   console.log(passed?'PASS':'FAIL','tower hulls',map,grand?'grand':'base','expected',a.total-a.missing.length,'actual',modern.total-modern.missing.length,'distance',modern.closest);
 }
}
out.passed=out.movement.every(r=>r.passed);

if(process.argv[3])fs.writeFileSync(process.argv[3],JSON.stringify(out,null,2)+'\n',{flag:'wx'});
console.log('UNITY-MIG-03-R4',out.cases.length,'matched cases,',out.movement.filter(x=>!x.passed).length,'tower geometry mismatches');
if(!out.passed)process.exitCode=1;
