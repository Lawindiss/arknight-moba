'use strict';
// Economic integration checks: real Match damage/death/respawn/credit paths in
// both server and embedded CORE23. Only unrelated AI and geometry are isolated.
const fs=require('node:fs'),path=require('node:path'),crypto=require('node:crypto'),assert=require('node:assert/strict');
const U=require('./jian186-patch-utils.cjs'),A=require('./add-theresis.cjs'),P=require('../art-source/bounty1953/patch.js');
const ROOT=path.resolve(__dirname,'..'),arg=k=>process.argv.find(x=>x.startsWith('--'+k+'='))?.slice(k.length+3),game=path.resolve(arg('game')||path.join(ROOT,'game')),installed=process.argv.includes('--installed');
const sha=x=>crypto.createHash('sha256').update(x).digest('hex'),copy=x=>JSON.parse(JSON.stringify(x)),read=f=>fs.readFileSync(path.join(game,f),'utf8');
const runtime=U.linkedRuntime(read('moba_single.html')),watched=['moba_single.html','lan-core.cjs','lan-config.json','lan-server.cjs','assets-manifest.json','assets/'+runtime],hashes=()=>Object.fromEntries(watched.map(f=>[f,sha(fs.readFileSync(path.join(game,f)))])),before=hashes();
const authorFiles=['art-source/bounty1953/core.js','art-source/bounty1953/patch.js','tools/test-bounty1953.cjs'],authorHashes=()=>Object.fromEntries(authorFiles.map(f=>[f,sha(fs.readFileSync(path.join(ROOT,f)))])),authorBefore=authorHashes();
if(arg('expected-sha'))assert.equal(before['assets/'+runtime],arg('expected-sha'));
const raw={core:read('lan-core.cjs'),runtime:read('assets/'+runtime),config:read('lan-config.json')},source=installed?raw:{core:P.patchCore(raw.core),runtime:P.patchRuntime(raw.runtime),config:raw.config},config=JSON.parse(source.config),checks=[];
function engine(text,browser=false){if(browser){const r=A.browserCoreRange(text);text=text.slice(r.bodyStart,r.bodyEnd);}const module={exports:{}},math=Object.create(Math);math.random=()=>.99;return new Function('module','exports','console','require','Math',text+';return module.exports;')(module,module.exports,console,require,math);}
const engines={server:engine(source.core),CORE23:engine(source.runtime,true)};
const near=(a,b,label='')=>assert(Math.abs(a-b)<1e-5,`${label}: ${a} != ${b}`),test=(name,fn)=>{const evidence=fn();checks.push({name,passed:true,evidence});console.log('PASS '+name);};
function make(Core,{training=false,level=1,hero='chen'}={}){
 const cfg=copy(config);cfg.training176=training;cfg.devSandbox=training;
 const seats=[['p',hero,'A'],['a','saria','A'],['b','hsguma','A'],['near','exusiai','A'],['q','eyja','E'],['r','bagpipe','E'],['s','typhon','E'],['t','schwarz','E']].map(([id,hero,team])=>({id,hero,team,bot:false}));
 const m=new Core.Match(cfg,seats,{fillAI:false});m.t=20;m.wave=1e9;m.init23=true;m.ai=()=>{};m.nav=new Core.Navigator([],200);m.units=[...m.players];
 const people=Object.fromEntries(m.players.map((u,i)=>{u.bot=false;u.x=i*3;u.z=0;u.items=[];u.buffs={};u.level=level;u.points=40;u.skillLv=[0,0,0];u.skillCd=[0,0,0];u.input={x:0,z:0};u.inputTime=0;u.target=null;u.attackUntil=0;u.cd=0;u.attackMoveUntil153=0;m.stats(u);u.hp=u.maxHp;u.mp=u.maxMp;return[u.id,u];}));
 return{m,Core,...people};
}
function step(m,seconds){for(let t=0;t<seconds-1e-8;t+=.05)m.tick(Math.min(.05,seconds-t));}
function damage(s,from,to,n=1e8){s.m.damage(from,to,n,false,true,null,true);}
function kill(s,from=s.p,to=s.q){assert(to.alive,'Victim must be alive before the actual lethal call');const prior=new Set(s.m.events);damage(s,from,to);assert(!to.alive,'Actual damage must kill');return s.m.events.find(e=>!prior.has(e)&&e.type==='heroKill36'&&e.to===to.id);}
function revive(s,u){assert(!u.alive&&u.respawn>0,'Real respawn timer required');const duration=u.respawn;step(s.m,duration+.051);assert(u.alive,'Real tick must respawn victim');u.x=12;u.z=0;u.target=null;u.attackUntil=0;u.input={x:0,z:0};return duration;}
function farm(s,owner=s.p,count=1,gold=100){const start=owner.gold,income=s.m.bountyDebug1953(owner).income;for(let i=0;i<count;i++){const unit=s.m.add({id:'bounty-farm-'+(++s.m.seq),kind:'minion',team:owner.team==='A'?'E':'A',x:60,z:60,maxHp:1,hp:1,gold,xp:0,xp163:0,armor:0,mr:0,ad:0,range:0,items:[],buffs:{},stun:999,cd:999});assert(unit.alive);damage(s,owner,unit);assert(!unit.alive);}return{gold:owner.gold-start,income:s.m.bountyDebug1953(owner).income-income};}
function economic(s,u){return copy(s.m.bountyDebug1953(u));}
function view(s,u){return copy(s.m.bountyView1953(u));}
function balances(s){return Object.fromEntries(s.m.players.map(u=>[u.id,u.gold]));}
function delta(s,old,id){return s.m.players.find(u=>u.id===id).gold-old[id];}

