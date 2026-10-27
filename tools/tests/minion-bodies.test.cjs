'use strict';
const test=require('node:test');
const assert=require('node:assert/strict');
const fs=require('node:fs');
const path=require('node:path');
const root=path.resolve(__dirname,'../..');
const {Match,MinionBodies189}=require(path.join(root,'game/lan-core.cjs'));
const template=JSON.parse(fs.readFileSync(path.join(root,'game/lan-config.json'),'utf8'));
function fixture(){
 const config=structuredClone(template);config.solids=[];config.map.walls23=[];
 const m=new Match(config,[{id:'p',team:'A',hero:'ulpian',name:'p',summons:['flash','heal']},{id:'e',team:'E',hero:'wisdel',name:'e',summons:['flash','heal']}],{fillAI:false});
 m.t=10;m.wave=10000;
 for(const u of m.units){u.x=120;u.z=120;u.bot=false;u.input={x:0,z:0};u.dest=null;}
 return m;
}
function unit(m,id,x,z,extra={}){return m.add({id,kind:'minion',role:'melee',team:'A',x,z,maxHp:100000,ad:0,armor:0,mr:0,range:4,atkCd:1.15,cd:0,speed:5,gold:0,...extra});}
const distance=(a,b)=>Math.hypot(a.x-b.x,a.z-b.z);
function minGap(rows){let gap=Infinity;for(let i=0;i<rows.length;i++)for(let j=i+1;j<rows.length;j++)gap=Math.min(gap,distance(rows[i],rows[j])-rows[i].bodyRadius189-rows[j].bodyRadius189);return gap;}

