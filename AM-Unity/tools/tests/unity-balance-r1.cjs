'use strict';
// node tools/tests/unity-balance-r1.cjs
// Read-only Windows rules smoke test. No Unity process, local profile or network needed.
const assert = require('node:assert/strict');
const crypto = require('node:crypto');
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

// Apply the same eager byte grouping and Windows solo hooks as OpeningCompile.Prepare87.
// Read byte offsets, hook order and reviewed digests from the checkout, never from a build path.
function prepare() {
    const cs = battleScript('OpeningCompile');
    const initializer = name => cs.match(new RegExp('\\b' + name + '\\s*=\\s*\\{([^}]+)\\}'))[1];
    function check(bytes, name) {
        const digest = crypto.createHash('sha256').update(bytes).digest('hex').toUpperCase();
        assert.equal(digest, cs.match(new RegExp('\\b' + name + '\\s*=\\s*"([A-F0-9]+)"'))[1], name);
    }
    check(core, 'SourceSha');
    assert.equal(core.length, Number(cs.match(/original\.Length\s*!=\s*(\d+)/)[1]));
    const bounds = initializer('Bounds').match(/\d+/g).map(Number);
    assert.equal(bounds.length % 2, 0);
    const groups = bounds.map((at, i) => [at, i % 2 ? ')' : '(']);
    const offsets = initializer('SoloOffsets').match(/\w+/g).map(token =>
        Number(/^\d+$/.test(token) ? token : cs.match(new RegExp('\\b' + token + '\\s*=\\s*(\\d+)'))[1]));
    const hooks = initializer('SoloHooks').replace(/\/\/[^\n]*/g, '').split('\n')
        .map(s => s.trim().replace(/,$/, '')).filter(Boolean).map(s => {
            const expression = s.includes('GetBytes') ? s :
                cs.match(new RegExp('\\b' + s + '\\s*=\\s*([^;]*?GetBytes\\(\\s*"[^"]+"\\))'))[1];
            return expression.match(/GetBytes\(\s*"([^"]+)"\)/)[1];
        });
    assert.equal(hooks.length, offsets.length, 'Solo hook count');
    const solo = offsets.map((at, i) => [at, hooks[i]]);
    function pack(edits, digest) {
        const chunks = [];
        let start = 0;
        for (const [at, text] of [...edits].sort((a,b) => a[0] - b[0])) {
            assert(at >= start && at <= core.length, 'Invalid Core byte offset');
            chunks.push(core.subarray(start, at), Buffer.from(text));
            start = at;
        }
        const bytes = Buffer.concat([...chunks, core.subarray(start)]);
        check(bytes, digest);
        return bytes.toString();
    }
    pack(groups, 'GroupedSha');
    pack(solo, 'PlainSha87');
    return pack([...groups, ...solo], 'GroupedSha87');
}

