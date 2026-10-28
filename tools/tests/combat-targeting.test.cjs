'use strict';
const test=require('node:test'),assert=require('node:assert/strict'),fs=require('node:fs'),path=require('node:path'),vm=require('node:vm');
const root=path.resolve(__dirname,'../..'),{Match}=require('../../game/lan-core.cjs'),config=JSON.parse(fs.readFileSync(path.join(root,'game/lan-config.json'),'utf8'));
function make(hero='chen'){
 const c=structuredClone(config);c.training176=true;c.devSandbox=true;c.theresisUnlocked=true;c.solids=[];c.map.walls23=[];
 const m=new Match(c,[{id:'p',hero,team:'A'},{id:'q',hero:'chen',team:'E'}],{fillAI:false});m.t=20;m.wave=1e9;m.ai=()=>{};
 const p=m.players[0];p.x=p.z=0;p.level=6;p.skillLv=[0,0,0];p.input={x:0,z:0};m.stats(p);
 assert(m.intent(p.id,{type:'training176',action:'dummyAdd',x:0,z:3,maxHp:1000000,mode:'locked'}));
 const u=m.units.find(u=>u.trainingDummy176);u.x=0;u.z=Math.min(3,p.range*.8);u.home={x:u.x,z:u.z};m.units=[p,u];m.players=[p];m.visible=()=>true;return{m,p,u};
}
const order=u=>({type:'attack',autoAttack199:true,target199:u.id,p:{x:u.x,z:u.z}});
const advance=(m,seconds)=>{for(let t=0;t<seconds-1e-8;t+=.005)m.tick(.005);};
const hits=(m,p,u)=>m.events.filter(e=>e.type==='hit'&&e.from===p.id&&e.to===u.id&&e.n>0);
function launch(m,p,u){assert(m.attack(p,u));for(let i=0;i<100&&p.attack188.phase==='windup';i++)m.tick(.005);assert.equal(p.attack188.phase,'recovery');}
test('A stops movement and starts exactly one attack, including Mlynar and same-tick movement',()=>{
 for(const hero of ['chen','mlynar','exusiai'])for(const sameTick of [false,true]){
  const{m,p,u}=make(hero);p.dest={x:10,z:0};p.input={x:1,z:0};p.inputTime=m.t;if(sameTick)p.walkAttackTick153=m.tickNo;
  assert.equal(m.intent(p.id,order(u)),true);assert.equal(p.dest,null);
  if(sameTick){assert(p.pendingAutoAttack199);m.tick(.005);}assert.equal(p.attack188.phase,'windup');
  advance(m,.5);assert.equal(m.events.filter(e=>e.type==='attackWindup188').length,1);assert(hits(m,p,u).length>0);
 }
});
test('Cooldown A and invalid target preserve movement, animation and timer',()=>{
 for(const invalid of ['cooldown','dead','ally','hidden','range','missing']){
  const{m,p,u}=make();p.dest={x:10,z:0};p.anim='move';p.cd=invalid==='cooldown'?.7:0;
  if(invalid==='dead')u.alive=false;if(invalid==='ally')u.team=p.team;if(invalid==='hidden')m.visible=()=>false;if(invalid==='range')u.z=100;
  const c=order(u);if(invalid==='missing')c.target199='missing';const before=JSON.stringify([p.dest,p.anim,p.cd,p.input]);
  assert.equal(m.intent(p.id,c),false,invalid);assert.equal(JSON.stringify([p.dest,p.anim,p.cd,p.input]),before);assert.equal(p.attack188,undefined);
 }
});
test('New movement cancels queued A without resurrecting an attack next tick',()=>{const{m,p,u}=make();p.walkAttackTick153=m.tickNo;assert(m.intent(p.id,order(u)));assert(m.intent(p.id,{type:'moveTo',x:10,z:0}));m.tick(.005);assert.equal(p.pendingAutoAttack199,null);assert.equal(p.attack188,undefined);assert(p.dest);});
test('Windup is 15% clamped to 60–180ms; damage waits until release and snapshot exposes cooldown',()=>{
 for(const interval of [.2,1,3]){const{m,p,u}=make();p.atkCd=interval;assert(m.attack(p,u));assert.equal(p.attack188.windup,Math.min(.18,Math.max(.06,interval*.15)));assert.equal(hits(m,p,u).length,0);assert.equal(p.cd,interval);assert.equal(m.snapshot('A').roster.find(r=>r.id===p.id).basicAttackCd199,interval);}
});
test('Every enabled hero: released basic still hits after target leaves range/vision and player moves',()=>{
 const heroes=Object.values(config.heroes).filter(h=>h.key&&h.implemented!==false&&!h.disabled&&!h.previewOnly).map(h=>h.key);assert(heroes.length>=30);
 for(const hero of heroes){const{m,p,u}=make(hero);launch(m,p,u);u.x=60;u.z=50;u.home={x:u.x,z:u.z};m.visible=()=>false;m.intent(p.id,{type:'move',x:-1,z:0});advance(m,1);assert(hits(m,p,u).length>0,hero);}
});
test('Eyja companion airborne bolt keeps its target after range/vision loss; cannot start another shot',()=>{
 const{m,p,u}=make('eyja');p.skillLv=[1,0,0];p.mp=p.maxMp;assert(m.skill(p,0,u));const s=m.units.find(x=>x.eyjaSummon149f);assert(s);s.cd=0;
 m.tick(.005);assert(m.events.some(e=>e.type==='attack'&&e.from===s.id));assert.equal(hits(m,p,u).length,0);
 u.x=60;u.z=50;u.home={x:u.x,z:u.z};m.visible=()=>false;advance(m,1.8);assert.equal(hits(m,p,u).length,1);assert.equal(m.events.filter(e=>e.type==='attack'&&e.from===s.id).length,1);
});
test('Launched basics survive later dash/skill attack-sequence changes for all enabled heroes',()=>{
 for(const h of Object.values(config.heroes).filter(h=>h.key&&h.implemented!==false&&!h.disabled&&!h.previewOnly)){
  const{m,p,u}=make(h.key);launch(m,p,u);m.dash23(p,{x:-8,z:0},8);u.x=60;u.z=50;u.home={x:u.x,z:u.z};m.visible=()=>false;advance(m,1);assert(hits(m,p,u).length>0,h.key);
 }
});
test('Ines actual E after release keeps the airborne hit; death still invalidates it',()=>{
 for(const die of [false,true]){const{m,p,u}=make('ines');p.skillLv=[0,1,0];launch(m,p,u);assert.equal(hits(m,p,u).length,0);assert(m.skill(p,1,{x:-7,z:0}));if(die){p.alive=false;p.hp=0;p.deaths++;}u.x=60;u.z=50;u.home={x:u.x,z:u.z};advance(m,.5);assert.equal(hits(m,p,u).length,die?0:1);}
});
function client(result=true){
 const near={id:'near',net:{id:'near'},x:1,z:0},mouse={id:'mouse',net:{id:'mouse'},x:4,z:0};let reply=result;
 const c={window:{__TARGETING181:{}},performance:{now:()=>1},LAN:{active:true,me:{alive:true,basicAttackCd199:0},views:new Map()},mouseNDC:{x:0,y:0},cssW:1000,cssH:800,mouseWorld:{x:4,z:0},playerPosition181:()=>({x:0,z:0}),attackRange181:()=>5,unitCandidates181:()=>[near,mouse],hoverTarget181:()=>null,targetBounds181:u=>({x:u===mouse?500:200,y:400,rx:10,ry:10}),TARGETING181:{miniGoal:{x:9,z:9}},lolMoveTarget21:{x:9,z:9},commands:[],issueAttack181:()=>null};
 c.lanCmd=cmd=>{c.commands.push(cmd);return reply;};vm.createContext(c);vm.runInContext(fs.readFileSync(path.join(root,'art-source/combat199/targeting.js'),'utf8'),c);return{c,near,mouse,reply:r=>{reply=r;}};
}
test('Client chooses hovered/near-mouse enemy first, falls back to nearest player, includes neutral ids',()=>{
 const{c,near,mouse}=client();assert.equal(c.window.__ATTACK_TARGETING199.select(),mouse);c.mouseNDC.x=.9;assert.equal(c.window.__ATTACK_TARGETING199.select(),near);c.hoverTarget181=()=>mouse;assert.equal(c.window.__ATTACK_TARGETING199.select(),mouse);
 mouse.net.id='neutral-camp';assert.equal(c.issueAttack181(),mouse);assert.equal(c.commands[0].target199,'neutral-camp');assert.equal(c.TARGETING181.miniGoal,null);
});
test('Client never stops on rejected/cooldown A; stale remote acknowledgement cannot cancel newer movement',async()=>{
 const{c}=client(false);const goal=c.lolMoveTarget21;assert.equal(c.issueAttack181(),null);assert.equal(c.lolMoveTarget21,goal);c.LAN.me.basicAttackCd199=.5;const count=c.commands.length;c.issueAttack181();assert.equal(c.commands.length,count);
 let done;const pending=new Promise(resolve=>{done=resolve;}),remote=client(pending).c;assert.equal(remote.issueAttack181(),null);remote.lanCmd({type:'moveTo',x:10,z:10});const newer={x:10,z:10};remote.lolMoveTarget21=newer;done({accepted:true});await pending;await Promise.resolve();assert.equal(remote.lolMoveTarget21,newer);
});
test('Installed browser core and targeting match sources; runtime patch is idempotent',()=>{
 const U=require('../jian186-patch-utils.cjs'),patch=require('../patch-combat199.cjs'),html=fs.readFileSync(path.join(root,'game/moba_single.html'),'utf8'),file=U.linkedRuntime(html),source=fs.readFileSync(path.join(root,'game/assets',file),'utf8'),core=fs.readFileSync(path.join(root,'game/lan-core.cjs'),'utf8');
 assert.equal(patch.buildRuntime(source,core),source);assert(file.includes(U.sha256(source).slice(0,20)));assert.equal(JSON.parse(fs.readFileSync(path.join(root,'game/assets-manifest.json'),'utf8'))[file].bytes,Buffer.byteLength(source));
});
