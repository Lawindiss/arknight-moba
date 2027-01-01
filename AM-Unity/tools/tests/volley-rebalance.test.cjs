'use strict';
// Level curves, recasts and HUD snapshots for the four ranged operators.
const fs=require('fs'),vm=require('vm'),assert=require('assert/strict'),path=require('path');
const c=require(path.resolve(__dirname,"../..",'game/lan-config.json')), {Match}=require(path.resolve(__dirname,"../..",'game/lan-core.cjs'));
c.balanceP0=true;
const assets=path.resolve(__dirname,'../../unity/Assets')+'/';
let checks=0;
const eq=(x,y)=>{checks++;assert.deepEqual(x,y)};
const near=(x,y,tol=1e-6)=>{checks++;assert.ok(Math.abs(x-y)<tol,String(x)+' != '+y)};
const heroes=['exusiai','schwarz','cqbw','ray','wisdel','chen'];
function test(n=5,r=3){
 const m=new Match(c,heroes.map((hero,i)=>({hero,id:'p'+i,team:i<5?'A':'E',name:hero})),{fillAI:false});
 const [x,b,w,y,z,e]=m.players;
 for(const [i,p] of m.players.entries()){
  Object.assign(p,{level:18,skillLv:[n,n,r],x:i,z:0});
  m.stats(p);p.hp=p.maxHp;p.mp=p.maxMp;
 }
 m.t=100;for(const [i,p] of m.players.entries())Object.assign(p,{x:i,z:0});
 const tick=(k=1)=>{while(k-->0)m.tick(.05)};
 const cast=(p,i,to=e)=>eq(m.skill(p,i,to),true);
 return {m,x,b,w,y,z,e,tick,cast};
}
function listen(m,name,cb){const old=m[name];m[name]=function(...a){cb(...a);return old.apply(this,a)}}
const projections=[path.resolve(__dirname,'../../game/lan-server.cjs'),assets+'Resources/LocalMatch.js.txt'].map(file=>{
 const s=fs.readFileSync(file,'utf8');const a=s.indexOf('function unitySkillStock('),b=s.indexOf('\n}',a);
 assert(a>0&&b>a);return vm.runInNewContext('('+s.slice(a,b+2)+')')
});
for(let i=0;i<5;i++){
 const r=Math.min(i,2),n=i+1;
 {
  const {m,w,b,y,e,cast,tick}=test(n,r+1);
  for(let j=0;j<3;j++)near(m.cqbwCooldown1514(w,j),[[12,11,10,9,8][i],[10,9.5,9,8.5,8][i],[65,55,45][r]][j]);
  near(m.schwarzCooldown149m(b,0),9-i*.5);near(m.schwarzCooldown149m(b,1),16-i);
  const dmg=[];listen(m,'damage',(p,t,v,ma,tr,slot)=>{if(p===b&&t===e&&slot===0)dmg.push(v)});
  cast(b,0);tick(5);near(dmg[0],75+i*35+1.25*b.ad);
  const speed=b.speed;cast(b,2);near(b.speed,.65*speed);m.attack(b,e);tick(5);
  near(b.attack188.endAt-b.attack188.startedAt,1.05);
 }
 {
  const {m,w,e,cast,tick}=test(n,r+1),hits=[],stuns=[];
  listen(m,'cqbwHit1514',(p,t,v,slot)=>{if(p===w&&t===e)hits[slot]=v});
  listen(m,'control23',(u,type,time)=>{if(u===e&&type==='stun')stuns.push(time)});
  cast(w,0);tick(3);near(hits[0],60+35*i+.95*w.ad);near(stuns[0],.85);
  cast(w,1);tick(9);near(e.slow,1.9,.06);near(e.slowPct23,.5);
  cast(w,2);tick(24);near(hits[2],120+r*70+.75*w.ad);
 }
 {
  const {m,w,e}=test(n);let prev=e.hp;m.cqbwHit1514(w,e,400,0,false);
  const plain=prev-e.hp;prev=e.hp;m.cqbwHit1514(w,e,400,0,true);assert(plain>0);near((prev-e.hp)/plain,1.25,.02);
 }
 {
  const {m,y,e,cast,tick}=test(n,r+1);eq(y.range,12.5);eq(y.trioState209.ammo,10);near(m.rayReach209(y,e),12.5);
  const state=y.trioState209;state.ammo=0;m.stats(y);near(y.as,1);state.ammo=3;m.stats(y);near(y.as,1.5);
  cast(y,0);near(m.rayReach209(y,e),16.5);
  const hits=[];listen(m,'damage',(p,t,v,ma,tr,slot)=>{if(p===y&&t===e&&slot===1)hits.push(v)});
  y.ad+=100;cast(y,1);near(hits[0],70+i*35+85);
  cast(y,0,y);near(y.skillCd[1],[12,11.2,10.4,9.6,8.8][i]);tick(8);
  state.ammo=i===4?9:3;cast(y,0,{x:y.x+5,z:y.z});eq(state.ammo,i===4?10:5);
  cast(y,2);eq(state.ammo,10);cast(y,2);near(state.aim.end-m.t,.75);tick(14);assert(state.aim);tick();eq(state.aim,null);
  eq(state.ammo,9);near(y.skillCd[2],75-10*r);
 }
 {
  const {m,x,e,cast,tick}=test(n,r+1);let splash,heal,burst;
  listen(m,'area',(p,t,size,v)=>{if(p===x)splash=v});
  listen(m,'heal',(p,v)=>{if(p===x)heal=v});
  listen(m,'hit36',(p,t,v,ma,slot)=>{if(p===x&&t===e&&slot===2)burst=v});
  cast(x,0);x.hp=x.maxHp/2;eq(x.skillCd[0],0);eq(m.skill(x,0,e),false);
  m.attack(x,e);tick(6);near(splash,x.ad*(.25+.10*i));near(heal,.04*x.maxHp);eq(x.buffs.exusiai0.charges,5);
  tick(9);cast(x,2);eq(x.buffs.exusiai2.charges,10);eq(x.buffs.exusiai2.t,12);
  const snap=m.snapshot('A').units.find(v=>v.id===x.id);
  for(const project of projections){
   const stock=project(snap,'A',[]);eq(stock.q,5);eq(stock.r,10);eq(stock.rActive,true);near(stock.rWindow,12);near(stock.qWindow,6.25);
   eq(project(snap,'E',[]),undefined);
  }
  m.attack(x,e);tick(6);near(burst,5*x.ad*(.38+.04*r));near(x.attack188.endAt-x.attack188.startedAt,.75);
  eq(x.buffs.exusiai2.charges,9);eq(x.buffs.exusiai0.charges,5);
  x.mp=0;cast(x,2);near(x.skillCd[2],70-10*r);eq(x.buffs.exusiai2,undefined);eq(x.skillCd[0],0);near(x.mp,0);
  tick(121);eq(x.buffs.exusiai0,undefined);near(x.skillCd[0],12-.75*i,.14);
 }
 {
  const {m,x,b,w,y,z,e,cast,tick}=test(n,r+1),factor=[.8,.65,.5][r];
  b.alive=w.alive=false;b.respawn=24;w.respawn=15;
  cast(x,2);near(b.respawn,24*factor);near(w.respawn,15);
  eq(m.intent(x.id,{type:'beacon1512',target:y.id}),false);
  m.damage(e,y,99999,false,true);near(y.respawn,34*factor);
  Object.assign(y,{alive:true,hp:y.maxHp});m.damage(e,y,99999,false,true);near(y.respawn,34);
  cast(x,2);m.damage(e,z,99999,false,true);near(z.respawn,34);
 }
}
{
 const {m,x,tick,cast}=test();cast(x,2);cast(x,0);eq(x.buffs.exusiai0,undefined);near(x.skillCd[0],9);tick(238);
 eq(x.skillCd[2],0);tick(4);eq(x.buffs.exusiai2,undefined);near(x.skillCd[2],50,.17);
}
for(const slot of [0,2]){
 const {m,x,e,tick,cast}=test();cast(x,slot);x.buffs['exusiai'+slot].charges=1;
 m.attack(x,e);tick(4);eq(x.buffs['exusiai'+slot],undefined);near(x.skillCd[slot],slot===2?50:9,.25);
}
{
 const {m,x,e,cast}=test();cast(x,0);cast(x,2);m.damage(e,x,99999,false,true);
 eq(x.alive,false);near(x.skillCd[0],9);near(x.skillCd[2],50);
}
console.log('PASS',checks,'assertions: 43-50, 67-85, 97, 99. All ranks, ammo, Q/R expiry/death/cancel, beacon exclusions, LAN and offline HUD.');
