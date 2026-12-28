'use strict';
const fs=require('fs'),vm=require('vm'),path=require('path'),assert=require('assert/strict');
const game=vm.createContext({module:{exports:{}}}),asset=p=>fs.readFileSync(path.join(__dirname,'../unity/Assets/Resources',p),'utf8');
for(const f of ['Match/Core.bytes','Match/Draft.bytes','Match/Studio.bytes','LocalMatch.js.txt'])vm.runInContext(asset(f),game);
const cfg=JSON.parse(asset('Match/Config.bytes'));game.ashCatalog(cfg);
const rows={},out=process.argv[2],inputs=out?path.join(path.dirname(out),'fx-input'):null;
if(inputs)fs.mkdirSync(inputs,{recursive:true});
let count=0;
for(const [hero,op] of Object.entries(cfg.heroes)){
 if(hero==='amiya'){rows[hero]={locked:true};continue;}
 const r=rows[hero]={};
 for(const slot of [-1,0,1,2,3]){
 if(slot===3&&!['crownslayer','chongyue','talulah'].includes(hero))continue;
 try{
 game.ashBegin({map:'prts-duel149h',team:'A',training:true,seats:[{hero,id:'local',team:'A',theresisTrialUnlocked:true,dukeTrialUnlocked:true},{hero:'eyja',id:'U',team:'E'}]});
 const m=vm.runInContext('battle',game),p=m.players.find(u=>u.id==='local'),u=m.players.find(u=>u.id==='U');
 m.t=60;m.wave=9999;m.ai=()=>{};m.nav=new game.module.exports.Navigator([],84);
 for(const h of [p,u]){h.level=18;h.skillLv=[5,5,3,3];h.skillCd=[0,0,0,0];m.stats(h);h.hp=h.maxHp;h.mp=h.maxMp;h.x=h.z=h===p?0:2;}
 if(slot<0){u.x=Math.min(op.range*.82,9.5);u.z=.25;}
 if((['lee','skadi'].includes(hero)&&slot===2)||(['saria','swire2','kaltsit'].includes(hero)&&slot===0)){
   u.team='A';u.hp=u.maxHp*.3;
 }
 if(hero==='kaltsit') {m.tick(.05);p.hp=p.maxHp*.5;}
 if(hero==='ray'&&slot===1)game.ashOrder({type:'skill',i:0,p:{x:1,z:1}});
 if(['ines','wisdel','chen'].includes(hero)&&slot===2)u.x=u.z=6;
 if(hero==='wisdel'&&slot===2){game.ashStep(0);p.ew195.reserveQuarters=4;}
 if(hero==='chen'&&slot===2)m.chenStacks152(p,15,'fixture');
 if(hero==='ines'&&slot===2)m.placeSentry149(p,{x:4,z:4});
 if(hero==='duke234'&&slot===2)u.hp=910;
 m.events.length=0;
 const before=JSON.parse(game.ashStep(0));const initial=before.units.find(o=>o.id==='local');
 const order=slot<0?(hero==='kaltsit'?true:m.attack(p,u)):game.ashOrder({type:hero==='talulah'&&slot===3?'talulahExtra':'skill',i:slot,slot,x:u.x,z:u.z,p:{x:u.x,z:u.z,target:'U'},target:'U'});
 const start=JSON.parse(game.ashStep(0));const ready=start.units.find(o=>o.id==='local');
 let sample;const events=new Map();
 for(let n=0;n<32;n++){
 const f=n?JSON.parse(game.ashStep(1)):start;
 f.events=(f.events||[]).filter(e=>e.from==='local'||e.owner==='local');
 if(!sample && (slot<0?f.events.some(e=>hero==='kaltsit'?e.action==='healStart':e.type==='attack'&&e.attackLaunched188):n>=1 && (hero==='texas2'&&slot===0?f.events.some(e=>e.phase==='qSlash'):true)))sample=f;
 for(const e of f.events||[]) if(e.from==='local'||e.owner==='local'){
 const k=[e.type,e.action||e.phase||e.stage||'',e.slot??''].join('/');
 if(!events.has(k))events.set(k,e);
 }}
 if(!sample||!order)throw new Error('missing action');
 before.events=[];
 if(inputs)fs.writeFileSync(path.join(inputs,hero+'_'+(slot<0?'attack':slot)+'.json'),JSON.stringify({hero,slot,before,sample}));
 count++;
 r[slot]={time:sample.time,order,before:initial.trio209?.mode,after:ready.trio209?.mode,events:Object.fromEntries(events)};
 }catch(e){r[slot]={error:e.message};console.error(hero,slot,e.message);}
 }
 if(!process.argv[2])console.log(hero,...[-1,0,1,2,3].map(i=>r[i]?(r[i].error||Object.keys(r[i].events).filter(s=>!/^(attackWindup|combat|hit|auto|damage|move|bonus|income|sound|resource|shield|aura|summon)/.test(s)).join(',')||'--'):''));
}
if(process.argv[2])fs.writeFileSync(process.argv[2],JSON.stringify(rows,null,2));
assert.equal(count,179);console.log('FX_FIXTURES_PASS '+count);