test('Candidate installation is reversible/idempotent; installed mode requires the actual bytes',()=>{
 assert.equal(sha(P.patchCore(source.core)),sha(source.core));assert.equal(sha(P.patchRuntime(source.runtime)),sha(source.runtime));assert.equal(source.config,raw.config);
 if(installed){assert(raw.core.includes(P.BEGIN));assert(raw.runtime.includes(P.BEGIN));}else{assert.equal(P.stripCore(source.core),raw.core);assert.equal(P.stripRuntime(source.runtime),raw.runtime);}
 return{installed,configUnchanged:true,sourceFilesWritten:0};
});
for(const[which,Core]of Object.entries(engines)){
 test(which+' real hero deaths pay 300 base and level growth 6/7/18 = 300/310/420 exactly once per life',()=>{
  const rows=[];for(const[level,want]of[[1,300],[6,300],[7,310],[18,420]]){const s=make(Core,{level}),old=balances(s),event=kill(s);assert.equal(delta(s,old,'p'),want);assert.equal(event.bounty1953.base,want);assert.equal(event.bounty1953.bonus,0);assert.equal(s.p.kills,1);assert.equal(s.q.deaths,1);const gold=s.p.gold;damage(s,s.p,s.q);damage(s,s.p,s.q);assert.equal(s.p.gold,gold);assert.equal(s.p.kills,1);rows.push({level,paid:want,duplicateDeadCallsPaid:0});}return rows;
 });
 test(which+' repeated actual death/respawn reduces a feeder from 300 through 180/108/64 to the 60 floor',()=>{
  const s=make(Core),paid=[],timers=[];for(let i=0;i<6;i++){if(i)timers.push(revive(s,s.q));const old=s.p.gold,event=kill(s);paid.push(s.p.gold-old);assert.equal(event.bounty1953.total,paid.at(-1));}assert.deepEqual(paid,[300,180,108,64,60,60]);assert.equal(view(s,s.q).base,60);assert.equal(s.p.kills,6);assert.equal(s.q.deaths,6);return{paid,actualRespawnTimers:timers};
 });
 test(which+' genuine farm income recovers a negative bounty before creating positive potential',()=>{
  const s=make(Core);for(let i=0;i<5;i++){if(i)revive(s,s.q);kill(s);}revive(s,s.q);assert.equal(view(s,s.q).base,60);const a=farm(s,s.q,5,100);assert.equal(a.gold,500);assert.equal(view(s,s.q).base,160);near(economic(s,s.q).potential,0);farm(s,s.q,7,100);assert.equal(view(s,s.q).base,300);near(economic(s,s.q).debt,0);near(economic(s,s.q).potential,0);farm(s,s.q,1,350);near(economic(s,s.q).potential,20);return{firstRecoveryIncome:a.gold,baseAfter500:160,baseAfter1200:300,potentialOnlyAfterDebtCleared:20};
 });
 test(which+' actual champion kills and minion last hits accrue positive potential with a 150 display threshold',()=>{
  const s=make(Core),amounts=[];for(const victim of[s.q,s.r,s.s]){const old=s.p.gold;kill(s,s.p,victim);amounts.push(s.p.gold-old);}assert.deepEqual(amounts,[300,300,300]);near(economic(s,s.p).income,900);near(economic(s,s.p).potential,900/3.5);assert.equal(view(s,s.p).bonus,157);assert.equal(view(s,s.p).display,150);
  const f=make(Core);farm(f,f.p,21,175);assert.equal(view(f,f.p).bonus,110);assert.equal(view(f,f.p).display,0);farm(f,f.p,4,175);assert.equal(view(f,f.p).bonus,150);assert.equal(view(f,f.p).display,150);assert.equal(f.p.cs,25);return{killGold:amounts,killBonus:157,farmLastHits:25,farmDisplay:150};
 });
 test(which+' capped 700 shutdown pays once and excess potential carries into the next real life',()=>{
  const s=make(Core);farm(s,s.q,180,100);assert.equal(view(s,s.q).bonus,700);const old=s.p.gold,prior=economic(s,s.q).potential,event=kill(s);assert.equal(s.p.gold-old,1000);assert.equal(event.bounty1953.bonus,700);near(economic(s,s.p).income,300,'Shutdown bonus excluded from positive eligible income');near(economic(s,s.p).potential,300/3.5);const carry=economic(s,s.q).potential;assert(carry>100);revive(s,s.q);assert.equal(economic(s,s.q).potential,carry);assert.equal(view(s,s.q).bonus,128);return{potentialBefore:prior,paid:1000,carry,secondLifeBonus:128};
 });
 test(which+' real far and dead contributors split assist pool; nearby nonparticipants and the killer get no assist share',()=>{
  const s=make(Core);damage(s,s.a,s.q,1);damage(s,s.b,s.q,1);s.a.x=150;s.a.z=150;kill(s,s.r,s.b);assert(!s.b.alive);s.near.x=s.q.x+1;s.near.z=s.q.z;const old=balances(s),event=kill(s);assert.equal(delta(s,old,'p'),300);assert.equal(delta(s,old,'a'),75);assert.equal(delta(s,old,'b'),75);assert.equal(delta(s,old,'near'),0);assert.equal(event.bounty1953.assistPool,150);assert.equal(s.a.assists,1);assert.equal(s.b.assists,1);assert.equal(s.near.assists||0,0);return{farAssist:75,deadAssist:75,uninvolvedNearby:0,killer:300,pool:150};
 });
 test(which+' assist split preserves exact integer pool and expired damage does not qualify',()=>{
  const s=make(Core);kill(s);revive(s,s.q);kill(s);revive(s,s.q);kill(s);revive(s,s.q);assert.equal(view(s,s.q).base,64);for(const u of[s.a,s.b,s.near])damage(s,u,s.q,1);const old=balances(s),event=kill(s),shares=['a','b','near'].map(id=>delta(s,old,id));assert.deepEqual(shares,[11,11,10]);assert.equal(shares.reduce((a,b)=>a+b,0),32);assert.equal(event.bounty1953.assistPool,32);
  const e=make(Core);damage(e,e.a,e.q,1);step(e.m,10.1);const start=e.a.gold;kill(e);assert.equal(e.a.gold,start);assert.equal(e.a.assists||0,0);return{base:64,pool:32,shares,expiredAssist:0};
 });
 test(which+' actual damage assist window includes 9.999 seconds and excludes exactly 10 seconds for both gold and KDA',()=>{
  const rows=[];for(const age of[9.999,10]){const s=make(Core);damage(s,s.a,s.q,1);const recorded=s.q.damageBy[s.a.id];assert.equal(recorded,s.m.t);step(s.m,age);s.m.t=recorded+age;const old=balances(s),event=kill(s),want=age<10?150:0;assert.equal(delta(s,old,'a'),want);assert.equal(event.bounty1953.assistPool,want);assert.equal(s.a.assists||0,age<10?1:0);rows.push({age,gold:want,assists:s.a.assists||0});}return rows;
 });
 test(which+' owned summon lethal damage awards its real hero owner and preserves true allied assists',()=>{
  const s=make(Core);damage(s,s.a,s.q,1);const summon=s.m.add({id:'owned-summon',kind:'summon',owner:s.p.id,team:s.p.team,x:3,z:0,maxHp:100,ad:1,range:1,items:[],buffs:{},cd:999});const old=balances(s),event=kill(s,summon,s.q);assert.equal(event.from,s.p.id);assert.equal(event.damageFrom170,summon.id);assert.equal(delta(s,old,'p'),300);assert.equal(delta(s,old,'a'),150);assert.equal(s.p.kills,1);near(economic(s,s.p).income,300);return{rawAttacker:summon.id,creditedHero:event.from,ownerGold:300,assistGold:150};
 });
 test(which+' environmental execution preserves bounty/debt, while a recent real hero hit retains kill credit',()=>{
  const s=make(Core);farm(s,s.q,25,175);const tower=s.m.add({id:'execution-tower',kind:'tower',team:'A',x:80,z:80,maxHp:1e6,ad:1,range:1,items:[],buffs:{},cd:999});const before=economic(s,s.q),old=balances(s),event=kill(s,tower,s.q);assert(event.execution170);assert.equal(event.bounty1953.total,0);assert.deepEqual(economic(s,s.q),before);assert.equal(delta(s,old,'p'),0);revive(s,s.q);assert.equal(view(s,s.q).bonus,150);
  const h=make(Core),t=h.m.add({id:'credited-tower',kind:'tower',team:'A',x:80,z:80,maxHp:1e6,ad:1,range:1,items:[],buffs:{},cd:999});damage(h,h.p,h.q,1);const gold=h.p.gold,e=kill(h,t,h.q);assert(!e.execution170);assert.equal(e.from,h.p.id);assert.equal(h.p.gold-gold,300);return{executionPayout:0,executionPreservedBonus:150,environmentalLastHitAfterHeroDamage:300};
 });
 test(which+' no-bounty units and training dummies cannot generate economic ledger or champion bounty',()=>{
  const rows=[];for(const flag of['noBounty149f','trainingDummy176','training','dummy']){const s=make(Core);s.q[flag]=true;const old=s.p.gold;kill(s);assert.equal(s.p.gold,old);near(economic(s,s.p).income,0);assert.deepEqual(view(s,s.q),{base:0,bonus:0,display:0,total:0});rows.push(flag);}const t=make(Core,{training:true});const old=balances(t);kill(t);assert.equal(delta(t,old,'p'),230,'Training retains its original ordinary kill reward');assert.equal(delta(t,old,'a'),8,'Training retains its original nearby ordinary reward');const f=farm(t,t.p,2,100);assert.equal(f.gold,200);near(economic(t,t.p).income,0);assert.equal(view(t,t.p).total,0);return{excludedFlags:rows,trainingEconomicLedger:0,trainingLegacyKillGold:230,trainingLegacyNearbyGold:8,trainingFarmGold:200};
 });
 test(which+' passive clock income, direct grants and real purchase/refund leave bounty ledger unchanged',()=>{
  const s=make(Core);farm(s,s.p,5,100);const before=economic(s,s.p);s.m.t=60;const gold=s.p.gold;step(s.m,5.1);assert(s.p.gold>gold,'Actual passive gold clock fired');assert.deepEqual(economic(s,s.p),before);s.m.credit(s.p,1000,s.p);assert.deepEqual(economic(s,s.p),before);const f=s.m.fountainSpawn165(s.p);s.p.x=f.x;s.p.z=f.z;const item=s.m.c.items.find(i=>i.cost>0&&i.cost<=500&&!i.needsSmite&&!i.buildsFrom?.length);assert(item);const wallet=s.p.gold;assert(s.m.purchase(s.p,item.id),'Real shop purchase accepted');assert(s.p.gold<wallet);assert(s.m.sell(s.p,item.id),'Real shop refund accepted');assert.deepEqual(economic(s,s.p),before);return{passiveClockAdvanced:5.1,shopItem:item.id,eligibleIncome:before.income};
 });
 test(which+' farm last-hit camping and shared nearby gold distinguish real eligible income',()=>{
  const s=make(Core);s.p.x=0;s.p.z=0;s.a.x=1;s.a.z=0;const camp=s.m.add({id:'bounty-native-camp',kind:'camp',camp:'golem',team:'N',x:5,z:0,home:{x:5,z:0},maxHp:100,items:[],buffs:{},cd:999});camp.respawn=.025;step(s.m,.05);assert(camp.alive);const reward=camp.gold,old=balances(s),prior=economic(s,s.p).income;kill(s,s.p,camp);assert.equal(delta(s,old,'p'),reward);assert.equal(delta(s,old,'a'),8);near(economic(s,s.p).income-prior,reward);near(economic(s,s.a).income,0);return{nativeCampGold:reward,eligibleOwnerGold:reward,nearbyGoldExcluded:8};
 });
 test(which+' six-minute suppression uses cumulative eligible team income, never current wallet or spending',()=>{
  const s=make(Core);farm(s,s.p,25,175);assert.equal(view(s,s.p).bonus,150);s.m.t=359.99;assert.equal(view(s,s.p).bonus,150);s.m.t=360;assert.equal(view(s,s.p).bonus,150,'Actually leading team remains eligible');s.p.gold=0;for(const u of[s.q,s.r,s.s,s.t])u.gold=1e6;assert.equal(view(s,s.p).bonus,150,'Wallet inversion cannot suppress');farm(s,s.q,25,175);assert.equal(view(s,s.p).bonus,0,'Equal cumulative income suppresses leading-player bonus');assert.equal(view(s,s.p).display,0);near(economic(s,s.p).potential,250,'Suppression does not erase accrued potential');for(const u of[s.p,s.a,s.b,s.near])u.gold=1e8;assert.equal(view(s,s.p).bonus,0,'Huge allied wallet cannot unsuppress');farm(s,s.p,5,100);assert(view(s,s.p).bonus>0,'Renewed eligible team lead unsuppresses');return{at:360,potentialPreserved:250,walletChangesIgnored:true,restored:view(s,s.p).bonus};
 });
 test(which+' snapshot serializes authoritative scalar bounty only and cannot mutate the private economic ledger',()=>{
  const s=make(Core);farm(s,s.p,25,175);const out=s.m.snapshot('A'),roster=out.roster.find(u=>u.id==='p'),unit=out.units.find(u=>u.id==='p'),expected=view(s,s.p);assert.deepEqual(roster.bounty1953,expected);assert.deepEqual(unit.bounty1953,expected);assert.deepEqual(Object.keys(expected).sort(),['base','bonus','display','total']);const old=economic(s,s.p);roster.bounty1953.bonus=999999;unit.bounty1953.base=0;const debug=s.m.bountyDebug1953(s.p);debug.income=-1;assert.deepEqual(economic(s,s.p),old);assert.deepEqual(view(s,s.p),expected);assert.doesNotThrow(()=>JSON.stringify(out));return{published:expected,debugCopy:true,snapshotCopy:true};
 });
}
test('Diagnostics never rewrite canonical game/runtime/config/server/manifest inputs',()=>{assert.deepEqual(hashes(),before);assert.deepEqual(authorHashes(),authorBefore,'Candidate author source changed during this run');return{readOnlyGame:true,authorSourcesStable:true};});
const out=path.resolve(arg('out')||path.join(ROOT,'reports/bounty1953',installed?'installed-cpu.json':'candidate-cpu.json'));
fs.mkdirSync(path.dirname(out),{recursive:true});fs.writeFileSync(out,JSON.stringify({kind:'bounty1953-actual-economic-integration',passed:true,createdAt:new Date().toISOString(),installed,candidate:!installed,game,runtime,runtimeSHA256:before['assets/'+runtime],testedCoreSHA256:sha(source.core),testedRuntimeSHA256:sha(source.runtime),authorHashes:authorBefore,engines:['server','CORE23'],checks,before,after:hashes(),sourceUnchanged:true,productionWritten:false,visualAcceptance:false},null,2)+'\n');console.log(JSON.stringify({passed:true,installed,checks:checks.length,out}));
