'use strict';
// Match safety checks. Step the same source and Unity command adapter used in
// a game, with AI disabled and units arranged on a straight part of mid.
const {test}=require('node:test');
const assert=require('node:assert/strict');
const {create,ctx,skill}=require('./brush-fixture.cjs');
const near=(a,b,epsilon=1e-5)=>assert.ok(Math.abs(a-b)<epsilon,a+' != '+b);
const at=(x,z=0)=>({x,z});
const move=(x,z=0)=>ctx.ashOrder({type:'move',x,z});
function setup(){
  const {m,p,u,v,a,byId}=create('saria');
  for(const f of m.players){f.bot=false;f.target=f.dest=f.goal=f.path=null;}
  Object.assign(p,at(0));
  const cast=(action,q=at(24))=>ctx.ashOrder({type:'skill',i:2,slot:2,action,p:q,x:q.x,z:q.z});
  const tick=n=>{for(let i=0;i<n;i++)m.tick(.05);};
  const self=()=>m.snapshot('A').units.find(x=>x.id===p.id).saria1511;
  return {m,p,u,v,a,byId,cast,tick,self};
}

test('Injector travels after raising the weapon and heals only the first injured ally',()=>{
  const {m,p,a,u,tick,self}=setup();
  Object.assign(a,at(8),{hp:400});
  Object.assign(u,at(11));
  p.hp=150;
  const mp=p.mp,enemy=u.hp,ad=p.ad;
  assert.notEqual(skill(0,at(0)),'ok');
  assert.equal(skill(0,at(12)),'ok');
  near(p.mp,mp-45);
  assert.equal(self().charges,1);
  assert.notEqual(skill(0,at(12)),'ok');
  tick(3);
  assert.equal(m.sariaDarts?.length||0,0);
  tick(2);
  assert.equal(a.hp,400);
  const live=m.snapshot('A').flyingProjectiles195.find(q=>q.kind==='injection');
  assert.ok(live.x>0 && live.x<a.x);
  tick(5);
  near(a.hp,400+3.108*ad);
  assert.equal(u.hp,enemy);
  assert.equal(m.sariaDarts.length,0);
  assert.equal(m.events.filter(e=>e.type==='combatHeal160'&&e.action==='injector'&&e.to===a.id&&e.slot===0).length,1);
  assert.ok(p.hp<200);
  assert.ok(self().recharge<7.2); // ally heal triggers Saria's own cooldown trait
});

test('Healthy allies pass the dart, but a closer enemy intercepts it and takes one brief stun',()=>{
  const {m,p,a,u,v,tick}=setup();
  Object.assign(a,at(4));
  Object.assign(u,at(8));Object.assign(v,at(11));
  const hp=u.hp,back=v.hp;
  assert.equal(skill(0,at(2)),'ok');
  tick(9);
  assert.ok(u.hp<hp && u.hp>=hp-(85+.35*p.ad)-1 && u.stun>0 && u.stun<=.40);
  assert.equal(v.hp,back);
  tick(9);
  assert.equal(u.stun,0);
  assert.equal(m.events.filter(e=>e.from===p.id&&e.type==='hit').length,1);
});

test('Two charges refill sequentially. Zero-length aim and spamming cannot create a free shot',()=>{
  const {p,u,v,tick,self}=setup();
  Object.assign(u,at(7,1.25));Object.assign(v,at(13.55));
  const hp=u.hp,far=v.hp;
  assert.equal(skill(0,at(18)),'ok');
  tick(5);
  assert.notEqual(skill(0,at(18)),'ok');
  tick(1);
  assert.equal(skill(0,at(18)),'ok');
  assert.equal(self().charges,0);
  tick(140);
  assert.equal(self().charges,0);
  assert.notEqual(skill(0,at(18)),'ok');
  assert.equal(u.hp,hp);assert.equal(v.hp,far);
  tick(15);assert.equal(self().charges,1);
  tick(160);assert.equal(self().charges,2);
  near(p.skillCd[0],0);
});