test('ordinary and siege minions expose appropriate collision radii in authoritative snapshots',()=>{
 const m=fixture(),a=unit(m,'a',0,0),b=unit(m,'b',5,0,{role:'siege'});
 assert.equal(a.bodyRadius189,1.7);assert.equal(b.bodyRadius189,1.85);
 const snap=m.snapshot('A');assert.equal(snap.units.find(u=>u.id===a.id).bodyRadius189,1.7);
 assert.equal(MinionBodies189.normalRadius,1.7);
});
test('exactly stacked units separate gradually and deterministically',()=>{
 const m=fixture(),rows=Array.from({length:12},(_,i)=>unit(m,'stack-'+i,0,0));
 m.separateMinions189(.05);
 assert.ok(rows.every(u=>Math.hypot(u.x,u.z)<=.200001),'no instant teleport out of a crowd');
 for(let n=0;n<180;n++)m.separateMinions189(.05);
 assert.ok(minGap(rows)>-.02,'coincident spawn piles must unwind into distinct bodies');
 const m2=fixture(),copy=Array.from({length:12},(_,i)=>unit(m2,'stack-'+i,0,0));m2.units.reverse();
 for(let n=0;n<181;n++)m2.separateMinions189(.05);
 for(let i=0;i<rows.length;i++)assert.ok(distance(rows[i],copy[i])<1e-8,'unit array order must not change collision results');
});
test('walking minions cannot pass through another minion and can sidestep it',()=>{
 const m=fixture(),walker=unit(m,'walker',-5,0),blocker=unit(m,'blocker',0,0,{root23:100});
 let progress=-5;
 for(let n=0;n<120;n++){m.tickNo++;const before={x:walker.x,z:walker.z};m.move(walker,8,0,.05);m.separateMinions189(.05);assert.ok(distance(walker,blocker)>=walker.bodyRadius189+blocker.bodyRadius189-.00001);assert.ok(distance(before,walker)<=.450001);progress=Math.max(progress,walker.x);}
 assert.ok(progress>2,'a stationary minion must not permanently block the lane');
 assert.equal(blocker.x,0);assert.equal(blocker.z,0);
});
test('collision checks cover the swept movement segment at high speeds',()=>{
 const m=fixture(),a=unit(m,'a',-4,0,{speed:100}),b=unit(m,'b',0,0,{root23:100});
 m.tickNo++;m.move(a,8,0,.1);
 assert.ok(!(a.x>3.8&&Math.abs(a.z)<.1),'do not tunnel straight through the blocker');
 assert.ok(distance(a,b)>=a.bodyRadius189+b.bodyRadius189-.00001);
});
test('body separation respects walls and map bounds',()=>{
 const m=fixture();m.map.walls23=[{collision:true,blocking28:true,points:[{x:0,z:-10},{x:5,z:-10},{x:5,z:10},{x:0,z:10}]}];m.nav.setArena160(m.map);
 const rows=[unit(m,'a',-1,0),unit(m,'b',-1,0),unit(m,'c',-1,.1)];
 for(let n=0;n<80;n++){m.separateMinions189(.05);for(const u of rows)assert.ok(m.nav.walkClear24(u.x,u.z),'never eject a minion through a wall');}
 assert.ok(minGap(rows)>-.03);
});
test('dead units are not blockers and hero positions are never pushed',()=>{
 const m=fixture(),a=unit(m,'a',-3,0),dead=unit(m,'dead',0,0,{alive:false});
 dead.alive=false; // Match.add initializes every new unit alive; explicitly simulate a corpse.
 const hero=m.players[0];hero.x=0;hero.z=0;
 for(let n=0;n<24;n++){m.tickNo++;m.move(a,3,0,.05);m.separateMinions189(.05);}
 assert.ok(a.x>1);assert.equal(hero.x,0);assert.equal(hero.z,0);assert.equal(dead.x,0);
});
test('a single minion retains its original walking speed',()=>{
 const m=fixture(),a=unit(m,'a',0,0);m.tickNo++;
 m.move(a,20,0,.05);m.separateMinions189(.05);
 assert.ok(Math.abs(a.x-.25)<1e-8);assert.ok(Math.abs(a.z)<1e-8);
});
test('opposing minions retain spacing while fighting instead of stacking on a target',()=>{
 const m=fixture(),rows=[];
 for(const team of ['A','E'])for(let i=0;i<4;i++)rows.push(unit(m,team+i,team==='A'?-2:2,0,{team,ad:1}));
 let shots=0,last=0;
 for(let n=0;n<160;n++){m.tick(.05);for(const e of m.events.filter(e=>e.id>last)){if(e.type==='attack')shots++;last=Math.max(last,e.id);}}
 assert.ok(shots>8,'frontline units must keep attacking');assert.ok(minGap(rows)>-.08);
});
test('turning lane waypoints keep a wave progressing without overlapping',()=>{
 const m=fixture(),route=[{x:-10,z:-20},{x:-10,z:0},{x:0,z:0},{x:0,z:20}];
 const rows=Array.from({length:5},(_,i)=>unit(m,'turn-'+i,-10,-1-i*3,{route:structuredClone(route),routeIndex:1}));
 for(let n=0;n<180;n++)m.tick(.05);
 assert.ok(rows.some(u=>u.z>5&&u.x>-2),'the wave must get around the corner');
 assert.ok(minGap(rows)>-.04);
});
test('small-unit collision rules are identical in the client and server cores',()=>{
 const server=fs.readFileSync(path.join(root,'game/lan-core.cjs'),'utf8'),html=fs.readFileSync(path.join(root,'game/moba_single.html'),'utf8');
 const name=[...html.matchAll(/assets\/(runtime-[^"']+\.js)/g)].at(-1)[1],client=fs.readFileSync(path.join(root,'game/assets',name),'utf8');
 const section=s=>s.slice(s.indexOf('/* MINION_BODIES189_BEGIN */'),s.indexOf('/* MINION_BODIES189_END */')).replace(/\r\n/g,'\n');
 assert.ok(section(server).length>1000);assert.equal(section(client),section(server));
});

test('a narrow corridor keeps a following wave moving instead of causing a permanent body block',()=>{
 const m=fixture();m.map.walls23=[
  {collision:true,blocking28:true,points:[{x:-30,z:3},{x:30,z:3},{x:30,z:10},{x:-30,z:10}]},
  {collision:true,blocking28:true,points:[{x:-30,z:-10},{x:30,z:-10},{x:30,z:-3},{x:-30,z:-3}]}
 ];m.nav.setArena160(m.map);
 const rows=Array.from({length:4},(_,i)=>unit(m,'corridor-'+i,-20+i*5.4,0));
 for(let n=0;n<120;n++){
  m.tickNo++;for(const u of rows)m.move(u,25,0,.05);m.separateMinions189(.05);
  assert.ok(minGap(rows)>-.001);for(const u of rows)assert.ok(m.nav.walkClear24(u.x,u.z));
 }
 assert.ok(rows.every(u=>u.x>0),'all followers must get through the corridor');
});

test('allied units leave visible personal space beyond their physical bodies',()=>{
 const m=fixture(),rows=Array.from({length:8},(_,i)=>unit(m,'space-'+i,0,0));
 for(let i=0;i<240;i++)m.separateMinions189(.05);
 assert.ok(minGap(rows)>MinionBodies189.allyGap-.03,'normal allied centers should be at least 5.4 units apart');
});

test('normal and siege opponents can still reach their unmodified melee range',()=>{
 const m=fixture(),a=unit(m,'normal',-4,0,{ad:1}),b=unit(m,'siege',4,0,{role:'siege',team:'E',ad:1});
 let attacks=0,last=0;for(let i=0;i<160;i++){m.tick(.05);for(const e of m.events.filter(e=>e.id>last)){if(e.type==='attack')attacks++;last=Math.max(last,e.id);}}
 assert.ok(attacks>=8);assert.equal(a.range,4);assert.equal(b.range,4);assert.ok(distance(a,b)>=3.89999);
});

test('ranged minions already in range hold position and fire without retreating',()=>{
 const m=fixture(),ranged=unit(m,'ranged',-4,0,{role:'ranged',range:11,ad:1}),enemy=unit(m,'enemy',0,0,{team:'E',root23:100});
 for(let i=0;i<80;i++)m.tick(.05);
 assert.ok(Math.abs(distance(ranged,enemy)-4)<1e-8,'never walk backwards to regain maximum range');
 assert.ok(m.events.some(e=>e.type==='attack'&&e.from===ranged.id));
 const before={x:ranged.x,z:ranged.z};for(let i=0;i<20;i++)m.tick(.05);
 assert.ok(distance(ranged,before)<1e-8,'a stationary target must not cause back-and-forth walking');assert.equal(ranged.range,11);
});

test('ranged minions approaching from outside range stop at the range edge',()=>{
 const m=fixture(),ranged=unit(m,'ranged',-14,0,{role:'ranged',range:11,ad:1}),enemy=unit(m,'enemy',0,0,{team:'E',root23:100});
 for(let i=0;i<80;i++)m.tick(.05);
 assert.ok(distance(ranged,enemy)>=10.4&&distance(ranged,enemy)<=11);assert.ok(m.events.some(e=>e.type==='attack'&&e.from===ranged.id));
});

test('ranged minions hold when the enemy closes, without changing their attack cooldown',()=>{
 const m=fixture(),ranged=unit(m,'ranged',-10.6,0,{role:'ranged',range:11,ad:1}),enemy=unit(m,'enemy',0,0,{team:'E',root23:100});
 m.tick(.05);const cd=ranged.cd;enemy.x=-5;
 for(let i=0;i<50;i++)m.tick(.05);
 assert.ok(Math.abs(ranged.x+10.6)<1e-8);assert.ok(distance(ranged,enemy)<6);assert.equal(ranged.atkCd,1.15);assert.ok(cd>0);
});

test('blocked ranged minions already in range keep firing without moving',()=>{
 const m=fixture(),ranged=unit(m,'ranged',-4,0,{role:'ranged',range:11,ad:1}),enemy=unit(m,'enemy',0,0,{team:'E',root23:100});
 const move=m.move;m.move=function(p,...args){if(p===ranged)return false;return move.call(this,p,...args);};
 for(let i=0;i<30;i++)m.tick(.05);
 assert.ok(m.events.some(e=>e.type==='attack'&&e.from===ranged.id));assert.equal(ranged.x,-4);assert.equal(ranged.z,0);
});

test('ranged positioning leaves melee, siege, rooted and training dummy units unchanged',()=>{
 const m=fixture(),enemy=unit(m,'enemy',0,0,{team:'E',root23:100});
 for(const extra of [{role:'melee'},{role:'siege'},{role:'ranged',trainingDummy176:true}]){
  const a=unit(m,'special-'+JSON.stringify(extra),-5,0,{range:11,...extra});
  assert.equal(m.rangedSpacing190(a,enemy,.05),false);assert.equal(a.x,-5);
 }
 const rooted=unit(m,'rooted',-5,0,{role:'ranged',range:11,root23:100});
 assert.equal(m.rangedSpacing190(rooted,enemy,.05),false);assert.equal(rooted.x,-5);
});

test('the range-edge positioning hook exists in both authoritative cores',()=>{
 const html=fs.readFileSync(path.join(root,'game/moba_single.html'),'utf8'),name=[...html.matchAll(/assets\/(runtime-[^"']+\.js)/g)].at(-1)[1];
 for(const file of [path.join(root,'game/lan-core.cjs'),path.join(root,'game/assets',name)])assert.ok(fs.readFileSync(file,'utf8').includes('if(this.rangedSpacing190?.(p,u,dt))return;'));
});

test('ranged reinforcement variants use the same range-edge positioning',()=>{
 const m=fixture(),ranged=unit(m,'reinforcement',-14,0,{role:'costSpsbrR',ranged:true,costElite:'costSpsbrR',range:10,ad:1}),enemy=unit(m,'enemy',0,0,{team:'E',root23:100});
 for(let i=0;i<80;i++)m.tick(.05);
 assert.ok(distance(ranged,enemy)>=9.4&&distance(ranged,enemy)<=10);assert.ok(m.events.some(e=>e.type==='attack'&&e.from===ranged.id));
});

test('opposing shield minions at the collision boundary attack without orbiting',()=>{
 const m=fixture(),a=unit(m,'shield-A',-2.000001,0,{role:'siege',ad:1}),b=unit(m,'shield-E',2.000001,0,{role:'siege',team:'E',ad:1});
 const start=[{x:a.x,z:a.z},{x:b.x,z:b.z}];let shots=0,last=0,pathLength=0;
 for(let i=0;i<160;i++){
  const before=[{x:a.x,z:a.z},{x:b.x,z:b.z}];m.tick(.05);pathLength+=distance(a,before[0])+distance(b,before[1]);
  for(const e of m.events.filter(e=>e.id>last)){if(e.type==='attack'&&[a.id,b.id].includes(e.from))shots++;last=Math.max(last,e.id);}
 }
 assert.ok(shots>=10,'both shields must keep attacking at contact');assert.ok(pathLength<.001,'no sideways circling at the 4-unit body boundary');
 assert.ok(distance(a,start[0])<.001&&distance(b,start[1])<.001);
});

test('small movements of a combat target update the live lane chase instead of stale waypoints',()=>{
 const m=fixture(),a=unit(m,'chaser',0,0,{route:[{x:-10,z:0},{x:30,z:0}],routeIndex:1}),b=unit(m,'target',10,0,{team:'E'});
 a.target=b.id;a.laneTarget170=b.id;m.tickNo++;m.move(a,b.x,b.z,.05);
 b.x=9.8;b.z=.4;m.tickNo++;m.move(a,b.x,b.z,.05);
 assert.ok(a.z>0,'follow the new target position even when it moved less than two units');
});

test('engaged minions are not forced to back off or shuffle for allied comfort spacing',()=>{
 const m=fixture(),rows=[];
 for(const team of ['A','E'])for(let i=0;i<2;i++)rows.push(unit(m,team+i,team==='A'?-2:2,i*4.5,{team,ad:1}));
 const initial=rows.map(u=>({x:u.x,z:u.z}));for(let i=0;i<80;i++)m.tick(.05);
 for(let i=0;i<rows.length;i++)assert.ok(distance(rows[i],initial[i])<.001,'combat contact takes priority over soft personal space');
});

test('a minion keeps its valid in-range target despite a slightly nearer opponent',()=>{
 const m=fixture(),a=unit(m,'a',-4,0),current=unit(m,'current',0,0,{team:'E'}),other=unit(m,'nearer',-.02,1,{team:'E'});
 a.laneTarget170=current.id;other.x=-.2;m.minionTick170(a,.05);assert.equal(a.target,current.id);
 current.alive=false;m.minionTick170(a,.05);assert.equal(a.target,other.id,'a dead target must be replaced');
});

test('live lane chase and target selection remain identical in client/server cores',()=>{
 const html=fs.readFileSync(path.join(root,'game/moba_single.html'),'utf8'),name=[...html.matchAll(/assets\/(runtime-[^"']+\.js)/g)].at(-1)[1],client=fs.readFileSync(path.join(root,'game/assets',name),'utf8'),server=fs.readFileSync(path.join(root,'game/lan-core.cjs'),'utf8');
 for(const [begin,end] of [['/* LANE_NAVIGATION176_BEGIN */','/* LANE_NAVIGATION176_END */'],['P.minionTick170=function(p,dt){','P.neutralLegal170=function']]){
  const section=s=>s.slice(s.indexOf(begin),s.indexOf(end,s.indexOf(begin))).replace(/\r\n/g,'\n');assert.equal(section(client),section(server));
 }
});

test('an old target just outside range never masks another enemy that can already be attacked',()=>{
 const m=fixture(),a=unit(m,'rear',0,0,{ad:1}),old=unit(m,'old',4.4,0,{team:'E',root23:100}),free=unit(m,'free',0,4,{team:'E',root23:100});
 a.laneTarget170=old.id;m.minionTick170(a,.05);
 assert.equal(a.target,free.id);assert.equal(a.x,0);assert.equal(a.z,0);
 assert.ok(m.events.some(e=>e.type==='attack'&&e.from===a.id&&e.to===free.id));
});

test('a friendly body blocking the closest enemy causes a reachable enemy to be selected',()=>{
 const m=fixture(),a=unit(m,'rear',0,0,{ad:1}),ally=unit(m,'ally',3.8,0,{root23:100}),blocked=unit(m,'blocked',7.6,0,{team:'E',root23:100}),free=unit(m,'free',0,9,{team:'E',root23:100});
 a.laneTarget170=blocked.id;m.minionTick170(a,.05);assert.equal(a.target,free.id,'straight-line distance alone must not win over a clear approach');
 for(let i=0;i<80;i++)m.tick(.05);
 assert.ok(m.events.some(e=>e.type==='attack'&&e.from===a.id&&e.to===free.id));assert.ok(distance(a,ally)>=a.bodyRadius189+ally.bodyRadius189-.00001);
});

test('a blocked lane minion does not prevent attacking an in-range enemy of another unit class',()=>{
 const m=fixture(),a=unit(m,'rear',0,0,{ad:1});unit(m,'ally',3.8,0,{root23:100});const blocked=unit(m,'blocked',7.6,0,{team:'E',root23:100});
 const hero=m.players[1];hero.x=0;hero.z=3.9;hero.bot=false;hero.alive=true;
 a.laneTarget170=blocked.id;m.minionTick170(a,.05);assert.equal(a.target,hero.id);
 assert.ok(m.events.some(e=>e.type==='attack'&&e.from===a.id&&e.to===hero.id));
});

test('a lone blocked target is still reached by sidestepping a teammate rather than losing aggro',()=>{
 const m=fixture(),a=unit(m,'rear',0,0,{ad:1}),ally=unit(m,'ally',3.8,0,{root23:100}),enemy=unit(m,'enemy',7.6,0,{team:'E',root23:100});
 a.laneTarget170=enemy.id;let attacked=false;
 for(let i=0;i<160;i++){m.tick(.05);assert.ok(distance(a,ally)>=a.bodyRadius189+ally.bodyRadius189-.00001);assert.ok(a.x>=-1.001,'only a short bounded backwards sidestep is permitted');attacked||=m.events.some(e=>e.type==='attack'&&e.from===a.id&&e.to===enemy.id);}
 assert.ok(attacked);assert.equal(a.target,enemy.id);
});

test('a fully blocked narrow lane resumes acquisition after the teammate leaves without crossing bodies or walls',()=>{
 const m=fixture();m.map.walls23=[
  {collision:true,blocking28:true,points:[{x:-20,z:3},{x:20,z:3},{x:20,z:12},{x:-20,z:12}]},
  {collision:true,blocking28:true,points:[{x:-20,z:-12},{x:20,z:-12},{x:20,z:-3},{x:-20,z:-3}]}
 ];m.nav.setArena160(m.map);
 const a=unit(m,'rear',0,0,{ad:1}),ally=unit(m,'ally',3.8,0,{root23:100}),enemy=unit(m,'enemy',7.6,0,{team:'E',root23:100});
 for(let i=0;i<60;i++){m.tick(.05);assert.ok(distance(a,ally)>=a.bodyRadius189+ally.bodyRadius189-.00001);assert.ok(m.nav.walkClear24(a.x,a.z));}
 assert.ok(!m.events.some(e=>e.type==='attack'&&e.from===a.id));ally.alive=false;
 let attacked=false;for(let i=0;i<100;i++){m.tick(.05);attacked||=m.events.some(e=>e.type==='attack'&&e.from===a.id&&e.to===enemy.id);}
 assert.ok(attacked,'a temporary friendly block must not permanently suppress targeting');
});

test('assist aggro on a hero behind a teammate cannot hide an enemy already in attack range',()=>{
 const m=fixture(),a=unit(m,'rear',0,0,{ad:1});unit(m,'ally',3.8,0,{root23:100});const free=unit(m,'free',0,4,{team:'E',root23:100});
 const hero=m.players[1];hero.x=7.6;hero.z=0;hero.bot=false;
 a.helpTarget170=hero.id;a.helpUntil170=m.t+100;a.helpOrigin170={x:a.x,z:a.z};a.laneTarget170=hero.id;
 m.minionTick170(a,.05);assert.equal(a.target,free.id);assert.ok(m.events.some(e=>e.type==='attack'&&e.from===a.id&&e.to===free.id));
});

function wedge193(m,team='A',shield=false,wedged=false){
 const sign=team==='A'?1:-1,enemyTeam=team==='A'?'E':'A';
 const rear=unit(m,'rear-'+team,sign*(wedged?.4:0),0,{team,role:shield?'siege':'melee',ad:1});
 const allies=[-2,2].map((z,i)=>unit(m,'front-'+team+i,sign*3.8,z,{team,role:'ranged',range:11,root23:100}));
 const enemy=unit(m,'enemy-'+team,sign*7.6,0,{team:enemyTeam,root23:100});return{rear,allies,enemy,sign};
}

test('both teams can route around two stationary teammates instead of entering a permanent wedge',()=>{
 for(const team of ['A','E']){
  const m=fixture(),{rear,allies,enemy,sign}=wedge193(m,team);let attacked=false,minForward=0,maxSide=0,first=null;
  for(let i=0;i<160;i++){
   const before={x:rear.x,z:rear.z};m.tick(.05);minForward=Math.min(minForward,rear.x*sign);maxSide=Math.max(maxSide,Math.abs(rear.z));
   assert.ok(distance(before,rear)<=.450001,'detours must use the ordinary walking budget');
   for(const ally of allies)assert.ok(distance(rear,ally)>=rear.bodyRadius189+ally.bodyRadius189-.00001,'never pass through teammates');
   if(m.events.some(e=>e.type==='attack'&&e.from===rear.id&&e.to===enemy.id)){attacked=true;first??=i*.05;}
  }
  assert.ok(attacked&&first<4,'the rearguard must reach a free attack position');assert.ok(maxSide>4,'go around the crowd instead of shuffling in the pocket');assert.ok(minForward>=-1.001);
 }
});

test('an already wedged shield uses a bounded backwards sidestep then rejoins combat',()=>{
 const m=fixture(),{rear,allies,enemy}=wedge193(m,'A',true,true);const start=rear.x;let back=0,attacked=false;
 for(let i=0;i<160;i++){m.tick(.05);back=Math.max(back,start-rear.x);for(const ally of allies)assert.ok(distance(rear,ally)>=rear.bodyRadius189+ally.bodyRadius189-.00001);attacked||=m.events.some(e=>e.type==='attack'&&e.from===rear.id&&e.to===enemy.id);}
 assert.ok(back>.1&&back<=1.00001,'the approved escape is brief, not tactical retreat');assert.ok(attacked);
});

test('a wall on one flank makes the crowd detour use the other flank without crossing terrain',()=>{
 const m=fixture();m.map.walls23=[{collision:true,blocking28:true,points:[{x:-5,z:4},{x:14,z:4},{x:14,z:12},{x:-5,z:12}]}];m.nav.setArena160(m.map);
 const{rear,enemy}=wedge193(m);let minZ=0,attacked=false;
 for(let i=0;i<180;i++){m.tick(.05);assert.ok(m.nav.walkClear24(rear.x,rear.z));minZ=Math.min(minZ,rear.z);attacked||=m.events.some(e=>e.type==='attack'&&e.from===rear.id&&e.to===enemy.id);}
 assert.ok(minZ< -4);assert.ok(attacked);
});

test('a teammate entering a cached detour invalidates it safely and allows replanning',()=>{
 const m=fixture(),{rear,allies,enemy}=wedge193(m);for(let i=0;i<12;i++)m.tick(.05);
 const path=MinionBodies189.inspectDetour(rear);assert.ok(path?.path?.length>2);
 const blocker=unit(m,'moving-blocker',4,6,{root23:100});let attacked=false;
 for(let i=0;i<220;i++){m.tick(.05);for(const ally of [...allies,blocker])assert.ok(distance(rear,ally)>=rear.bodyRadius189+ally.bodyRadius189-.0001);attacked||=m.events.some(e=>e.type==='attack'&&e.from===rear.id&&e.to===enemy.id);}
 assert.ok(attacked,'a moving crowd must not leave the old detour permanently stuck');
});

test('large minion bodies cannot make melee contact permanently outside the attack gate',()=>{
 const m=fixture(),rear=unit(m,'shield',-7,0,{role:'siege',ad:1}),enemy=unit(m,'large',0,0,{team:'E',role:'harvester',root23:100});let attacked=false;
 for(let i=0;i<100;i++){m.tick(.05);attacked||=m.events.some(e=>e.type==='attack'&&e.from===rear.id&&e.to===enemy.id);}
 assert.ok(attacked);assert.ok(distance(rear,enemy)>=rear.bodyRadius189+enemy.bodyRadius189-.00001);assert.equal(rear.range,4,'weapon stats must not be changed');
});

test('lane resumption advances past stale waypoints for both teams without walking backwards',()=>{
 for(const team of ['A','E']){
  const sign=team==='A'?1:-1,m=fixture(),route=[-20,0,20,40].map(x=>({x:x*sign,z:0}));
  const a=unit(m,'survivor-'+team,12*sign,2,{team,route,routeIndex:1});let previous=12;
  for(let i=0;i<40;i++){m.tick(.05);const progress=a.x*sign;assert.ok(progress>=previous-1e-8,'never return to the old waypoint behind the fight');previous=progress;}
  assert.ok(a.routeIndex>=2);assert.ok(a.x*sign>20);
 }
});

test('winning a wave resumes from each survivor position without retreating into spawn order',()=>{
 const m=fixture(),route=[-20,0,20,40].map(x=>({x,z:0})),rows=[
  unit(m,'last-spawned-front',12,0,{ad:1,route:structuredClone(route),routeIndex:1}),
  unit(m,'first-spawned-ranged',8.1,1.8,{role:'ranged',range:11,ad:1,route:structuredClone(route),routeIndex:1}),
  unit(m,'middle-spawned-shield',8.1,-2.2,{role:'siege',ad:1,route:structuredClone(route),routeIndex:1})
 ];
 const enemy=unit(m,'last-enemy',16,0,{team:'E',root23:100});for(let i=0;i<20;i++)m.tick(.05);enemy.alive=false;
 const start=rows.map(u=>u.x),previous=[...start];
 for(let i=0;i<100;i++){m.tick(.05);for(let j=0;j<rows.length;j++){assert.ok(rows[j].x>=previous[j]-.002,'clearing the wave must not trigger backward regrouping');previous[j]=rows[j].x;}}
 for(let j=0;j<rows.length;j++)assert.ok(rows[j].x>start[j]+3,'every survivor must continue pushing');assert.ok(minGap(rows)>-.002);
});

test('combat past a corner rejoins the forward lane segment rather than revisiting the corner',()=>{
 const m=fixture(),route=[{x:-20,z:0},{x:0,z:0},{x:0,z:20},{x:20,z:20}],a=unit(m,'corner-survivor',4,12,{route,routeIndex:1});let previous=12;
 for(let i=0;i<20;i++){m.tick(.05);assert.ok(a.z>=previous-1e-8);previous=a.z;}
 assert.ok(a.routeIndex>=2);assert.ok(a.z>12);
});

test('a survivor beyond the final lane waypoint does not turn around to stand on it',()=>{
 const m=fixture();m.units=m.units.filter(u=>u.kind!=='base');
 const a=unit(m,'past-end',44,1,{route:[{x:-20,z:0},{x:0,z:0},{x:20,z:0},{x:40,z:0}],routeIndex:1});
 for(let i=0;i<40;i++)m.tick(.05);assert.equal(a.x,44);assert.equal(a.z,1);assert.equal(a.routeIndex,3);
});

test('a survivor past the final checkpoint continues forward to the enemy base when one exists',()=>{
 for(const team of ['A','E']){
  const m=fixture(),sign=team==='A'?1:-1;m.units=m.units.filter(u=>u.kind!=='base');
  const base=m.add({id:'objective',kind:'base',team:team==='A'?'E':'A',x:80*sign,z:1,hp:100000,maxHp:100000,range:0,ad:0,armor:0,mr:0,atkCd:1,cd:100});
  const a=unit(m,'past-end-'+team,44*sign,1,{team,route:[-20,0,20,40].map(x=>({x:x*sign,z:0})),routeIndex:1});
  const before=distance(a,base);let previous=a.x*sign;
  for(let i=0;i<40;i++){m.tick(.05);assert.ok(a.x*sign>=previous-1e-8);previous=a.x*sign;}
  assert.ok(distance(a,base)<before-5);assert.equal(a.routeIndex,3);
 }
});

test('allied comfort spacing cannot push a post-combat survivor backwards during its remaining windup',()=>{
 const m=fixture(),route=[-20,0,20,40].map(x=>({x,z:0}));
 const rear=unit(m,'rear',12,0,{route:structuredClone(route),routeIndex:1}),front=unit(m,'front',16,0,{route:structuredClone(route),routeIndex:1});
 rear.attackMoveUntil153=front.attackMoveUntil153=m.t+10;
 for(let i=0;i<20;i++){m.tick(.05);assert.ok(rear.x>=12-1e-8);assert.ok(front.x>=16-1e-8);}
 assert.ok(distance(rear,front)>=rear.bodyRadius189+front.bodyRadius189-.00001);
});

test('off-center survivors of both teams never choose backwards collision-avoidance steps after a wave dies',()=>{
 // Real diagonal-lane crowd: before this fix the ranged survivor backed up
 // on tick 17 even though its destination was still in front of it.
 const positions=[[-4.420211530786993,1.2104941797108666],[.8841709868079297,7.06196106558729],[-8.397095434525319,.11656593701673469],[.7075852470280946,-.1327386613875036],[-3.3306326064417076,-3.902248865975972],[6.723399488133448,.14362036259244598],[-3.6772172072701568,6.072077414918248],[1.8330293778495925,-5.971700857192161]];
 for(const team of ['A','E']){
  const sign=team==='A'?1:-1,m=fixture(),route=[-40,0,40,80].map(x=>({x:sign*x,z:sign*x}));
  const roles=['melee','ranged','siege','costSpsbr','costSpsbrR','costUrchin','melee','ranged'];
  const rows=positions.map(([x,z],i)=>unit(m,'a'+i,sign*x,sign*z,{team,role:roles[i],range:roles[i].includes('R')||roles[i]==='ranged'?11:4,route:structuredClone(route),routeIndex:1}));
  const enemy=unit(m,'last-enemy',12*sign,12*sign,{team:team==='A'?'E':'A'});enemy.alive=false;
  for(const u of rows)u.target=u.laneTarget170=enemy.id;
  const starts=rows.map(u=>(u.x+u.z)*sign/Math.SQRT2),previous=[...starts];
  for(let n=0;n<160;n++){
   m.tick(.05);for(let i=0;i<rows.length;i++){const forward=(rows[i].x+rows[i].z)*sign/Math.SQRT2;assert.ok(forward>=previous[i]-1e-6,`${team}/${roles[i]} must not backstep after clearing the wave`);previous[i]=forward;}
   assert.ok(minGap(rows)>-.001,'no walking through teammates to avoid retreating');
  }
  for(let i=0;i<rows.length;i++)assert.ok(previous[i]>starts[i]+5,'forward-only avoidance must not strand a survivor');
 }
});

test('post-combat hard body correction moves forward or sideways, never backwards',()=>{
 for(const team of ['A','E']){
  const sign=team==='A'?1:-1,m=fixture(),route=[-40,0,40,80].map(x=>({x:sign*x,z:sign*x}));
  const rear=unit(m,'rear',12*sign,12*sign,{team,role:'costSpsbr',costElite:'costSpsbr',route:structuredClone(route),routeIndex:2});
  const front=unit(m,'front',14*sign,14*sign,{team,role:'costUrchin',costElite:'costUrchin',route:structuredClone(route),routeIndex:2});
  let previous=(rear.x+rear.z)*sign/Math.SQRT2;
  for(let n=0;n<30;n++){m.separateMinions189(.05);const progress=(rear.x+rear.z)*sign/Math.SQRT2;assert.ok(progress>=previous-1e-6,'hard collision correction must not push survivors back');previous=progress;}
  assert.ok(distance(rear,front)>=rear.bodyRadius189+front.bodyRadius189-.001,'overlaps must still be resolved');
 }
});

test('passing a cached path node continues to a visible forward node instead of returning to the old node',()=>{
 const m=fixture();m.map.walls23=[{collision:true,blocking28:true,points:[{x:-2,z:-4},{x:2,z:-4},{x:2,z:4},{x:-2,z:4}]}];m.nav.setArena160(m.map);
 const a=unit(m,'survivor',-10,0,{route:[{x:-20,z:0},{x:20,z:0}],routeIndex:1});
 const path=m.nav.path;m.nav.path=()=>[{x:-6,z:0},{x:-6,z:7},{x:6,z:7},{x:10,z:0}];
 m.tickNo++;m.move(a,10,0,.05);m.nav.path=path;
 // Body avoidance can bypass a node's 0.15-unit arrival circle without changing
 // the lane goal. Do not restore that old path destination on the next frame.
 a.x=8;a.z=7;m.tickNo++;m.move(a,10,0,.05);
 assert.ok(a.x>8.01,'continue forwards instead of stalling against a backwards cached node');assert.ok(m.nav.walkClear24(a.x,a.z));
});

test('native diagonal lane walls allow exact sideways steering without backward regrouping',()=>{
 const m=new Match(structuredClone(template),[{id:'p',hero:'chen',team:'A'},{id:'q',hero:'chen',team:'E'}],{fillAI:false});m.wave=1e9;m.ai=()=>{};m.visible=()=>true;m.spawnWave();
 const a=m.units.find(u=>u.kind==='minion'&&u.team==='A'&&u.lane==='top'&&u.role==='ranged');assert.ok(a);
 // Use the actual spawn formation: allied separation used to push its rear
 // ranged unit into the wall pocket near (-74.9, -125.0) indefinitely.
 m.units=m.units.filter(u=>u.kind==='base'||u.kind==='minion'&&u.team==='A'&&u.lane==='top');
 for(let i=0;i<250;i++){
  const before={x:a.x,z:a.z},direction=m.laneForward194(a),index=a.routeIndex;m.tick(.1);
  if(index===a.routeIndex)assert.ok((a.x-before.x)*direction.x+(a.z-before.z)*direction.z>=-1e-6,'terrain avoidance must not introduce a backwards march');
  assert.ok(m.nav.walkLine24(before,a));
 }
 assert.ok(a.x>-30,'escape the native wall pocket instead of repeatedly rejecting every steering angle');
});
