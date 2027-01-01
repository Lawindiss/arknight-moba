'use strict';
// Local, deterministic tests using the same command handler and filtered snapshot as the PC player.
const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const vm = require('node:vm');
const {duel, game, resource, tick} = require('./windows-match-fixture.cjs');
const root = path.resolve(__dirname, '../..');
const snapshot = (m, team='A') => JSON.parse(game.ashLocalSnapshot(m.snapshot(team), team));
const unit = (m, p) => snapshot(m).units.find(u => u.id === p.id);
const events = (m, spell) => snapshot(m).events.filter(e => e.type === 'summon' && e.kind === spell);
function enter(spell, distance=7, hero='saria') {
    const state = duel(hero, distance);
    state.p.summons = ['flash', spell];
    return state;
}
function decoy(m, kind, team, x) {
    return m.add({id:'probe-' + kind, team, kind, name:kind, x, z:0, hp:777, maxHp:777,
        alive:true, buffs:{}, items:[], radius:1, speed:0, ad:0, cd:100});
}
function ignite(m, p, point, target) {
    return m.intent(p.id, {type:'summon', i:1, p:{x:point.x,z:point.z}, target});
}
{
    const {m,p,v} = enter('ignite', 12.6);
    const others = ['minion','camp','crab','summon','tower','base','dummy'].map((kind,i) =>
        decoy(m, kind, i===1 || i===2 ? 'N' : 'E', 1+i));
    const before = v.hp;
    for (const other of others) {
        assert.equal(ignite(m,p,other,other.id), false, other.kind+' explicit order');
        assert.equal(p.sumCd[1], 0);
    }
    assert.equal(events(m,'ignite').length, 0);
    assert.equal(ignite(m,p,others[0]), true, 'automatic lock ignores decoys');
    assert.equal(before-v.hp,230);
    assert.equal(p.sumCd[1],85);
    assert(others.every(o=>o.hp===777));
    assert.deepEqual(events(m,'ignite').map(e=>e.to),[v.id]);
}
for (const reason of ['range','dead','fog','friend','stale']) {
    const {m,p,v} = enter('ignite', reason==='range' ? 12.61 : 6);
    const minion = decoy(m,'minion','E',1);
    const hp = v.hp;
    if (reason==='dead') v.alive=false;
    if (reason==='fog') {
        const visible=m.visible.bind(m);
        m.visible=(team,u,...args)=>u!==v && visible(team,u,...args);
    }
    if (reason==='friend') v.team=p.team;
    assert.equal(ignite(m,p,minion,reason==='stale' ? 'removed-target' : undefined), false, reason);
    assert.equal(p.sumCd[1],0);
    assert.equal(minion.hp,777);
    assert.equal(v.hp,hp);
    assert.equal(m.events.filter(e=>e.type==='summon').length,0);
}
{
    const {m,p,v} = enter('ignite',8);
    const nearby = decoy(m,'minion','E',1);
    assert(ignite(m,p,nearby,v.id),'locked visible hero');
    assert.equal(nearby.hp,777);
    assert.equal(events(m,'ignite')[0].to, v.id);
}
{
    const {m,p} = enter('exhaust',18);
    const creep=decoy(m,'minion','E',1);
    assert(m.summon(p,1,creep,creep.id),'exhaust still applies to non-heroes');
    assert.equal(creep.slow,4);
}
console.log('IGNITE OK: hero at boundary, explicit/automatic, stale, ally, dead, fog, minions, summons, jungle, structures and Exhaust isolation.');

for (const [spell,bit] of [['ghost',1],['barrier',2],['exhaust',4]]) {
    const {m,p,v}=enter(spell);
    const affected=spell==='exhaust'?v:p;
    assert(m.summon(p,1,v,v.id));
    assert.equal(unit(m,affected).spellFlags & (8|bit),8|bit,spell);
    if (spell==='ghost') delete p.buffs.haste;
    if (spell==='exhaust') v.slow=0;
    if (spell==='barrier') {
        m.damage(v,p,31,false,true);
        const hit=snapshot(m).events.find(e=>e.type==='hit' && e.to===p.id);
        assert.equal(hit.absorbed171,31);
        assert(p.shield>0);
        m.damage(v,p,p.shield+5,false,true);
    }
    assert.equal(unit(m,affected).spellFlags & bit,0,spell+' release');
}
{
    const {m,p,v}=enter('heal');
    assert(m.summon(p,1));
    assert.deepEqual(events(m,'heal')[0].hitTargets,[], 'full health is not a heal');
    p.sumCd[1]=0;
    p.hp-=45; v.hp-=100;
    assert(m.summon(p,1));
    assert.deepEqual(events(m,'heal').at(-1).hitTargets,[p.id]);
    assert.equal(p.hp,p.maxHp);
}
{
    const {m,p,v}=enter('ghost',31);
    assert.equal(m.visible(p.team,v),false);
    assert(m.summon(v,0,{x:0,z:0}));
    assert(m.visible(p.team,v));
    const cue=events(m,'flash').at(-1);
    assert.equal(cue.x,v.x,'corrected flash destination');
    assert.equal(cue.z,v.z);
    assert(!('originX' in cue) && !('originZ' in cue) && !cue.team,'undisclosed blink origin');
    const own=snapshot(m,'E').events.find(e=>e.kind==='flash');
    assert.equal(own.originX,31);
}
{
    const {m,p,v}=enter('ghost',36);
    v.summons=['ghost','flash'];
    assert(!m.visible(p.team,v) && m.summon(v,0));
    v.x=4;
    assert(m.visible(p.team,v));
    assert.equal(events(m,'ghost').length,0,'later vision must not reveal a past hidden cast');
}
{
    const {m,p,v}=enter('barrier');
    p.items=['arena_3124','arena_2031','arena_2065'];
    m.stats(p);p.hp=p.maxHp*.65;
    m.itemActive160(p,1);m.itemActive160(p,2);m.itemOnhit160(p,v);
    const shown=unit(m,p).statusBuffs.map(b=>b.item).filter(Boolean);
    assert.deepEqual(shown.sort(),p.items.slice().sort(),'item status icon sources');
}
console.log('SUMMONER OK: states, absorption, heal patients, flash endpoints, fog filtering, equipment IDs.');

