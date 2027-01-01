'use strict';
// Exercise the shipped JS combat sources with the same 50 ms step and players the
// Unity adapter uses. Only initial setup, explicit repositioning and orders are
// supplied. Nobody inserts a hit or grants test visibility.
const { create, BRUSH9, step, skill }=require('./brush-fixture.cjs');
const assert=require('node:assert/strict');
const {test}=require('node:test');
const MAP='sanctuary-forest-185';
// Eyja E is an instant ground hit. Typhon E now arms attacks, tested separately below.
function match(hero='eyja',distance=10){
  const s=create(hero,MAP),{m,p,u}=s;
  const {x,z}=m.map.brushes[1],q={x,z};
  Object.assign(p,{x:x-distance,z});
  Object.assign(u,{x:x+.3,z:z-.3});
  assert.equal(m.map.unityJungle,10);
  assert(BRUSH9.at(m.map,u));assert(!BRUSH9.at(m.map,p));
  assert(!m.visible('A',u));assert(!step(0).brushHits);
  return {...s,q};
}
function cast({m,p,q},slot=1){
  assert.equal(m.skill(p,slot,{...q}),true,p.hero+' skill must be accepted');
}
function advance(m,n=1){
  for(let j=0;j<n;j++)m.tick(.05);
}
const has=(f,id='U')=>f.units.some(h=>h.id===id);
function visible(m,u,expected){
  const note=u.id+' at '+m.t.toFixed(4);
  assert.equal(m.visible('A',u),expected,'combat '+note);
  for(const seat of ['local','A1',undefined]){
    const snap=m.snapshot('A',seat);
    assert.equal(has(snap,u.id),expected,'snapshot '+seat+' '+note);
    if(seat!=='local')assert(!snap.brushHits);
  }
  assert(has(m.snapshot('E','U'),u.id),'own team must keep vision '+note);
  assert(!m.snapshot('E','U').brushHits);
}
function receipt(m){
  const rows=m.brushHitsFor('A','local');
  assert.equal(rows.length,1);
  assert(!('to' in rows[0]) && !('hp' in rows[0]) && !('count' in rows[0]));
  assert.equal(m.brushHitsFor('A','A1').length,0);
  return rows[0];
}
test('Forest · t+0 through t+0.95 inclusive, hidden again on the twentieth simulation step',()=>{
  const s=match(),{m,u}=s,hp=u.hp;
  cast(s);assert(u.hp<hp);const r=receipt(m);
  assert.equal(r.time,60);assert.notEqual(r.x,u.x);
  for(let k=0;k<=21;k++){
    if(k)advance(m);
    assert(Math.abs(m.t-(60+k*.05))<1e-8);
    visible(m,u,k<20);
    if(k===15)assert.equal(m.brushHitsFor('A','local').length,0,'receipt TTL must not change');
  }
});
test('Unity solo projection · target enters and leaves the projected unit set',()=>{
  const {p,q,u}=match(),hp=u.hp;
  assert.equal(skill(1,q),'ok');
  const start=step(1);
  assert(has(start));assert(u.hp<hp);assert.equal(start.brushHits.length,1);
  assert(has(step(18)));
  assert(!has(step(1)));
});
test('Three enemies in one bush · reveal only two actually hit, one private receipt',()=>{
  const s=match(),{m,u,v,q,byId:{W:w}}=s;
  Object.assign(v,{x:q.x-.4,z:q.z-.7});
  Object.assign(w,{x:q.x+10,z:q.z+10});
  for(const h of [v,w])assert.equal(BRUSH9.at(m.map,h),BRUSH9.at(m.map,u));
  const a=u.hp,b=v.hp,c=w.hp;
  cast(s);assert(u.hp<a&&v.hp<b);assert.equal(w.hp,c);receipt(m);
  for(const h of [u,v,w])visible(m,h,h!==w);
  advance(m,20);for(const h of [u,v,w])visible(m,h,false);
});
test('Empty grass and a missed enemy in that grass do not grant vision',()=>{
  const s=match(),{m,q,u}=s;
  Object.assign(u,{x:q.x+10,z:q.z+10});
  assert(BRUSH9.at(m.map,u));
  const hp=u.hp;cast(s);assert.equal(u.hp,hp);visible(m,u,false);
  assert.equal(m.brushHitsFor('A','local').length,0);
  Object.assign(u,q);advance(m,1);visible(m,u,false);
});
test('Full shield counts · stasis does not',()=>{
  for(const immune of [false,true]){
    const s=match(),{m,p,u}=s,hp=u.hp;
    if(immune)u.shop160.stasis=m.t+2.5;else m.shield23(p,u,3000,7,0);
    const shield=u.shield;cast(s);assert.equal(u.hp,hp);
    if(!immune)assert(u.shield<shield);
    assert.equal(m.brushHitsFor('A','local').length,immune?0:1);
    visible(m,u,!immune);advance(m,20);visible(m,u,false);
  }
});
test('Visible via ally · leaving sight immediately hides a normal hit',()=>{
  const s=match(),{m,a,u,q}=s;
  Object.assign(a,{x:q.x-.4,z:q.z-.7});visible(m,u,true);
  const hp=u.hp;cast(s);assert(u.hp<hp);assert.equal(m.brushHitsFor('A','local').length,0);
  Object.assign(a,{x:-113,z:-110});advance(m,1);visible(m,u,false);
});
test('Dusk delayed hit checks vision on impact, not on cast',()=>{
  for(const enters of [true,false]){
    const s=match('dusk'),{m,u,q}=s;
    const outside={x:q.x-5.3,z:q.z};
    assert(!BRUSH9.at(m.map,outside));
    Object.assign(u,enters?outside:q);
    const hp=u.hp;cast(s);advance(m,5);Object.assign(u,enters?q:outside);advance(m,5);
    assert(u.hp<hp,'must be inside spell');assert.equal(m.brushHitsFor('A','local').length,enters?1:0);
    Object.assign(u,q);visible(m,u,enters);
    advance(m,19);visible(m,u,enters);advance(m);visible(m,u,false);
  }
});
test('Natural vision persists after one second when an ally enters during reveal',()=>{
  const s=match(),{m,u,a,q}=s;
  cast(s);advance(m,13);Object.assign(a,q);advance(m,8);visible(m,u,true);
  Object.assign(a,{x:-113,z:-110});advance(m);visible(m,u,false);
});
test('Direct damage outside a cast and a minion hit never reveal an operator',()=>{
  const s=match(),{m,p,q,u}=s;
  m.damage(p,u,100,false,false,1);visible(m,u,false);
  Object.assign(u,{x:q.x+10,z:q.z+10});
  m.spawnWave();const minion=m.units.find(t=>t.team==='E'&&t.kind==='minion');
  Object.assign(minion,q);const hp=minion.hp;
  cast(s);assert(minion.hp<hp);assert(!m.visible('A',minion));visible(m,u,false);
  assert.equal(m.brushHitsFor('A','local').length,0);
});
for(const [hero,slot,x] of [['dionysus',1,10],['duke234',0,10],['gdglow',1,5.5]]){
  test(hero+' · subsequent pulses and moving within the bush do not extend vision',()=>{
    const s=match(hero,x),{m,u,q}=s;
    let hp=u.hp,first=-1,n=0;const seq=new Set();cast(s,slot);
    for(let k=0;k<109;k++){
      if(k)advance(m);
      if(u.hp<hp){
        n++;
        // Some periodic hits resolve at the start of the simulation step.
        // Measure from the actual stamped impact, never the following snapshot.
        if(first<0)first=Math.round((receipt(m).time-60)/.05);
      }
      hp=u.hp;
      if(k===25)Object.assign(u,{x:q.x-.5,z:q.z-.7});
      const seen=first>=0&&k-first<20;
      assert.equal(m.visible('A',u),seen,hero+' step '+k);
      if([0,19,20,21,40,80].includes(k-first))visible(m,u,seen);
      for(const r of m.brushHitsFor('A','local'))seq.add(r.seq);
    }
    assert(n>=3);assert.deepEqual([...seq],[1]);
  });
}
test('A new independent cast can reveal again after expiry',()=>{
  const s=match(),{m,p,u}=s;
  cast(s);advance(m,20);visible(m,u,false);
  p.skillCd[1]=0;cast(s);assert.equal(receipt(m).seq,2);visible(m,u,true);
  advance(m,19);visible(m,u,true);advance(m);visible(m,u,false);
});