test('An aimed dart can miss. It cannot guide itself to a sidestepping victim or traverse a hidden caster in snapshots',()=>{
  const {m,p,u,tick}=setup();
  Object.assign(u,at(11));
  const hp=u.hp;
  assert.equal(skill(0,u),'ok');
  tick(5);
  Object.assign(u,at(2,5));
  const visible=m.visible;
  m.visible=function(team,b,...args){return team==='E'&&b===p?false:visible.call(this,team,b,...args);};
  assert.ok(!m.snapshot('E').flyingProjectiles195?.some(q=>q.kind==='injection'));
  tick(13);
  assert.equal(u.hp,hp);
  assert.equal(m.sariaDarts.length,0);
});

test('Medicine Dispensing scales damage from 2.4 to 3.552 AD without cutting the heal or slow',()=>{
  for (const rank of [1,2,3,4,5]){
    const {m,p,a,u}=setup();
    p.skillLv[1]=rank;
    Object.assign(a,at(3),{hp:250});
    Object.assign(u,at(9));
    const real=m.damage;
    let damage;
    m.damage=function(from,to,n,magic,...rest){
      if(from===p&&to===u){damage=n;assert.ok(magic);}
      return real.call(this,from,to,n,magic,...rest);
    };
    assert.equal(skill(1,p),'ok');
    const rate=(1+(rank-1)*.12)*p.ad;
    near(damage,rate*2.4);near(a.hp,250+rate*1.4);
    near(u.slow,3);
  }
});

test('Charge allows walking at 40%, can aim independently, and sends only a bounded direction',()=>{
  const {p,cast,tick,self}=setup();
  const before=p.mp;
  assert.equal(cast('punchDown',at(12)),'ok');
  near(p.mp,before-100);
  assert.equal(move(0,1),'ok');tick(10);
  near(p.z,.5*p.speed*.4);
  assert.equal(move(0,0),'ok');
  assert.equal(cast('punchAim',at(-9,p.z)),'ok');
  const f=self().fist;
  assert.equal(f.phase,'brace');near(f.dx,-1);near(f.dz,0);near(f.reach,10);
  assert.notEqual(skill(1,p),'ok');
  assert.notEqual(cast('punchDown'),'ok');
  const atRelease=p.z;
  assert.equal(cast('punchRelease',at(0,852)),'ok');
  tick(6);near(p.z-atRelease,10);near(p.x,0);
  assert.equal(self().fist.phase,'ready');
  assert.notEqual(cast('punchRelease'),'ok');
});

test('Tap, half and full charge: distance and physical hit scale together, no double hit',()=>{
  for(const steps of [0,15,30,49]){
    const {m,p,u,v,cast,tick}=setup();
    Object.assign(p,at(-10));Object.assign(u,at(-7));Object.assign(v,at(4));
    const real=m.damage,hits=[];
    m.damage=function(from,to,n,magic,...rest){
      if(from===p){hits.push(to.id);near(n,(130+p.ad*.6)*(1+Math.min(1,steps/30)));assert.equal(magic,false);}
      return real.call(this,from,to,n,magic,...rest);
    };
    assert.equal(cast('punchDown'),'ok');tick(steps);
    assert.equal(cast('punchRelease'),'ok');tick(2);
    near(u.stun,.45);tick(8);
    near(p.x,-10+6+12*Math.min(1,steps/30));
    assert.deepEqual(hits,steps>=30?[u.id,v.id]:[u.id]);
    assert.equal(p.fist.phase,'ready');
  }
});

test('Dash pierces heroes, a soldier and a monster in one sweep. Friendly units, towers and flanks are safe',()=>{
  const {m,p,u,v,a,byId,cast,tick}=setup();
  Object.assign(p,at(-10));Object.assign(u,at(-6));Object.assign(a,at(-1),{hp:900});
  Object.assign(v,at(6));Object.assign(byId.W,at(1,2.31));
  const copy=(kind,x)=>{const obj={...u,kind,x,id:'fake-'+kind};m.units.push(obj);return obj;};
  const minion=copy('minion',-3),camp=copy('monster',0),tower=copy('tower',4);
  const hits=[];
  const damage=m.damage;
  m.damage=function(from,to,...args){
    if(from===p)hits.push(to.id);
    return damage.call(this,from,to,...args);
  };
  cast('punchDown');tick(30);cast('punchRelease');tick(10);
  assert.deepEqual(hits.sort(),[u.id,v.id,minion.id,camp.id].sort());
  assert.ok(!hits.includes(tower.id));near(p.x,8);
});