const trial = battleScript('TrialCore35');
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
let prepared = prepare();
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
for (const name of ['SpringRules125', 'FormationVisual257E', 'EpicCombat258', 'NearlCast258', 'TrialCore35']) {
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

// F01. Target a walkable diagonal. R inherits the ordinary +1 launch tolerance.
for (const distance of [20,25.3,25.3001]) {
    const {p,v,learn,cast} = duel('typhon');
    v.z = distance / Math.SQRT2;
    v.x = Math.sqrt(distance ** 2 - v.z ** 2);
    learn(2);
    cast(2);
    near(p.range, 24.3, 'F01 cast range');
    tick(100);
    near(p.range, 24.3, 'F01 refreshed range');
    assert.equal(p.buffs.typhon2.charges, distance <= 25.3 ? 4 : 10, 'F01 shots');
    assert.equal(v.maxHp-v.hp, distance <= 25.3 ? 1178 : 0, 'F01 5s impacts');
}
{
    const {p,v,learn,cast} = duel('typhon',20, 'magallan');
    v.x = v.z = 20 / Math.SQRT2;
    learn(2); cast(2); tick();
    assert.equal(p.attack188.phase, 'windup');
    const m = battle();
    assert(m.learn(v,1) && m.intent(v.id,{type:'skill',i:1,p:{x:v.x-1,z:v.z}}));
    assert(!m.visible(p.team,v));
    tick(7);
    assert.equal(p.buffs.typhon2.charges, 10, 'F01 loss of vision before launch');
    tick(45);
    assert(v.hp < v.maxHp, 'F01 resume on reveal');
}
{
    const {p,v,learn,cast} = duel('typhon');
    v.x = v.z = 26 / Math.SQRT2;
    learn(2); cast(2); tick(316);
    v.x = v.z = 20 / Math.SQRT2;
    tick();
    assert.equal(p.attack188.phase, 'windup');
    tick(20);
    assert.equal(p.buffs.typhon2, undefined);
    near(p.range,16.5,'F01 expiry');
    assert.equal(v.hp, v.maxHp, 'F01 no extended launch at 16s');
}

// X01. A rear or side miss cannot consume the shared stun lock for the next R.
for (const [x,z,hit] of [[-2,0,false],[2,1.16,false],[2,1,true]]) {
    const {v,learn,cast} = duel('typhon',x);
    v.z = z;
    learn(1); learn(2); cast(1,16,0);
    near(v.stun || 0, hit ? .5 : 0, 'X01 E stun');
    assert.equal(v.maxHp-v.hp, hit ? 296 : 0, 'X01 E damage');
    tick(); cast(2);
    let stunned = false;
    for (let i=0; i<25; i++) { tick(); if (i>10 && v.stun>1e-7) stunned=true; }
    assert.equal(stunned, !hit, 'X01 first R control');
}

// F02. A single hit respects tenacity, interrupts recall and credits the caster.
for (const [items, factor] of [[[],1],[['arena_3111'],.7],[['arena_3111','arena_3091','arena_2517'],.4]]) {
    const {m,p,v,learn,cast} = duel('ascln');
    learn(1);
    v.items = items;
    m.stats(v);
    v.hp = v.maxHp;
    assert(m.intent(v.id,{type:'recall'}) && v.recall);
    cast(1);
    near(v.stun, factor, 'F02 stun');
    near(v.slow, 2*factor, 'F02 slow');
    near(v.maxHp-v.hp, 123, 'F02 damage');
    assert.equal(v.heroImpact170.from,p.id);
    assert.equal(m.events.filter(e=>e.type==='recallCancel' && e.from===v.id).length,1);
}

// F03/F04. Stage health and positions only. The actual pet or shadow must finish
// the scheduled first cannon minion. Two players share 430 XP, with no level-up.
for (const hero of ['kaltsit','wisdel']) {
    seed = 279;
    const shadow = hero === 'wisdel';
    const scrim = [hero,'bagpipe','logos','typhon','saria','hsguma','ines','ceobe','exusiai','haruka'];
    game.ashBeginSolo87({team:'A',hero,map:'sanctuary-forest-185',summons:['flash','heal'],grandSanctuary:true,scrim});
    const m = battle();
    for (const u of m.players) u.bot = false;
    const allies = m.players.filter(u=>u.team==='A'), [owner,ally] = allies;
    assert(m.learn(owner,shadow ? 0 : 1));
    for (let i=0; i<200 && !m.waveNo93; i++) tick();
    const wave = m.units.filter(u=>u.team==='E' && u.kind==='minion' && u.lane==='mid' && u.firstWave93);
    assert.equal(wave.length,4);
    const cannon = wave.find(u=>u.role==='siege');
    assert(cannon);
    const gold = () => allies.reduce((s,u)=>s+u.gold,0);
    const before = gold();
    Object.assign(owner,{x:-3,z:0});
    Object.assign(ally,{x:-6,z:0});
    if (!shadow) Object.assign(m.units.find(u=>u.kaltsitPet201 && u.owner===owner.id),{x:-1,z:0});
    for (const u of wave) Object.assign(u,{x:1,z:0});
    for (const u of wave) if (u!==cannon) m.damage(ally,u,9999,false,true,null,true);
    m.damage(ally,cannon,Math.floor(cannon.hp)-5,false,true,null,true);
    assert(cannon.alive);
    assert(shadow ? m.skill(owner,0,{x:-1,z:0}) : m.skill(owner,1,{x:1,z:0,kaltsitAim201:true}));
    for (let i=0; i<30 && cannon.alive; i++) tick();
    assert(!cannon.alive);
    const hit = m.events.filter(e=>e.type==='hit' && e.to===cannon.id).at(-1);
    assert.match(hit.from, shadow ? /^ew195-shadow/ : /^kaltsit201-pet/);
    for (const u of allies) {
        assert.equal(u.level,1,hero + ' premature level-up');
        assert.equal(u.xp,u===owner || u===ally ? 215 : 0,hero + ' shared XP');
    }
    assert.equal(gold()-before,128,hero + ' wave gold');
    assert.equal(owner.cs,1,hero + ' owner CS');
    assert.equal(ally.cs,3,hero + ' ally CS');
}

// B01/B02. Inspect real stats in successive matches sharing the same catalogue.
// For each mode the two rows pin level 1 and level 18, including AP and haste.
const profiles = {
    theresis: {
        play:[[1180,80,0,34,31,.78,0],[2710,148,0,96.9,56.5,1.171,0]],
        trial:[[1750,146,10,58,46,.86,25],[3535,217.4,10,129.4,76.6,1.319,25]]
    },
    duke234: {
        play:[[1010,83.5,0,24.5,30,.71,0],[2387,148.1,0,78.9,56.35,1.0925,0]],
        trial:[[1800,122,48,52,52,.82,20],[3636,195.1,48,121.7,87.7,1.262,20]]
    }
};
for (const [boss,profile] of Object.entries(profiles)) {
    const duke = boss==='duke234';
    for (const mode of ['play','trial','contract','play']) {
        const trialMode = mode!=='play';
        const opts = {...normal,hero:trialMode?'chen':boss,trial:trialMode,dukeTrial:trialMode && duke,
            unlocked:true,dukeTrialUnlocked:true};
        if (mode==='contract') game.ashBeginContract35({...opts,trialCode35:duke?'CC35-D-000000000000':'CC35-T-000000000000'});
        else game.ashBeginSolo87(opts);
        tick();
        const m = battle(), p = m.players.find(u=>u.hero===boss);
        assert.equal(p.id,trialMode?'rival':'local');
        if (mode==='contract') assert.equal(m.cc35.points,0);
        const stats = ['maxHp','ad','ap','armor','mr','as','haste'];
        const expected = trialMode ? profile.trial : profile.play;
        for (const [i,level] of [1,18].entries()) {
            if (i) { p.level=level; m.stats(p); }
            assert.equal(p.level,level);
            stats.forEach((key,j)=>near(p[key],expected[i][j],[boss,mode,level,key].join(' ')));
        }
    }
}

// B03. Rank step is applied after haste. Each mode keeps its own ready time.
// The 15-second charge and active durations are independent of the new step.
for (const rank of [1,5]) for (const mode of ['frost','laser','armed']) {
    const {m,p,learn,cast} = duel('magallan');
    p.items = ['arena_3003'];
    m.stats(p);
    assert.equal(p.haste,25);
    const r = Math.min(rank,3);
    learn(0,rank); learn(1,rank); learn(2,r);
    const q = .8-.05*(rank-1);
    for (let i=0; i<['frost','laser','armed'].indexOf(mode); i++) {
        cast(0);
        near(p.skillCd[0],q,'B03 switch');
        tick(Math.round(q*20));
    }
    cast(1,2,0);
    const s = p.trioState209;
    assert.equal(s.mode,mode);
    near(p.skillCd[1],2.4-.05*(rank-1),'B03 deployment');
    near(s.rechargeAt-m.t,15,'B03 charge');
    tick(2);
    cast(2);
    const cd = {frost:27,laser:4.8,armed:26}[mode]-.05*(r-1);
    near(p.skillCd[2],cd,'B03 ' + mode);
    if (mode!=='laser') near(s[mode]-m.t,mode==='frost'?15:10,'B03 active duration');
    if (mode==='laser') {
        tick(Math.round(cd*20)-1);
        assert.equal(game.ashOrder({type:'skill',i:2,p:{x:4,z:0}}),'rejected');
        tick();
        cast(2);
    }
}
console.log('UNITY BALANCE R1 PASS: LAN/Unity parity, Windows hooks, F01 F02 F03 F04 B01 B02 B03 X01.');