const north = fs.readFileSync(path.join(root,'game/patriot/patriot.js'),'utf8').trim();
const pcNorth = fs.readFileSync(path.join(root,'unity/Assets/Scripts/Battle/PatriotRules.cs'),'utf8')
    .match(/const string Source=@"((?:[^"]|"")*)";/)[1].replace(/""/g,'"').trim();
assert.equal(north,pcNorth);
vm.runInContext(north.replace('const beginPC=ashBeginLayer92;',
    'globalThis.installNorthForTest=install;const beginPC=ashBeginLayer92;'), game);
function patriot() {
    const {m,p} = duel('patriot',52);
    game.installNorthForTest(m);
    p.skillLv=[5,5,3];
    p.mp=p.maxMp;
    return {m,p};
}
{
    const {m,p}=patriot();
    assert(m.skill(p,2,p));
    tick(17);
    const guards=p.north.guards;
    assert.equal(guards.filter(g=>g.alive).length,4);
    assert.equal(new Set(guards.map(g=>g.id)).size,4);
    assert.equal(p.north.reduction,.08);
    tick(218);
    assert(guards.every(g=>!g.alive),'guards released after command');
}
{
    const {m,p}=patriot();
    p.north.destroy=true;
    const vision=()=>Math.max(...m.visionSources(p.team).filter(s=>s.kind==='hero').map(s=>s.r));
    assert(m.skill(p,2,{x:28,z:8}));
    const start=vision(); tick(20);
    const midway=vision(); tick(20);
    assert(midway>start && midway<50);
    assert(Math.abs(vision()-50)<1e-5,'full charge vision at 2 seconds');
    tick(9);
    assert.equal(p.north.channel,'throw');
    assert.equal(vision(),50);
    tick(2);
    assert.notEqual(p.north.channel,'throw');
    assert.equal(vision(),start);
}
console.log('PATRIOT OK: mirrored rules, four distinct guards, timed cleanup, vision growth, cap and auto release.');

{
    const {config} = require('./windows-match-fixture.cjs');
    for (const [id,hero] of Object.entries(config.heroes)) {
        const shown=game.ashHero(id,hero);
        assert.equal(shown.skillDescriptions.length,hero.skills.length+(hero.extraSkill202?1:0));
        for (const [i,skill] of hero.skills.entries()) {
            assert(shown.skillDescriptions[i]?.trim(), id + ' missing status description at ' + i);
            assert.equal(shown.skillDescriptions[i],skill.desc);
        }
    }
    const art = require('../art/status-atlas.cjs');
    const atlas = resource('FrontEnd/BuffAtlas.png');
    assert.equal(atlas.readUInt32BE(16),1024);
    assert.equal(atlas.readUInt32BE(20),1024);
    assert.equal(art.length,64);
    assert.equal(new Set(art.map(a=>a.main)).size,64,'distinct silhouettes');
    const catalog=fs.readFileSync(path.join(root,'unity/Assets/Scripts/Battle/BattleBuffs.cs'),'utf8');
    const records=[...catalog.matchAll(/\{"(\w+)",\((\d+),"/g)];
    assert.equal(records.length,59);
    for (const [,id,cell] of records) assert.equal(art[Number(cell)].id,id,'status cell '+cell);
    assert.equal(art[59].id,'unknown');
    assert.equal(art[60].id,'skill');
    assert.equal(art[61].id,'equipment');
    for(const name of ['flash','heal','ignite','exhaust','smite','ghost','barrier'])
        assert(resource('FrontEnd/'+name+'.png').length > 100);
    for (const file of ['Flow.png','Summoner.png','Crossfire.shader','Fracture.shader'])
        assert(resource('SkillFX/Summoner/'+file).length > 100);
}
console.log('HUD OK: 59 named statuses, 64 original tiles, IDs aligned, all seven spell textures and shaders present.');
