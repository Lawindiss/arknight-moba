'use strict';
const fs=require('node:fs'),path=require('node:path');
const root=path.resolve(__dirname,'../..');
const {Match}=require('../../game/lan-core.cjs');
const c=require('../../game/lan-config.json');
c.balanceP0=true;
c.dukeTrialUnlocked=true;
function fixture(hero,slot,hex206=false) {
 const m=new Match(c,[{team:'A',id:'source',hero},{team:'E',id:'patient',hero:'chen'}],{fillAI:false,hex206});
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

const A=require('node:assert/strict');
let count=0;
function check(v){A(v);count++;}
function close(a,b){A(Math.abs(a-b)<1e-5,a+' expected '+b);count++;}
for(const mode of [false,true])for(const attackFirst of [false,true]){
  c.balanceP0=mode;
  const {m,p,u,use,tick}=fixture('ascln',1);
  if(attackFirst){check(m.attack(p,u));tick(.4);close(u.slowPct23,.06);}
  check(use());
  if(!attackFirst)check(m.attack(p,u));
  tick(.4);close(u.slow,1.6);close(u.slowPct23??.4,.4);check(u.ascDot154.source.waiting);
  tick(1.8);close(u.slowPct23,.06);close(u.slow,u.ascDot154.source.until-m.t);
  for(const rate of [.12,.18,.18]){tick(1.25);check(m.attack(p,u));tick(.4);close(u.slowPct23,rate);}
  tick(6.15);check(u.alive);check(!u.ascDot154.source);check(u.slow<1e-7);
}
console.log('PASS',count,'assertions',root);
