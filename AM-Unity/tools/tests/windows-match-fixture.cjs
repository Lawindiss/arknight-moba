'use strict';
// Shared Windows match fixture. Exercise the full bytecode preparation and trial hooks.
// Read-only Windows rules smoke test. No Unity process, local profile or network needed.
const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const read = name => fs.readFileSync(path.resolve(__dirname, '../..', name));
const resource = name => read('unity/Assets/Resources/' + name);
const battleScript = name => read('unity/Assets/Scripts/Battle/' + name + '.cs').toString();
const config = JSON.parse(resource('Match/Config.bytes'));
const core = resource('Match/Core.bytes');
assert(core.equals(read('game/lan-core.cjs')), 'LAN and Unity rule copies differ');
// Unity has its own map data. Check the full hero catalogue, including text and trial profiles.
assert.deepEqual(config.heroes, JSON.parse(read('game/lan-config.json')).heroes);

// The dual-platform client loads the core directly before applying trial hooks.
const trial = battleScript('Trials/TrialCore35');
const unquote = s => s.slice(2, -1).replaceAll('""', '"');
function source(cs) {
    // Match the Windows player constant concatenation at the Q threshold.
    const reward = cs.match(/const string NearlReward258="(\d+)";/);
    if (reward) {
        assert.equal(reward[1], '15');
        cs = cs.replace('" + NearlReward258 + @"', reward[1]);
    }
    return unquote(cs.match(/string Source\s*=\s*(@"(?:[^"]|"")*")\s*;/)[1]);
}
function strings(name) {
    return trial.split(name + '={')[1].split('};')[0].match(/@"(?:[^"]|"")*"/g).map(unquote);
}
const anchors = strings('Anchors'), changes = strings('Changes');
assert.equal(anchors.length, changes.length);
let prepared = core.toString();
anchors.forEach((anchor, i) => {
    assert.equal(prepared.split(anchor).length, 2, 'Trial anchor ' + i);
    prepared = prepared.replace(anchor, () => changes[i]);
});

let seed = 17;
const math = Object.create(Math);
math.random = () => ((seed = (Math.imul(seed, 1664525) + 1013904223) >>> 0) / 4294967296);
const vm = require('node:vm');
const game = vm.createContext({module:{exports:{}}, Math:math});
const load = (text, filename) => vm.runInContext(text, game, {filename});
load(prepared, 'Core.bytes');
for (const file of ['Match/Draft.bytes', 'Match/Studio.bytes', 'LocalMatch.js.txt']) {
    load(resource(file).toString(), file);
}
for (const name of ['Skills/SpringRules125', 'UnitVisuals/FormationVisual257E', 'Skills/EpicCombat258', 'Skills/NearlCast258', 'Trials/TrialCore35', 'PatriotRules']) {
    load(source(battleScript(name)), name + '.cs');
}
game.ashCatalog(config);
const battle = () => vm.runInContext('battle', game);
const normal = {team:'A', map:'prts-duel149h', summons:['flash','ignite']};
const tick = (n=1) => { for (let i=0; i<n; i++) game.ashLocalTick(); };
function near(actual, expected, label) {
    assert(Math.abs(actual - expected) < 1e-7, label + ': ' + actual + ' != ' + expected);
}
function duel(hero, distance=4, rival='chen') {
    seed = 17;
    const seat = (id, team, hero) => ({id,team,hero,name:id,bot:false,summons:normal.summons,connected:true});
    game.ashBeginSolo87({...normal, hero, seats:[seat('local','A',hero), seat('enemy','E',rival)]});
    const m = battle(), [p,v] = m.players;
    m.t = 27;
    tick();
    for (const u of [p,v]) {
        Object.assign(u, {level:18, points:18, items:[], x:u===p ? 0 : distance, z:0});
        m.stats(u);
        u.hp = u.maxHp;
        u.mp = u.maxMp;
    }
    tick();
    m.wave = 999;
    const learn = (i,n=1) => { for (let j=0; j<n; j++) assert(m.learn(p,i), hero + ' learn ' + i); };
    const cast = (i,x=v.x,z=v.z) => assert.equal(game.ashOrder({type:'skill',i,p:{x,z}}), 'ok', hero + ' cast ' + i);
    return {m,p,v,learn,cast};
}

function reseed(n) { seed = n; }
module.exports = {game, battle, normal, tick, near, duel, reseed, resource, config};
