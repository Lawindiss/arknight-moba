'use strict';
const {create,step,ctx,skill,BRUSH9}=require('./brush-fixture.cjs');
const hero='nearl2',map='sanctuary-forest-185';
const heroes=[hero,'saria','typhon','skadi','bagpipe','eyja','surtr','chen','exusiai','logos'];
const seats=heroes.map((hero,i)=>({hero,id:['local','A1','A2','A3','A4','U','V','W','X','Y'][i],team:i<5?'A':'E',theresisTrialUnlocked:true,dukeTrialUnlocked:true}));
const vm=require('node:vm'),assert=require('node:assert/strict');
const E=order=>ctx.ashOrder(order);
const R=(x,z,target)=>E({type:'skill',i:2,slot:2,p:{x,z,target}});
function setup(solo=true){
 ctx[solo?'ashBeginSolo87':'ashBegin']({hero,map,team:'A',seats,grandSanctuary:true});
 const m=vm.runInContext('battle',ctx);m.t=60;m.wave=9999;m.ai=()=>{};
 const [p,a,,,,u,v,w]=m.players;
 for(const h of m.players){h.level=18;h.skillLv=[5,5,3,3];h.skillCd=[0,0,0,0];m.stats(h);h.hp=h.maxHp;h.mp=h.maxMp;}
 m.events.length=0;Object.assign(p,{x:-14,z:0});Object.assign(u,{x:2,z:0});Object.assign(a,{x:0,z:14});
 return {m,p,a,u,v,w};
}
const me=f=>f.units.find(i=>i.id==='local');
const ride=(x,z)=>E({type:'skill',i:2,slot:2,p:{x,z,target:'',release:true}});
const report=[];
function run(title,f){report.push({title,...f()});console.log('PASS',title);}
const near=(a,b,p=.000001)=>assert(Math.abs(a-b)<p, 'expected '+a+' == '+b);
const A='ok',B='rejected';
const land=(u)=>{step(0);assert.equal(R(u.x,u.z,u.id),A);return step(61)};
for(const solo of [true,false])for(const k of [1,2,3]){
 run((solo?'PC':'Room')+' R'+k+' / single landing, stun, shield, passive & cooldown',()=>{
 const {m,p,a,u,v,w}=setup(solo);
 const base=p.ad;for(let i=0;i<5;i++)m.nearlCharge167(p,v);assert.equal(m.c.heroes.nearl2.mechanics167.q.reward,15);near(p.ad-base,15);
 assert(m.c.heroes.nearl2.skills[0].desc.includes('15点攻击力'));
 p.skillLv[2]=k;Object.assign(v,{x:-6.49,z:0});Object.assign(w,{x:-6.51,z:0});
 const mana=p.mp,f=land(u),ratio=p.shield/p.maxHp;
 near(ratio,.25);near(p.skillCd[2],[110,95,80][k-1]);
 const stun=[.65,.8,.95][k-1];
 near(v.stun,stun);near(u.stun,stun);assert(!w.stun&&w.hp===w.maxHp&&a.hp===a.maxHp);
 const hits=f.events.filter(e=>e.from==='local'&&e.type==='hit');assert.equal(hits.length,2);
 assert(hits.every(e=>e.damageType160==='physical'&&e.slot===2));
 const hp=u.hp;
 near(me(f).nearlLock2513,.36);
 const frame=step(9); assert(me(frame).nearlRecast2513>4.9);assert.equal(me(frame).skill28.recast,4);
 assert.equal(me(frame).skill28.cost[2],0);assert.equal(me(frame).skill28.delay[2],0);
 near(u.hp,hp);
 return {stun,ratio,atkBonus:p.ad-base,cd:me(f).skillCd[2],damage:hits[0].n};
 });
}
run('Recovery changes facing without moving; E cleanses, Q, R and attack locked',()=>{
 const {p,m,u}=setup();land(u);
 const old={x:p.x,z:p.z};
 assert.equal(E({type:'moveTo',x:-11,z:0}),A);assert.equal(p.face,-1);
 assert.equal(ride(10,0),B);assert.equal(skill(0,{x:3,z:0}),B);assert.equal(E({type:'attack',target:u.id,p:{x:u.x,z:u.z}}),B);
 assert.equal(m.attack(p,u),false);
 p.stun=.5;assert.equal(skill(1,{x:0,z:0}),A);assert(!p.stun);
 assert.equal(E({type:'move',x:1,z:0}),A);assert.equal(p.face,1);
 const f=step(6);near(p.x,old.x);near(p.z,old.z);assert(me(f).nearlLock2513>0);
 assert(f.units.some(q=>q.nearlSun167));step(2);assert.equal(skill(0,{x:2,z:0}),A);
 return {movement:p.x-old.x,face:p.face};
});
run('Cast interruption, target death, caster death and expiry retire R2',()=>{
 for(const why of ['interrupt','deadTarget','deadCaster','timeout']){
  const {p,m,u}=setup();
  step(0);assert.equal(R(2,0,'U'),A);
  if(why==='interrupt')m.damage(u,p,400,false,false,0);
  if(why==='deadTarget'){u.alive=false;u.hp=0;}
  step(61);
  if(why==='deadCaster'){p.alive=false;p.hp=0;}
  step(why==='timeout'?110:9);
  assert(!p.nearl167.r&&!(p.nearl167.secondEnd>m.t));
  assert.equal(ride(2,0),B);assert(!p.nearl167.dash);
 }
});
run('Dash sweeps 10 units once, no MP cost, no CD reset or second target',()=>{
 const {m,p,u}=setup();land(u);step(8);p.mp=0;
 const cd=p.skillCd[2];assert.equal(ride(-1,0),A);near(p.mp,0);near(cd,p.skillCd[2]);
 assert.equal(ride(10,0),B);const f=step(2);near(p.x,-10*.1/.28);
 assert(me(f).nearlDash2513>0&&!me(f).nearlRecast2513);
 assert.equal(skill(0,{x:3,z:0}),B);step(4);near(p.x,-10);
 assert.equal(ride(1,0),B);near(p.skillCd[2],cd-.30);
 return {x:p.x,remaining:p.skillCd[2]};
});
run('Nearest enemy intercepts from either ordering, allies do not block',()=>{
 const {p,u,m,a,v,w}=setup();Object.assign(v,{x:-9,z:0});Object.assign(w,{x:-7,z:-.5});Object.assign(a,{x:-2,z:0});
 land(u);step(8);assert.equal(ride(-10,0),A);step(6);
 near(p.x,-7+Math.sqrt(1.7**2-.25));assert(w.hp<w.maxHp&&v.hp===v.maxHp&&a.hp===a.maxHp);
 assert.equal(ride(-10,0),B);
 return {x:p.x,enemyDamage:w.maxHp-w.hp};
});
run('Wall-safe travel on real sanctuary geometry',()=>{
 const {p,u,m}=setup();
 Object.assign(u,{x:4,z:-36}); Object.assign(p,{x:-9,z:-36});
 land(u);step(8);near(p.x,2);
 assert.equal(ride(-10,-36),A);step(7);assert(m.nav.walkClear24(p.x,p.z));
 assert(!m.nav.walkClear24(p.x-.11,p.z));assert(p.x>-8&&p.x<1);
 return {x:p.x,z:p.z};
});
run('Own state excluded from opponents, hidden charge endpoints and launch remain private',()=>{
 const {m,p,u}=setup(false);land(u);
 const rival=m.snapshot('E').units.find(r=>r.id==='local');assert(rival&&!rival.nearlLock2513);
 step(8);assert(me(m.snapshot('A')).nearlRecast2513>4.9);
 assert(!me(m.snapshot('E')).nearlRecast2513);
 const far={x:-105,z:-105};Object.assign(u,far);step(26);
 assert(!m.visible('E',p));assert.equal(ride(0,9),A);
 step(7);const hidden=m.snapshot('E');
 assert(!me(hidden));assert(!hidden.events.some(e=>e.action?.startsWith('rCharge')));
 Object.assign(u,{x:p.x+1,z:p.z});
 assert(m.visible('E',p));
 assert(!m.snapshot('E').events.some(e=>e.action?.startsWith('rCharge')));
 return {castVisibleAfter:false};
});
run('R1 hidden operator splash yields one unlocated caster-only brush receipt',()=>{
 const {p,u,v,w,m}=setup(false);
 Object.assign(aDummy(m),{x:-50,z:-50});
 const z=-15.8976;
 Object.assign(p,{x:-2,z});Object.assign(u,{x:12,z});Object.assign(v,{x:15.8976,z});Object.assign(w,{x:15.3,z});
 const f=land(u);
 assert(m.visible('A',v)&&m.visible('A',w));assert(v.hp<v.maxHp&&w.hp<w.maxHp);
 assert.equal(f.brushHits?.length,1);const r=f.brushHits[0];
 assert.equal(r.located,false);
 assert(!('x'in r||'z'in r));assert(!m.snapshot('A').brushHits);assert(!m.snapshot('E','U').brushHits);
 return {receipt:r};
});
run('Hidden interceptor stops R2; receipt anchored at public aim, no target or health data',()=>{
 const {m,p,u,v}=setup(false),z=-15.8976;
 Object.assign(p,{x:22,z});Object.assign(u,{x:1.5,z});Object.assign(v,{x:11.3,z});
 land(u);step(8);near(p.x,3.5);assert(!m.visible('A',v));assert.equal(ride(13.5,z),A);
 const f=step(7);near(p.x,9.6);assert(m.visible('A',v)&&v.hp<v.maxHp);
 assert(f.events.some(e=>e.to==='V'));assert(f.units.some(a=>a.id==='V'));
 assert.equal(f.brushHits?.length,1);const receipt=f.brushHits[0];near(receipt.x,13.5);near(receipt.z,z);
 assert(!('to' in receipt)&&!('hp' in receipt));assert(!m.snapshot('A','A1').brushHits);
 return {receipt};
});
function aDummy(m){return m.players[1]}
