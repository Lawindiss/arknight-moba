'use strict';
// Run against a trusted checkout. Capture a baseline on the team's main branch,
// then compare this checkout with the saved file, without modifying either match.
const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const { isDeepStrictEqual } = require('node:util');
const root = path.resolve(process.argv[3] || path.join(__dirname, '..'));
const cfg = require(path.join(root, 'game/lan-config.json'));
const pc = require(path.join(root, 'tools/tests/windows-match-fixture.cjs'));
const math = Object.create(Math);
let seed;
math.random = () => (seed = (Math.imul(seed, 1664525) + 1013904223) >>> 0) / 4294967296;
const engine = { exports: {} };
new Function('module', 'Math', fs.readFileSync(path.join(root, 'game/lan-core.cjs'), 'utf8'))(engine, math);

function scenarios(h) {
    const rows = [];
    function add(group, entries, slot) {
        for (const [index, entry] of entries.entries()) {
            const i = slot ?? index;
            const max = i < 0 || i === 4 ? 1 : i === 2 ? 3 : 5;
            for (let rank = 1; rank <= max; rank++) rows.push({ group, i, rank, key: entry.key ?? entry.id });
        }
    }
    add('main', h.skills);
    add('talent', h.talents, -1);
    for (const [form, data] of Object.entries(h.forms1512 ?? {})) add(form, data.skills);
    if (h.extraSkill202) add('extra202', [h.extraSkill202], 3);
    add('extra', h.extraSkills ?? [], 4);
    return rows;
}

function prepare(id, { rank, i, group }) {
    seed = 79527;
    if (id === 'patriot') {
        const { m, p, v: u, learn } = pc.duel(id);
        if (i >= 0) learn(i, rank);
        return { m, p, u };
    }
    const seats = [
        ['local', 'A', id],
        ['ally', 'A', id === 'haruka' ? 'bagpipe' : 'haruka'],
        ['enemy', 'E', id === 'chen' ? 'bagpipe' : 'chen'],
    ].map(([key, team, hero]) => ({
        id: key,
        team,
        hero,
        theresisTrialUnlocked: true,
        dukeTrialUnlocked: true,
        summons: ['flash', 'heal'],
    }));
    const heroes = { ...cfg.heroes, [id]: structuredClone(cfg.heroes[id]) };
    if (id === 'amiya') heroes[id].previewOnly = false;
    const m = new engine.exports.Match({ ...cfg, heroes, balanceP0: true }, seats, { fillAI: false });
    const [p, a, u] = m.players;
    m.t = 30;
    m.wave = 9999;
    for (const v of [p, a, u]) {
        Object.assign(v, { level: 18, skillLv: [5, 5, 3], passiveLv: 3, x: 0, z: 0, face: 1 });
        m.stats(v);
        v.hp = v.maxHp;
        v.mp = v.maxMp;
    }
    a.z = 3;
    a.hp *= 0.53;
    u.x = 3;
    u.hp *= 0.84;
    p.hp *= 0.79;
    if (i >= 0 && i < 3) p.skillLv[i] = rank;
    if (i === 3) p.level = 1 + 4 * (rank - 1);
    if (id === 'amiya') p.amiya1512.form = ['medic', 'guard'].includes(group) ? group : 'caster';
    if (id === 'chen' && i === 2) p.chen152.stacks = heroes.chen.mechanics152.passive.max;
    m.stats(p);
    if (id === 'wisdel' && i === 2) {
        m.tick(0.05);
        p.ew195.reserveQuarters = 8;
    }
    if (id === 'ines' && i === 2) m.placeSentry149(p, u);
    if (id === 'kaltsit') m.kaltsitSpawn201(p);
    if (id === 'ray' && i === 1) {
        assert(m.skill(p, 0, u));
        m.tick(0.05);
        m.tick(0.05);
    }
    if (id === 'duke234' && i === 2) u.hp = u.maxHp * 0.2;
    return { m, p, a, u };
}