test('A thin wall stops the punch before the target. A miss still grants the full recast',()=>{
  const {m,p,u,cast,tick}=setup();
  const walk=m.nav.walkClear24;
  m.nav.walkClear24=function(x,z){return !(x>=2.01&&x<2.22)&&walk.call(this,x,z);};
  Object.assign(u,at(4));
  const hp=u.hp;
  cast('punchDown');tick(6);cast('punchRelease');tick(2);
  assert.ok(p.x>1.8 && p.x<2.01);
  assert.equal(hp,u.hp);
  assert.equal(p.fist.phase,'ready');
  p.mp=0;
  assert.equal(cast('calcium'),'ok');
  assert.equal(p.mp,0);
});

test('Recast after a whiff: exact one-second channel, then a moving heal and vulnerability field',()=>{
  const {p,u,a,cast,tick}=setup();
  Object.assign(p,at(-6));
  cast('punchDown');cast('punchRelease');tick(3);
  assert.equal(cast('calcium'),'ok');
  assert.notEqual(move(1),'ok');
  assert.notEqual(skill(1,p),'ok');
  const old=p.x;
  tick(19);assert.equal(p.buffs.saria2,undefined);
  assert.equal(p.fist.phase,'ground');
  near(p.x,old);tick(1);
  near(p.buffs.saria2.t,10);
  Object.assign(a,at(-9,-9),{hp:222});Object.assign(u,at(11.5,11.5));
  tick(1);assert.ok(a.hp>222);assert.ok(!u.buffs.calciumVuln);
  assert.equal(move(.707,.707),'ok');tick(9);
  assert.ok(Math.hypot(p.x-old,p.z)>4 && u.buffs.calciumVuln?.t>0 && u.slow>0);
  assert.equal(move(0),'ok');const fixed=a.hp;tick(5);near(a.hp,fixed);
  assert.equal(skill(1,p),'ok');
});

test('Hard CC and silence cancel windup or the last tick of channel; no stale release may restart it',()=>{
  for(const phase of ['brace','ground'])for(const kind of ['stun','root23','silence23']){
    const {m,p,u,cast,tick}=setup();
    cast('punchDown');tick(4);
    if(phase==='ground'){cast('punchRelease');tick(5);cast('calcium');tick(19);}
    assert.equal(p.fist.phase,phase);
    m.control23(p,kind,.15,u);
    tick(6);
    assert.ok(!p.fist&&!p.buffs.saria2&&p.skillCd[2]>0);
    assert.notEqual(cast('punchRelease'),'ok');
    assert.notEqual(cast('calcium'),'ok');
  }
});

test('Esc, expired recast and death all clear the correct stage; a lost release cannot launch automatically',()=>{
  for(const end of ['cancel','timeout','death','expired']){
    const {p,cast,tick}=setup();
    cast('punchDown');
    if(end==='cancel')assert.equal(cast('punchCancel'),'ok');
    if(end==='death'){p.hp=0;p.alive=false;p.respawn=10;}
    if(end==='expired'){cast('punchRelease');tick(5);}
    tick(104);
    assert.ok(!p.fist&&!p.buffs.saria2);
    assert.notEqual(cast('calcium'),'ok');
    if(end!=='death')near(p.x,end==='expired'?6:0);
  }
});

test('The middle river bank stops a fully charged eastward dash on this map',()=>{
  const {m,p,u,cast,tick}=setup();
  Object.assign(p,at(-8));Object.assign(u,at(10));
  const life=u.hp;
  cast('punchDown');tick(30);cast('punchRelease');tick(10);
  assert.ok(m.nav.walkClear24(p.x,p.z)&&!m.nav.walkClear24(p.x+.15,p.z));
  assert.ok(p.x<10 && p.x>9);
  assert.equal(u.hp,life);
  assert.ok(m.events.some(e=>e.type==='sariaFist'&&e.action==='wall'));
});
