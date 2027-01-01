'use strict';
const test = require('node:test');
const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const read = name => fs.readFileSync(path.join(__dirname,'../..',name),'utf8').replace(/^\uFEFF/,'');
const local = name => read('unity/Assets/Resources/'+name);
const config = JSON.parse(local('Match/Config.bytes'));
const spring=read('unity/Assets/Scripts/Battle/Skills/SpringRules.cs').match(/Source=@"([\s\S]*?)"; } }/)[1].replaceAll('""','"');
function open(id='chen',solo=false,training=false,extra={}){
 const g = new Function('module',[local('Match/Core.bytes'),local('Match/Draft.bytes'),local('Match/Studio.bytes'),
   local('LocalMatch.js.txt'),spring,
   'return {ashCatalog,ashOrder,ashPresentationView,ashBegin,ashBeginRoom,ashBeginSolo87,ashUnitySeatView,ashTeamView,ashLocalSnapshot,ashDeltaSnapshot,match:()=>battle}']
   .join('\n;\n'))({exports:{}});
 g.ashCatalog(config);
 const summons=['flash','heal'];
 const team=(side,hero)=>[...new Set([hero,'chen','bagpipe','logos','typhon','haruka','ines','zuole'])]
    .slice(0,5).map((hero,i)=>({id:side==='A'&&i===0?'local':side+i,name:hero,hero,team:side,summons,
        theresisTrialUnlocked:true,dukeTrialUnlocked:true}));
 const seats=[...team('A',id),...team('E','logos')];
 g[training?'ashBegin':solo?'ashBeginSolo87':'ashBeginRoom']({training,map:'sanctuary-forest-185',grandSanctuary:true,team:'A',hero:id,summons,seats:training?undefined:seats,...extra});
 const m=g.match(),p=m.players.find(q=>q.id==='local');
 const capture=(team='A',player='local')=>JSON.parse(g.ashUnitySeatView({team,player}));
 const me=()=>capture().units.find(q=>q.id==='local');
 return {g,m,p,me,capture};
}
const close=(n,expected)=>assert(Math.abs(n-expected)<1e-6,n+' != '+expected);
test('PC and Android use the same projection as the room authority',()=>{
 assert.equal(read('game/lan-core.cjs'),local('Match/Core.bytes'));
});
test('each operator exposes finite resolved stats; preview-only operators stay in solo training',()=>{
 for(const [id,hero] of Object.entries(config.heroes)){
  const {p,m,me}=open(id,true,!!hero.previewOnly);
  m.tick(.05);
  const row=me(),s=row.Attributes;
  assert.equal(p.hero,id);
  assert(s && row.hero===id,id);
  const {Available,...values}=s;
  assert.equal(Available,true);
  for(const [name,value] of Object.entries(values))assert(Number.isFinite(value),id+' '+name);
  close(s.Attack,p.ad);close(s.Arts||0,p.ap||0);close(s.Armor,p.armor);close(s.Resistance,p.mr);
  close(s.AttacksPerSecond,p.as);close(s.CritPower,p.critDamage);
  close(row.range,p.range);
 }
});
test('buy, sell and item modifiers use the live actor, not catalogue defaults',()=>{
 const {g,m,p,me}=open();
 const before=me().Attributes.Attack;
 assert.equal(g.ashOrder({type:'buy',id:'arena_1036'}),'ok');
 close(me().Attributes.Attack,before+10);
 assert.equal(g.ashOrder({type:'sell',id:'arena_1036'}),'ok');
 close(me().Attributes.Attack,before);
 p.items=['arena_3036','arena_3053','arena_3153','arena_6697','arena_3135','arena_6616'];
 m.stats(p);
 const s=me().Attributes;
 close(s.Haste,20);close(s.Crit,.25);close(s.ArmorRatio,.35);close(s.ArmorFlat,18);
 close(s.ArtsRatio,.4);close(s.LifeSteal,.1);close(s.HealPower,.1);close(s.Tenacity,.2);
 close(s.ResourceRegen,m.base149k(p).mpRegen+2.5);
 p.items=['arena_3009','arena_3146','arena_6664','arena_3020'];m.stats(p);
 p.slow=1;p.slowPct23=.4;p.buffs.guard={t:2};p.buffs.blue={t:5};
 const second=me().Attributes;
 close(second.SlowResist,.25);close(second.Move,p.speed*.7);
 close(second.GeneralReduction,.3);close(second.Omni,p.itemStats160.omni);close(second.ArtsFlat,12);
 close(second.HealthRegen,p.maxHp*.001);close(second.ResourceRegen,2*m.base149k(p).mpRegen);
 assert.equal(second.ArmorFlat,undefined);
});
test('mana-free, level-scaled blood, death, and both trials',()=>{
 const adventurer=open('hellagur',true).me();
 assert.equal(adventurer.maxMp,0);assert.equal(adventurer.Attributes.ResourceRegen,undefined);
 const {m,p,me}=open('duke234',true);
 const base=me().duke234.maxBlood;
 p.level=18;m.stats(p);
 assert(me().duke234.maxBlood>base);
 close(me().Attributes.ResourceRegen,me().duke234.maxBlood*m.c.heroes.duke234.bloodRegenRatio);
 p.alive=false;p.hp=0;
 assert.equal(me().alive,false);close(me().Attributes.Attack,p.ad);
 for(const dukeTrial of [false,true]){
  const {me,m}=open('chen',true,false,{trial:true,dukeTrial,seats:undefined});
  assert.equal(m.players.length,2);assert(me().Attributes);
  assert(!m.snapshot('E').units.some(u=>u.Attributes));
 }
});
test('room A/E, observer, roster, settlement and wrong-side reprojection',()=>{
 const {m,g,capture}=open();
 const a=m.players.find(u=>u.id==='local'),e=m.players.find(u=>u.id==='E0');
 // Leave spawn protection and bring both players into mutual vision.
 m.tick(.025);m.t=30;
 a.x=a.z=e.z=0;e.x=4;m.tick(.025);
 for(const [team,player] of [['A','local'],['E','E0']]){
  const view=m.snapshot(team);
  assert(view.units.some(u=>u.kind==='hero'&&u.team!==team));
  for(const f of [view,capture(team,player),JSON.parse(g.ashTeamView(team))]){
   assert(f.units.some(u=>u.id===player&&u.Attributes));
   assert(!f.units.some(u=>u.Attributes && (u.team!==team||u.kind!=='hero')));
   assert(!f.roster.some(u=>u.Attributes));
  }
  const other=team==='A'?'E':'A';
  assert(!JSON.parse(g.ashLocalSnapshot(view,other)).units.some(u=>u.Attributes));
  assert(!g.ashPresentationView(view,other).units.some(u=>u.Attributes));
 }
 assert(!m.snapshot().units.some(u=>u.Attributes));
 m.result='A';assert(!m.snapshot('A').units.some(u=>u.Attributes));
});
test('changed stats reach the delta without modifying the previous frame',()=>{
 const {m,g,p}=open('chen',true);
 const delta=full=>JSON.parse(g.ashDeltaSnapshot(m.snapshot('A'),full,false,'A'));
 const first=delta(true),old=first.frame.units.find(u=>u.id===p.id);
 p.items.push('arena_1036');m.stats(p);
 const second=delta(false),next=second.frame.units.find(u=>u.id===p.id);
 assert.equal(second.basis,first.sequence);
 close(next.Attributes.Attack,old.Attributes.Attack+10);
 close(next.Attributes.Attack,p.ad);
});
