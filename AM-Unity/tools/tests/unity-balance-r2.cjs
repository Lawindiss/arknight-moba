'use strict';
// node tools/tests/unity-balance-r2.cjs
// No files are written. Confirm Unity rule bytes, then exercise their LAN twin.
const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const root = path.resolve(__dirname, '../..');
const file = name => path.join(root, name);
const core = file('game/lan-core.cjs');
assert(fs.readFileSync(core).equals(fs.readFileSync(file('unity/Assets/Resources/Match/Core.bytes'))));
const {Match, AutoEquip171} = require(core);
const config = require(file('game/lan-config.json'));
const ids = (...list) => list.map(n => 'arena_' + n);
function match(hero, smite = false) {
    const seat = (id, team, hero) => ({id, team, hero, connected:true, bot:false,
        theresisTrialUnlocked:true, summons:['flash', smite ? 'smite' : 'heal']});
    return new Match(structuredClone(config), [
        seat('owner','A',hero), seat('ally','A','bagpipe'), seat('enemy','E','chen')
    ], {fillAI:false});
}

// N01. Use the player intent and fountain update, including the override path.
for (const custom of [false, true]) {
    const m = match('theresis'), p = m.players[0];
    const plan = ids(3111,3078,3053,6333,3065,3026);
    assert.deepEqual(AutoEquip171.plan(m,p), plan);
    assert.deepEqual(AutoEquip171.plan(m,{...p,bot:true}), []);
    assert.deepEqual(AutoEquip171.plan(m,{...p,customBuildHero171:p.hero,customBuild171:[]}), []);
    if (custom) assert(m.intent(p.id,{type:'customBuild171',items:ids(3047)}));
    p.gold = 7000;
    assert(m.intent(p.id,{type:'autoEquip171',enabled:true}));
    m.tick(.05);
    assert.deepEqual(p.items, custom ? ids(3047) : ids(3111,3078,1037,2021));
    if (!custom) assert.equal(p.gold,392);
}

// N02. Stage only the positions and HP. The killing packet must come from the pet.
for (const hero of ['wisdel','kaltsit']) for (const smite of [false,true]) {
    const m = match(hero,smite), [p,ally] = m.players;
    if (smite) assert(m.purchase(p,'arena_1103'));
    assert(m.learn(p,hero==='wisdel' ? 0 : 1));
    m.t = 7; m.wave = 999; m.tick(.05);
    const u = m.units.find(v => smite ? v.kind==='crab' : v.kind==='camp' && v.camp==='blue');
    assert(u);
    Object.assign(u,{x:1,z:0,alive:true,waiting163:false,home:{x:1,z:0}});
    Object.assign(p,{x:-3,z:0});
    Object.assign(ally,{x:-6,z:0});
    const pet = m.units.find(v => v.kaltsitPet201 && v.owner===p.id);
    if (pet) Object.assign(pet,{x:-1,z:0});
    m.damage(ally,u,Math.floor(u.hp)-5,false,true,null,true);
    assert(u.alive);
    assert(hero==='wisdel' ? m.skill(p,0,{x:-1,z:0}) : m.skill(p,1,{x:1,z:0,kaltsitAim201:true}));
    for (let i=0; i<30 && u.alive; i++) m.tick(.05);
    assert(!u.alive);
    const source = m.events.filter(e => e.type==='hit' && e.to===u.id).at(-1)?.from;
    assert.match(source,hero==='wisdel' ? /^ew195-shadow/ : /^kaltsit201-pet/);
    const pool = u.xp163 * (smite ? 1.25 : 1);
    assert(pool>0);
    assert.deepEqual([p.xp,ally.xp],[pool/2,pool/2]);
}
console.log('R2 N01 and N02 passed');
