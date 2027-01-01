'use strict';
const {duel,close}=require('./operator-duel.cjs');
const test=require('node:test'),assert=require('node:assert/strict');
const hits=(m,p)=>m.events.filter(e=>e.from===p.id&&e.type==='hit');
const indicator=(m,p)=>m.snapshot(p.team).units.find(unit=>unit.id===p.id).legacy154.typ;
const mark=x=>x.frame().typhonFields?.find(v=>v.mark);
for(const solo of [false,true]){
 const mode=solo?'solo':'room';
 const duelCase=(o={})=>duel('typhon',{solo,...o});
 test(mode+' 51–57, 89–91 • Q stances, armor and no legacy attack bonus',()=>{
   const {m,p,u,skill,step,row}=duelCase();
   const near=p.as,mp=p.mp;
   close(p.range,13);close(m.attackReachP0(p),13);close(m.attackDefault199(p),.22);
   assert(m.attack(p,u));step(.6);
   close(hits(m,p)[0].n,Math.round(.8*p.ad*100/(100+.93*u.armor)));
   close(p.legacy154.typ.n,1);assert(!u.slow&&!u.stun);
   skill(0);close(p.mp,mp);close(p.skillCd[0],1);assert(row().typhonFar);
   close(p.range,19.5);close(m.attackDefault199(p),.475);close(p.as,near/1.3/1.3);
   assert(!m.skill(p,0,p));step(1.1);
   assert(m.attack(p,u));step(.8);
   close(hits(m,p)[1].n,Math.round(p.ad*1.18*100/(100+.86*u.armor)));
   skill(0);close(p.range,13);step(6.1);assert(!p.legacy154.typ);
 });
 test(mode+' 53, 58–61, 93 • E four attacks, opener slow, final stun and no stacking twice',()=>{
   const {m,p,u,skill,step}=duelCase();
   const mp=p.mp;skill(1);
   close(mp-p.mp,60);close(p.skillCd[1],13.2);assert.equal(hits(m,p).length,0);
   for(let j=1;j<=4;j++){
     assert(m.attack(p,u));step(.6);close(p.legacy154.typ.n,j);
     assert.equal(hits(m,p).length,j*2);
     if(j===1){
       close(u.slowPct23,.2);assert(u.slow>0&&u.slow<=1);
       close(hits(m,p)[0].n,Math.round(p.ad*.8*1.25*100/(100+.93*u.armor)));
       close(hits(m,p)[1].n,Math.round(p.ad*.5*100/(100+.93*u.armor)));
     }else assert(!u.slow);
     assert.equal(u.stun>0,j===4);assert(u.stun<=.6);
     step(.6);
   }
   assert(!p.buffs.typhon1);
   skill(2);step(.65);assert(!u.slow,'same victim within 8 s');
   close(p.legacy154.typ.n,5);
 });
 test(mode+' 57, 60, 93 • E chooses second enemy and inherits far stance, expires',()=>{
   const {m,p,u,skill,step}=duelCase();
   const v=m.players.find(x=>x.id==='E1'),w=m.players.find(x=>x.id==='E2');
   v.x=u.x;v.z=1;w.x=u.x;w.z=4;
   skill(0);skill(1);assert(m.attack(p,u));step(.85);
   assert.deepEqual(hits(m,p).map(x=>x.to),[u.id,v.id]);
   close(hits(m,p)[0].n,Math.round(p.ad*1.18*1.25*100/(100+.93*u.armor)));
   close(hits(m,p)[1].n,Math.round(p.ad*.65*1.25*100/(100+v.armor)));
   assert(!w.slow&&v.slow>0&&u.slow>0);
   assert.equal(p.legacy154.typ.id,u.id);step(5.4);assert(!p.buffs.typhon1);
 });
 test(mode+' 62–66, 94 • visible hero only, reveal, pause, frozen landing and free recast',()=>{
   const {m,p,u,skill,step,frame,row}=duelCase();
   u.x=22;assert(!m.visible(p.team,u));assert(!m.skill(p,2,u));
   const ally=m.players.find(x=>x.id==='A1');ally.x=20;ally.z=0;u.x=23.1;
   assert(m.visible(p.team,u));assert(!m.skill(p,2,u));
   skill(0);const speed=p.speed;u.x=23;
   const mp=p.mp;skill(2);close(mp-p.mp,100);close(p.range,26);close(p.atkCd,1.5);
   close(p.speed,.85*speed);assert(!m.attack(p,u));assert(!m.skill(p,1,p));
   close(row().typhonShotsP0,5);close(row().skill28.cost[2],0);
   ally.x=-40;u.x=31;step(1.2);close(row().typhonShotsP0,5);
   assert(m.visible(p.team,u)&&frame().units.some(x=>x.id===u.id));assert(!m.skill(p,0,p));
   u.x=26;step(.1);close(row().typhonShotsP0,4);close(frame().typhonFields[0].x,26);
   const hp=u.hp;u.x=18;step(.5);assert(u.hp>=hp);assert(!frame().typhonFields);
   p.mp=0;skill(2);close(p.skillCd[2],70);close(p.range,19.5);close(p.speed,speed);
 });
 test(mode+' 51, 89, 94 • R armor ignore is per victim, independent of unit order',()=>{
   function volleys(reverse){
     const {m,p,u,step,skill}=duelCase(),v=m.players.find(x=>x.id==='E1');
     v.x=u.x;v.z=2;
     if(reverse){
       const a=m.units.indexOf(u),b=m.units.indexOf(v);
       [m.units[a],m.units[b]]=[m.units[b],m.units[a]];
     }
     skill(2);step(.5);
     const hp=[u.hp,v.hp];
     step(1.5);
     const damage=[u,v].map((target,i)=>{
       const arrows=hits(m,p).filter(e=>e.to===target.id).map(e=>e.n);
       assert.equal(arrows.length,6);
       // A second full volley uses stacks 4, 5, 5, including on the splash victim.
       for(let k=3;k<6;k++){
         const raw=(30+.55*p.ad)*(1+.6*(1-hp[i]/target.maxHp));
         const armor=target.armor*(1-.07*Math.min(k+1,5));
         close(arrows[k],Math.round(raw*100/(100+armor)));
         hp[i]-=arrows[k];
       }
       return arrows;
     });
     const shown=indicator(m,p);
     assert.equal(shown.id,u.id);close(shown.n,5);
     skill(2);assert(m.attack(p,u));step(.6);
     close(hits(m,p).at(-1).n,Math.round(.8*p.ad*100/(100+.65*u.armor)));
     return damage;
   }
   assert.deepEqual(volleys(false),volleys(true));
 });
 test(mode+' 51, 89 • ordinary attacks still require consecutive hits after switching targets',()=>{
   const {m,p,u,step}=duelCase(),v=m.players.find(x=>x.id==='E1');
   v.x=u.x;v.z=2;
   for(const target of [u,v,u]){
     assert(m.attack(p,target));step(1.2);
     const shown=indicator(m,p);
     assert.equal(shown.id,target.id);close(shown.n,1);
   }
 });
 test(mode+' 65, 94 • splash alone never takes the indicator, but a new mark target can',()=>{
   const {m,p,u,skill,step}=duelCase(),v=m.players.find(x=>x.id==='E1'),w=m.players.find(x=>x.id==='E2');
   v.x=u.x;v.z=1;
   skill(2);step(.1);u.z=5;step(.4);
   assert.equal(hits(m,p).length,3);assert.equal(indicator(m,p),null);
   u.z=0;u.hp=1;step(1.5);
   assert(!u.alive);assert.equal(indicator(m,p),null);
   w.x=v.x;w.z=2;step(1.5);
   const shown=indicator(m,p);
   assert.equal(shown.id,v.id);close(shown.n,5);
   assert.equal(hits(m,p).filter(e=>e.to===w.id).length,3);
 });
 test(mode+' 51, 94 • splash stacks expire six seconds after that victim’s own last hit',()=>{
   const {m,p,u,skill,step}=duelCase(),v=m.players.find(x=>x.id==='E1');
   v.x=u.x;v.z=2;skill(2);step(.5);
   v.z=6;step(4.5);
   const x=u.x;u.x=28;step(1.25);u.x=x;v.z=2;
   const hp=v.hp;step(.5);
   const arrows=hits(m,p).filter(e=>e.to===v.id);
   assert.equal(arrows.length,6);
   const raw=(30+.55*p.ad)*(1+.6*(1-hp/v.maxHp));
   close(arrows[3].n,Math.round(raw*100/(100+.93*v.armor)));
   close(p.legacy154.typ.n,5);
 });
 test(mode+' 63–66, 94 • three arrows and mark, no chaining, consumes remainder',()=>{
   const x=duelCase(),{m,p,u,skill,step,row}=x;
   skill(2);step(.25);assert.equal(hits(m,p).length,0);
   step(.25);assert.equal(hits(m,p).length,3);close(p.legacy154.typ.n,3);
   close(hits(m,p)[0].n,Math.round((30+.55*p.ad)*1.25*100/(100+.93*u.armor)));
   u.hp=1;step(1.5);assert(!u.alive);close(row().typhonShotsP0,3);
   const first=mark(x);assert(first);close(first.x,u.x);assert(first.end-m.t<=8);
   const v=m.players.find(q=>q.id==='E1');v.x=u.x;v.z=5;
   step(1.5);close(row().typhonShotsP0,3);
   v.z=2;p.x=first.x-24;step(.25);close(row().typhonShotsP0,3);
   p.x=first.x-23;v.hp=1;step(.6);assert(!v.alive);
   close(row().typhonShotsP0,2);close(mark(x).end,first.end);close(mark(x).z,first.z);
   step(8);assert(!mark(x));assert(p.skillCd[2]>60);
 });
 test(mode+' 64–66, 94 • five volleys and 1.5 s cadence, cooldown on final release',()=>{
   const {m,p,u,skill,step,dt}=duelCase();
   skill(2);
   for(let i=0;i<5;i++){
     u.hp=u.maxHp;step(i?1.5:dt);
     if(i<4){close(p.skillCd[2],0);close(p.buffs.typhon2.charges,4-i);}
   }
   const shots=m.events.filter(e=>e.type==='attack'&&e.from===p.id&&e.slot===2);
   assert.equal(shots.length,5);
   for(let j=1;j<5;j++)close(shots[j].time-shots[j-1].time,1.5);
   assert(!p.buffs.typhon2);close(p.skillCd[2],70);step(.5);assert.equal(hits(m,p).length,15);
 });
}
