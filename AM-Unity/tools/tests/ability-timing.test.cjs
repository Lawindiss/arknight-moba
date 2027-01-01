'use strict';
const assert=require('node:assert/strict');
const {Match}=require('../../game/lan-core.cjs'),c=require('../../game/lan-config.json');
c.balanceP0=true;
let tests=0;
const eq=(a,b)=>{tests++;assert.equal(a,b)};
function close(a,b){tests++;assert(Math.abs(a-b)<1e-6,a+' should equal '+b)}
for(const hz of [20,30,60])for(const blue of [false,true]){
 const roster=['exusiai','ray','chen'].map((hero,i)=>({hero,id:'p'+i,team:i<2?'A':'E',name:hero}));
 const m=new Match(c,roster,{fillAI:false});m.t=100;
 const [x,y,e]=m.players;
 for(const [i,p] of m.players.entries()){Object.assign(p,{level:18,skillLv:[5,5,3],x:i,z:0});m.stats(p);p.mp=p.maxMp;p.hp=p.maxHp;}
 if(blue)x.buffs.blue={t:20};
 eq(m.skill(x,0,e),true);eq(m.skill(x,2,e),true);eq(m.skill(y,0,e),true);eq(m.skill(y,2,e),true);
 for(let frame=1;frame<=hz*12;frame++){
  m.tick(1/hz);
  if(frame===hz*7-1){eq(x.skillCd[0],0);eq(!!x.buffs.exusiai0,true)}
  if(frame===hz*7){eq(x.buffs.exusiai0,undefined);close(x.skillCd[0],m.cool23(x,0))}
  if(frame===hz*10-1){eq(y.skillCd[2],0);eq(y.skillCd[0],0)}
  if(frame===hz*10){close(y.skillCd[2],55);close(y.skillCd[0],8);eq(y.trioState209.selectUntil,0)}
  if(frame===hz*12-1){eq(x.skillCd[2],0);eq(!!x.buffs.exusiai2,true)}
  if(frame===hz*12){eq(x.buffs.exusiai2,undefined);close(x.skillCd[2],m.cool23(x,2))}
 }
}
console.log('PASS '+tests+' exact-boundary assertions at 20/30/60 Hz with and without blue buff');