function probe(id, scenario) {
    const { m, p, a, u } = prepare(id, scenario);
    const { i } = scenario;
    const target = i === 2 && ['skadi', 'lee'].includes(id) ? a : u;
    const point = { x: target.x, z: target.z, target: target.id };
    const time = m.t;
    const calls = [];
    m.events.length = 0;
    for (const name of ['damage', 'heal', 'control23', 'addShieldP0', 'consumeAmmo149m', 'chenStacks152']) {
        const original = m[name];
        if (!original) continue;
        m[name] = function (...args) {
            if (args[0] === p || args[1] === p || args[0] === a || args[0] === u)
                calls.push([m.t - time, name, ...args.slice(0, 6).map(x => (x && typeof x === 'object' ? x.id : x))]);
            return original.apply(this, args);
        };
    }
    function state() {
        return [
            p.hp,
            p.mp,
            p.ad,
            p.ap,
            p.as,
            p.range,
            p.x,
            p.z,
            p.shield,
            p.skillCd.slice(),
            u.hp,
            u.slow,
            u.slowPct23,
            u.stun,
            a?.hp,
            p.chen152?.stacks,
            p.north?.charges,
            p.duo149y?.ammo,
            p.zlQCharges,
            Object.keys(p.buffs).sort(),
        ];
    }
    const start = state();
    const ok =
        i < 0 ||
        (i === 4
            ? m.deployDrone1512(p)
            : id === 'talulah' && i === 3
              ? m.intent(p.id, { type: 'talulahExtra', target: a.id })
              : id === 'patriot'
                ? pc.game.ashOrder({ type: 'skill', i, p: point }) === 'ok'
                : m.skill(p, i, point));
    assert.ok(ok, 'cast rejected');
    const cast = state();
    for (let t = 0; t < 34; t++) {
        if (t === 17) {
            if (p.alive && u.alive) {
                p.cd = 0;
                m.attack(p, u);
            }
            if (a?.alive && u.alive) m.damage(u, a, 36, false, false, null);
            if (p.alive && u.alive) m.damage(u, p, 42, false, false, null);
        }
        m.tick(0.05);
    }
    // Legacy skillPulse carries index only. Compare ordered pulse indices here.
    // The newer final marker is checked independently with altered strike counts.
    const events = m.events
        .filter(e => e.from === p.id || e.to === p.id || e.hero === id)
        .map(e => [
            e.type,
            e.action,
            e.slot,
            e.tick,
            e.type === 'skillPulse' ? e.index : e.final,
            e.n,
            e.to,
            e.x,
            e.z,
        ]);
    const summons = m.units.filter(v => v.owner === p.id).map(v => [v.kind, v.x, v.z, v.hp]);
    return JSON.parse(
        JSON.stringify({ start, cast, calls, events, summons, end: state() }, (k, v) => {
            if (typeof v === 'number') assert(Number.isFinite(v), 'nonfinite ' + k);
            return v;
        })
    );
}

const arg = process.argv[2];
const expected = arg && arg !== '--record' ? JSON.parse(fs.readFileSync(arg, 'utf8')) : null;
const results = {},
    errors = [];
for (const [id, h] of Object.entries(cfg.heroes)) {
    if (process.argv[4] && !process.argv[4].split(',').includes(id)) continue;
    for (const scenario of scenarios(h)) {
        const key = [id, scenario.group, scenario.key, scenario.rank].join('/');
        try {
            assert(!Object.hasOwn(results, key), 'duplicate key');
            const actual = (results[key] = probe(id, scenario));
            if (expected && !isDeepStrictEqual(expected[key], actual)) {
                const diff = Object.keys(actual).filter(k => !isDeepStrictEqual(expected[key]?.[k], actual[k]));
                errors.push([key, diff]);
            }
        } catch (e) {
            errors.push([key, e.stack.split('\n').slice(0, 4).join(' ')]);
            break;
        }
    }
}
if (expected && !process.argv[4])
    for (const key of Object.keys(expected)) if (!results[key]) errors.push([key, 'missing']);
console.error(
    JSON.stringify({ cases: Object.keys(results).length, failures: errors.length, examples: errors.slice(0, 16) })
);
if (arg === '--record') process.stdout.write(JSON.stringify(results));
if (errors.length) process.exitCode = 1;
