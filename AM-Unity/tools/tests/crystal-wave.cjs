'use strict';
// Run with node tools/tests/crystal-wave.cjs from the Unity source tree.
const fs=require('node:fs'),vm=require('node:vm'),path=require('node:path'),zlib=require('node:zlib'),assert=require('node:assert/strict');
const root=path.resolve(__dirname,'../..'),asset=name=>fs.readFileSync(path.join(root,'unity/Assets/Resources',name));
assert.deepEqual(asset('Match/Core.bytes'),fs.readFileSync(path.join(root,'game/lan-core.cjs')));
const game=vm.createContext({module:{exports:{}}});
for(const file of ['Match/Core.bytes','Match/Draft.bytes','Match/Studio.bytes','LocalMatch.js.txt']){
 vm.runInContext(asset(file).toString('utf8'),game,{filename:file});
}
game.ashCatalog(JSON.parse(asset('Match/Config.bytes')));
const raw=asset('Sanctuary92/Map.bytes');
game.layer=JSON.parse(raw[0]===31?zlib.gunzipSync(raw):raw);
const checked=vm.runInContext('const VERIFY_NEW=true;'+verifyWaves.toString()+';'+allWaves.toString()+';allWaves(layer)',game);
console.log('CRYSTAL_WAVE_PASS',checked.map(r=>[r.tag,r.groups.length,r.groups.reduce((s,g)=>s+g.count,0)]));
function verifyWaves(tag, run, options) {
 const m=run(options), lanes=m.map.lanes;
 const check=(v,msg)=>{if(!v)throw new Error(tag+' '+msg)};
 const dist=(a,b)=>Math.hypot(a.x-b.x,a.z-b.z);
 const base=t=>m.units.find(u=>u.team===t&&u.kind==='base');
 const orig=JSON.stringify(lanes), groups=[];
 function batch(label,action,count,side,first,extra=false){
  const old=m.units.length;action();
  const units=m.units.slice(old).filter(p=>p.kind==='minion'&&!p.boss23);
  check(units.length===count,label+' size '+units.length+' vs '+count);
  let min=Infinity,max=0,space=Infinity,paths=0;
  for(const u of units){
   const b=base(u.team),r=dist(u,b),route=u.route;
   check(!side||side===u.team,label+' team');
   check(!u.dead&&u.alive&&u.hp>0&&u.speed>0,label+' state '+u.role);
   check(u.firstWave93===first,label+' first wave '+u.id);
   check(m.nav.walkClear24(u.x,u.z),label+' in a solid');
   if(VERIFY_NEW){
    check(r<(m.map.teamSize===5?(extra?15:11):(extra?6:3)),label+' too far '+r);
    const ref=lanes.find(l=>l.id===u.lane).points;
    const expected=u.team==='A'?ref:ref.slice().reverse();
    check(dist(b,route[0])<.01&&u.routeIndex===1,label+' missing crystal waypoint');
    check(route[0]!==b&&route!==ref&&dist(u,route[1])>1,label+' corrupt route');
    const start=dist(b,expected[0])>.01?1:0;
    check(JSON.stringify(route.slice(start))===JSON.stringify(expected),label+' lost an existing lane point');
    if(m.nav.walkLine24(u,route[1])) paths++;
   }
   min=Math.min(min,r);max=Math.max(max,r);
   for(const v of units)if(v!==u){space=Math.min(space,dist(u,v));if(VERIFY_NEW)check(u.route!==v.route,'shared route')}
  }
  if(VERIFY_NEW)check(space>1.4,label+' collision '+space);
  check(JSON.stringify(lanes)===orig,label+' modified global path');
  groups.push({label,count:units.length,min,max,space,paths,units:units.map(p=>[p.id,p.team,p.role,p.lane,p.hp,p.maxHp,p.armor,p.mr,p.range,p.ad,p.speed,p.atkCd,p.gold,p.firstWave93,p.costWave,p.costName,p.expires171,p.name])});
  return units;
 }
 const n=lanes.length;
 if(options.training){
  const toggle=minions=>check(ashOrder({type:'training176',action:'controls',minions})==='ok','toggle minions');
  toggle(false);const start=m.units.length;m.spawnWave();check(start===m.units.length,'disabled waves');
  toggle(true);
 }
 const first=batch('opening',()=>m.spawnScheduled149p(),8*n,null,true);
 const rein=lanes[0].id;
 const h=batch('harvesters',()=>{
   for(const t of ['A','E'])for(let k=0;k<2;k++)m.departHarvester171(t,{lane:rein,grantId:'t'+k,buyer:'local',count:1,queuedAt:0},true);
 },4,null,true,true);
 if(VERIFY_NEW)for(const u of h)check(first.every(p=>dist(p,u)>1.4),'overlap with wave');
 const f=base('A');
 m.t=130;
 batch('manual-A',()=>m.spawnWaveFor101(['A']),n*4,'A',false);
 batch('manual-E',()=>m.spawnWaveFor101(['E']),n*4,'E',false);
 batch('manual-both',()=>m.spawnWaveFor101(null),n*8,null,false);
 m.t=610;
 for(const [cost,total] of [[50,4],[100,4],[200,2],[500,3]]){
  for(const team of ['A','E'])batch('cost-'+cost+'-'+team,()=>m.deployCost147(team,cost),n*total,team,false);
 }
 m.costPending149p={A:{tier:100,buyer:'local'}};
 const scheduled=batch('replaced',()=>m.spawnScheduled149p(),8*n,null,false);
 check(!m.costPending149p.A&&scheduled.every(p=>!!p.costWave===(p.team==='A')),'pending order not consumed exactly once');
 check(m.deployCost147('A',12345)===false&&m.departHarvester171('E',{lane:'bad'})===false,'invalid spawn');
 const b=m.units.length,at=first[0];
 m.spawnBoss101('A','bossSui',at.x,at.z);
 check(m.units.length===b+1&&m.units.at(-1).boss23&&dist(at,m.units.at(-1))<.01,'placed boss moved');
 m.t=1805;
 batch('late',()=>m.spawnScheduled149p(),8*n,null,false);
 return {tag,mode:m.map.id,core:[f.x,f.z],groups};
}
function allWaves(standard){
 const run=o=>{if(o.trial&&typeof ashBeginContract35==='function')ashBeginContract35({...o,trialCode35:'CC35-'+(o.dukeTrial?'D':'T')+'-3332333333CC'});
 else if(o.grandSanctuary&&!o.training)ashBeginStandardSolo92({options:o,layer:standard});else ashBeginSolo87(o);return battle};
 const normal={team:'A',hero:'skadi',map:'sanctuary-forest-185',grandSanctuary:true,summons:['flash','ignite']};
 const duel={...normal,map:'prts-duel149h',grandSanctuary:false};
 return [verifyWaves('5v5',run,normal),verifyWaves('training',run,{...normal,training:true}),verifyWaves('duel',run,duel),
  verifyWaves('regent',run,{...duel,trial:true}),verifyWaves('duke',run,{...duel,trial:true,dukeTrial:true})];
}
