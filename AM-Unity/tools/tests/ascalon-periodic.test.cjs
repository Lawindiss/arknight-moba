'use strict';
const fs=require('node:fs'),path=require('node:path');
const root=path.resolve(__dirname,'../..');
const {Match}=require('../../game/lan-core.cjs');
const c=require('../../game/lan-config.json');
c.balanceP0=true;
c.dukeTrialUnlocked=true;
function fixture(hero,slot,hex206=false) {
 const m=new Match(c,[{team:'A',id:'source',hero},{team:'E',id:'patient',hero:'ascln'}],{fillAI:false,hex206});
 m.t=60;const [p,u]=m.players;
 for(const [idx,v] of m.players.entries()){
 Object.assign(v,{x:4*idx,z:0,skillLv:[5,5,3]});m.stats(v); }
 const hits=[],direct=[],dodge=[];const dmg=m.damage;
 m.damage=function(a,b,...args){
    if(a===p&&b===u)(this.periodicHit?.source===a?hits:direct).push([+this.t.toFixed(3),+args[0].toFixed(3),args[3]]);
    return dmg.call(this,a,b,...args);
 };
 function tick(n){for(let i=0;i<Math.round(n*20);i++)m.tick(.05)}
 function use(){let old=Math.random;Math.random=()=>0;try{const cast=m.skill(p,slot,{x:u.x,z:u.z,id:u.id,target:u.id});return cast;}finally{Math.random=old;}}
 return {p,u,m,tick,use,hits,direct};
}

const A=require('node:assert/strict'),rng=Math.random;
let passes=0;
const ok=(v,reason)=>{A(v,reason);passes++};
const almost=(actual,expected)=>ok(Math.abs(actual-expected)<1e-5,actual+' expected '+expected);
function test(){
 for(const [hero,slot,time,open] of [['hsguma',2,1.8,1],['dionysus',1,2,0],['dionysus',2,2,0],
    ['gdglow',1,1.2,0],['gdglow',2,2,0],['gladiia',2,4,0],['logos',1,1.8,0],['logos',2,1.5,0],
    ['texas2',2,2.5,1],['talulah',2,7,0],['duke234',0,2.5,0]]){
    Math.random=rng;
    const {m,p,u,tick,use,hits,direct}=fixture(hero,slot);
    Math.random=()=>0; // A successful roll is guaranteed for eligible packets.
    ok(use(),hero+' cast');tick(time);
    ok(hits.length>=1,hero+' periodic');ok(u.hp<u.maxHp,hero+' was absorbed');
    ok(direct.length===open,hero+' direct '+direct.length);
    ok(m.events.filter(e=>e.type==='legacyDodge154').length===open,hero+' dodge count');
    if(!open)ok(!u.asclnDodgeAt,hero+' ICD');
    ok(m.periodicHit===undefined,hero+' cleanup');
    console.log(hero,slot,'pulses',hits.length,'direct',open);
 }
 {
   Math.random=rng;
   const {m,p,u,tick,use,direct,hits}=fixture('zuole',2);Math.random=()=>0;
   ok(use(),'direct slash cast');tick(1.1);
   ok(!hits.length&&direct.length===7,'seven discrete cuts');
   ok(m.events.filter(e=>e.type==='legacyDodge154').length===1,'one roll per ICD');
 }
 {
   Math.random=rng;
   const {m,p,u,tick,hits}=fixture('chen',1,true);
   m.hexCombatWorld206={jobs:[{owner:p.id,life:0,kind:'curseDot',target:u.id,n:20,at:m.t,remaining:1}],
     fields:['spin','acidPool'].map(kind=>({owner:p.id,life:0,kind,x:4,z:0,r:3,next:m.t,end:m.t+.1,n:30})),seq:0};
   Math.random=()=>0;tick(.1);ok(hits.length===3&&!u.asclnDodgeAt,'hex effects');
 }
 {
   Math.random=rng;
   const {m,p,u,hits}=fixture('wang',0);Math.random=()=>0;
   m.wangAura1511(p,{x:u.x,z:u.z,nextAura1511:0,nextDamage1511:0,armed23:0});
   ok(hits.length===1&&!u.asclnDodgeAt,'legacy chess field');
   const hp=u.hp;m.damage(p,u,50,true,false,1);almost(u.hp,hp);ok(u.asclnDodgeAt>m.t,'legitimate direct hit rolls');
   const previous=m.damage;
   try{m.damage=()=>{throw Error('forced')};A.throws(()=>m.damageOverTime(p,u,1),/forced/);}
   finally{m.damage=previous;}
   ok(m.periodicHit===undefined,'context restored after rejection');
 }
 {
   Math.random=rng;
   const {m,p,u}=fixture('chen',1);u.hp=400;u.buffs.ascln2={t:6};Math.random=()=>0;
   m.damageOverTime(p,u,100,false,false,2);const left=u.hp;ok(left<400&&!u.asclnDodgeAt,'no tick heal');
   m.damage(p,u,100,false,false,2);almost(u.hp,left+.04*u.maxHp);
   ok(!('periodicHit' in m.snapshot('A')),'no context in protocol');
 }
 {
   // Exercise the native solo hook JS in memory with a simulated objective and a single legal target.
   const js=fs.readFileSync(path.join(root,"unity/Assets/Scripts/Battle/Skills/EpicCombat.cs"),"utf8").split('Source=@"')[1].split('";')[0].replaceAll('""','"');
   const scope={ashFinishSolo87(){}};
   require('vm').runInNewContext(js.replace('  function bind(m){','  this.signature=signature258; function bind(m){'),scope);
   for(const [name,n] of [['gift',3],['breath',2],['surge',1]]){
     Math.random=rng;
     const {m,p,u,hits,direct}=fixture('chen',0);
     m.neutralTarget170=()=>u;m.neutralLegal170=(source,target)=>target===u;m.neutralShape170=(cast,target)=>target===u;
     const cast={skill258:name,x:0,z:0,tx:u.x,tz:u.z,radius:6,width:10,dx:1,dz:0,range:16,locks258:[u],seq:17};
     Object.assign(p,{engaged170:true,spawnVersion163:9,shotSeq163:17,nativeCast170:cast});
     const start=m.pending13.length;
     Math.random=()=>0;scope.signature(m,p,cast,9,0);for(const job of m.pending13.slice(start))job.run();
     ok(hits.length===n&&direct.length===(name==='gift'?1:0),name+' pulses '+JSON.stringify(hits));
   }
 }
}
try{for(const mode of [true,false]){c.balanceP0=mode;test();}}finally{Math.random=rng;}
console.log('PASS',passes,'assertions',root);