test('Two casts eight ticks apart refresh only the duration, no second feedback while visible',()=>{
  const s=match(),{m,p,u}=s;
  cast(s);advance(m,8);const hp=u.hp;p.skillCd[1]=0;cast(s);
  assert(u.hp<hp);assert.equal(receipt(m).seq,1);
  advance(m,12);visible(m,u,true);advance(m,7);visible(m,u,true);
  advance(m);visible(m,u,false);
});
test('A second cast while naturally visible does not renew hidden-contact vision',()=>{
  const s=match(),{m,p,u,a,q}=s;
  cast(s);advance(m,8);Object.assign(a,{x:q.x+.7,z:q.z+.3});
  p.skillCd[1]=0;cast(s);assert.equal(receipt(m).seq,1);
  Object.assign(a,{x:-113,z:-110});advance(m,12);visible(m,u,false);
});
test('Two simultaneous allied casters receive their own confirmation, other allies only see the reveal',()=>{
  const s=match(),{m,p,u,a,q}=s;
  Object.assign(a,{x:p.x+2,z:p.z});
  cast(s);cast({...s,p:a});assert(has(m.snapshot('A','A2'),u.id));
  assert.equal(m.brushHitsFor('A','local').length,1);
  assert.equal(m.brushHitsFor('A',a.id).length,1);
  assert.equal(m.brushHitsFor('A','A2').length,0);
  advance(m,20);visible(m,u,false);
});
test('A visible first pulse does not reveal the target when a later pulse lands in fog',()=>{
  const s=match('duke234'),{m,u,a,q}=s;Object.assign(a,q);
  visible(m,u,true);cast(s,0);advance(m,11);const hp=u.hp;
  Object.assign(a,{x:-113,z:-110});visible(m,u,false);
  advance(m,11);assert(u.hp<hp);visible(m,u,false);assert(!m.brushHitsFor('A','local').length);
});
test('A strike by team E reveals to E, and does not broadcast a receipt',()=>{
  const s=match(),{m,p,u,q}=s;
  Object.assign(u,{x:q.x-10,z:q.z});Object.assign(p,q);
  assert(!m.visible('E',p));const hp=p.hp;
  cast({...s,p:u});advance(m,10);assert(p.hp<hp);assert(m.visible('E',p));
  assert(has(m.snapshot('E','V'),p.id));assert(!m.snapshot('E','V').brushHits);
  assert(!m.snapshot('A',p.id).brushHits);advance(m,20);assert(!m.visible('E',p));
});

test('Existing longer true sight cannot be shortened by a brush hit',()=>{
  const s=match(),{m,p,u}=s;u.revealed={A:m.t+2.5};
  cast(s);advance(m,21);visible(m,u,true);advance(m,31);visible(m,u,false);
});
test('Separate stealth still applies while brush sight is active',()=>{
  const s=match(),{m,u}=s;
  cast(s);visible(m,u,true);
  u.trioStealthUntil209=m.t+.4;advance(m);assert(!m.visible('A',u));
  advance(m,9);visible(m,u,true);advance(m,10);visible(m,u,false);
});

test('Typhon · Q and E cannot probe a bush and R cannot lock a hidden enemy',()=>{
  const s=match('typhon'),{m,p,u,q}=s,hp=u.hp;
  cast(s,0);cast(s,1);advance(m,2);
  assert.equal(m.skill(p,2,{...q,id:u.id}),false);
  assert.equal(u.hp,hp);visible(m,u,false);
  assert.equal(m.brushHitsFor('A','local').length,0);
});
