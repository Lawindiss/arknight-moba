'use strict';
const test = require('node:test');
const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const vm = require('node:vm');
const { dataset, engine, toolkit } = require('../ash-balance/build.cjs');
const root = path.resolve(__dirname, '../..');
const text = (name) => fs.readFileSync(path.join(root, name), 'utf8');
const source = (name) => text('tools/ash-balance/' + name);
const scripts = 'unity/Assets/Scripts/Battle/';
const session = '0123456789abcdef0123456789abcdef';
const data = dataset(root),
    kit = toolkit(root);
const models = new Map(
    Object.keys(data.heroes).map((k) => [k, kit.create(data.definitions[k], data.heroes[k], kit.compileOperator)])
);
const options = {
    team: 'A',
    map: 'prts-duel149h',
    training: true,
    summons: ['flash', 'ignite'],
    unlocked: true,
    dukeUnlocked: true,
};

// Reproduce the Windows editor script order, without player-only contract
// hooks or Windows-only gameplay patches. Native Unity still needs a play test.
function editor() {
    let seed = 17;
    const math = Object.create(Math);
    math.random = () => (seed = (Math.imul(seed, 1664525) + 1013904223) >>> 0) / 4294967296;
    const g = vm.createContext({ module: { exports: {} }, Math: math });
    const load = (code) => vm.runInContext(code, g);
    for (const f of ['Match/Core.bytes', 'Match/Draft.bytes', 'Match/Studio.bytes', 'LocalMatch.js.txt'])
        load(text('unity/Assets/Resources/' + f));
    for (const name of ['Skills/SpringRules', 'PatriotRules']) {
        const quoted = text(scripts + name + '.cs').match(/string Source\s*=\s*(@"(?:[^"]|"")*")\s*;/)[1];
        load(quoted.slice(2, -1).replaceAll('""', '"'));
    }
    const config = JSON.parse(text('unity/Assets/Resources/Match/Config.bytes'));
    g.ashCatalog(config);
    load('(function(){\n' + engine(root) + source('bridge.js') + '\n})();');
    const begin = (hero, override = {}) => {
        g.ashBeginSolo87({ ...options, hero, ...override });
        return load('battle');
    };
    const open = (hero, definition = data.definitions[hero]) => JSON.parse(g.ashBalanceOpen({ session, definition }));
    const apply = (state, edits, overrides = {}) =>
        JSON.parse(
            g.ashBalanceApply({
                schema: kit.schema,
                session,
                id: 'request-1',
                owner: state.owner,
                revision: state.revision,
                sequence: state.sequence,
                issued: Date.now(),
                edits,
                ...overrides,
            })
        );
    return { g, config, begin, open, apply };
}
function edit(f, value) {
    return { ref: f.ref, path: f.path, before: f.before, value };
}
const count = models.get('chen').fields.get('chenAbsoluteSlash:modules.sequence.tickCount');

test('Whole roster compiles, all live fields have labels, each hero opens, applies and restores inside one training match', () => {
    const { begin, open, apply, g, config } = editor();
    const before = JSON.stringify(config.heroes);
    for (const [owner, model] of models) {
        const live = Array.from(model.fields.values()).filter((f) => f.live);
        assert.ok(live.length, owner);
        for (const f of live) assert.ok(data.labels[f.name], owner + ' ' + f.path);
        for (const r of model.rows.filter((x) => x.group !== 'shared'))
            assert.ok(kit.projected(config.heroes[owner], r.id));
        const m = begin(owner),
            original = m.c.heroes[owner];
        const state = open(owner);
        assert.equal(state.revision, model.revision);
        assert.equal(state.view.id, owner);
        const field = live.find((f) => f.name === 'manaCost') || live[0];
        const changed = apply(state, [edit(field, field.before + 1)]);
        assert.equal(changed.error, '', owner);
        assert.equal(changed.sequence, 1);
        assert.notEqual(JSON.stringify(m.c.heroes[owner]), JSON.stringify(original), owner);
        const reset = apply(changed, []);
        assert.equal(reset.error, '', owner);
        assert.equal(reset.sequence, 2);
        assert.equal(m.c.heroes[owner], original);
        g.ashBalanceClose();
    }
    assert.equal(JSON.stringify(config.heroes), before);
    assert.equal(models.get('chen').rows.filter((r) => r.group !== 'shared').length, 4);
    assert.equal(data.roster.zuole.skills[2], '七连斩');
    for (const model of models.values()) {
        assert.ok([...model.fields.values()].every((f) => !['version', 'i', '__exu51'].includes(f.name)));
    }
});

test('Every enabled scalar changes a number in the training roster, not only a string', () => {
    const { begin, open, apply, g } = editor();
    function numericValues(obj) {
        const out = [];
        function walk(x) {
            if (typeof x === 'number') out.push(x);
            else if (x && typeof x === 'object') {
                for (const k of Object.keys(x).sort()) walk(x[k]);
            }
        }
        walk(obj);
        return JSON.stringify(out);
    }
    let checked = 0;
    for (const [owner, model] of models) {
        const m = begin(owner);
        const baseline = numericValues(m.c.heroes[owner]);
        let state = open(owner);
        for (const f of model.fields.values()) {
            if (!f.live) continue;
            const delta = f.integer ? 1 : 0.01;
            const trials = [delta, -delta].map((n) => f.before + n).filter((n) => n >= f.min && n <= f.max);
            let result;
            for (const n of trials) {
                result = apply(state, [edit(f, n)]);
                if (!result.error) break;
            }
            assert.ok(result && !result.error, owner + ' ' + f.k + ' ' + result?.error);
            assert.notEqual(numericValues(m.c.heroes[owner]), baseline, owner + ' ' + f.k);
            state = result;
            checked++;
        }
        g.ashBalanceClose();
        assert.equal(numericValues(m.c.heroes[owner]), baseline);
    }
    assert.equal(checked, data.stats.live);
});
test('Chen changes 10 → 6 → 10 hits with one final strike, restores descriptions and keeps the session alive', () => {
    const { g, begin, open, apply } = editor();
    const m = begin('chen'),
        p = m.players.find((u) => u.id === 'local'),
        u = m.players.find((u) => u.team !== p.team);
    let state = open('chen');
    m.t = 60;
    m.wave = 9999;
    m.ai = () => {};
    m.tick(0.05);
    for (const actor of [p, u]) {
        Object.assign(actor, { level: 18, skillLv: [5, 5, 3], target: null, dest: null, goal: null, path: null });
        m.stats(actor);
    }
    const cast = (n) => {
        Object.assign(p, { x: 0, z: 0, mp: p.maxMp, skillCd: [0, 0, 0], stun: 0 });
        Object.assign(u, { x: 3, z: 0, hp: 99999, maxHp: 99999 });
        p.chen152.stacks = m.c.heroes.chen.mechanics152.passive.max;
        const cut = m.eventSeq;
        assert.ok(m.skill(p, 2, u));
        assert.ok(apply(state, [edit(count, 4)]).error);
        for (let j = 0; j < 33; j++) m.tick(0.05);
        const hits = m.events.filter(
            (e) => e.id > cut && e.type === 'chen152' && e.action === 'slash' && e.from === p.id
        );
        assert.equal(hits.length, n);
        assert.equal(hits.filter((e) => e.final).length, 1);
        assert.ok(u.hp < u.maxHp, 'strikes land on target');
        assert.equal(hits.at(-1).final, true);
        assert.ok(state.view.skillDescriptions[2].includes(n + '次斩击'));
    };
    cast(10);
    const previous = [p.mp, p.hp, p.skillCd[2], m.t];
    state = apply(state, [edit(count, 6)]);
    assert.equal(state.error, '');
    assert.deepEqual(previous, [p.mp, p.hp, p.skillCd[2], m.t]);
    cast(6);
    state = apply(state, []);
    assert.equal(state.error, '');
    cast(10);
    assert.equal(vm.runInContext('battle', g), m);
    g.ashBalanceClose();
});
test('A single transaction updates mana, cooldown, damage, aim and a referenced passive without editing settings', () => {
    const { begin, open, apply, g, config } = editor(),
        m = begin('chen'),
        state = open('chen');
    const fields = models.get('chen').fields;
    const q = (path) => fields.get('chenScabbardStrike:modules.' + path);
    const change = apply(state, [
        edit(q('cost.manaCost'), 0),
        edit(q('timing.cooldowns.0'), 0),
        edit(q('damage.baseDamage.0'), 91),
        edit(q('targeting.castRange'), 11),
        edit(fields.get('@shared:shared.mechanics152.passive.stacksPerHit'), 3),
    ]);
    assert.equal(change.error, '');
    assert.equal(change.view.aim[0].range, 11);
    assert.equal(change.view.aim[0].mana, 0);
    assert.match(change.view.skillDescriptions[0], /91\/100\/130/);
    const p = m.players.find((u) => u.id === 'local'),
        u = m.players.find((u) => u.team !== p.team);
    // The opening tick spawns both heroes at their fountains.
    m.t = 60;
    m.wave = 9999;
    m.ai = () => {};
    m.tick(0.05);
    Object.assign(p, { x: 0, z: 0, skillLv: [1, 0, 0], mp: 0, skillCd: [0, 0, 0] });
    Object.assign(u, { x: 3, z: 0, hp: 9000, maxHp: 9000 });
    const calls = [],
        hit = m.damage;
    m.damage = function (a, b, n, ...args) {
        if (a === p && b === u) calls.push(n);
        return hit.call(this, a, b, n, ...args);
    };
    assert.ok(m.skill(p, 0, u));
    assert.equal(p.skillCd[0], 0);
    assert.equal(p.mp, 0);
    for (let i = 0; i < 4; i++) m.tick(0.05);
    assert.equal(calls[0], 91 + p.ad * 0.85);
    assert.equal(p.chen152.stacks, 3);
    assert.equal(config.heroes.chen.skills[0].mana, 40);
    g.ashBalanceClose();
    assert.equal(m.c.heroes.chen.skills[0].mana, 40);
    assert.equal(m.c.heroes.chen.mechanics152.passive.stacksPerHit, 1);
});
test('Reject stale, out-of-bounds, duplicate, preview-only and unknown values as a unit', () => {
    const { begin, open, apply, g } = editor(),
        m = begin('chen');
    const stale = structuredClone(data.definitions.chen);
    stale.skills[0].modules.cost.manaCost++;
    assert.throws(() => open('chen', stale), /版本/);
    const state = open('chen'),
        baseline = m.c.heroes.chen,
        one = edit(count, 4);
    const preview = Array.from(models.get('chen').fields.values()).find((f) => !f.live);
    for (const invalid of [
        [one, one],
        [edit(count, 200)],
        [edit(count, 12)],
        [edit(count, 1.5)],
        [edit(count, NaN)],
        [edit(count, '2')],
        [edit(count, 0)],
        [{ ...one, before: 6 }],
        [{ ...one, ref: '__proto__' }],
        [one, { ...one, path: 'constructor.prototype.owned' }],
        [one, edit(preview, preview.before + 1)],
    ]) {
        const result = apply(state, invalid);
        assert.ok(result.error);
        assert.equal(result.sequence, 0);
        assert.equal(m.c.heroes.chen, baseline);
    }
    for (const extra of [
        { owner: 'zuole' },
        { revision: 'old' },
        { session: 'old' },
        { issued: Date.now() - 15000 },
        { schema: 'wrong' },
    ])
        assert.ok(apply(state, [one], extra).error);
    const valid = {
        session,
        schema: kit.schema,
        owner: 'chen',
        revision: state.revision,
        id: 'fresh',
        issued: Date.now(),
        sequence: state.sequence,
        edits: [one],
    };
    assert.equal(JSON.parse(g.ashBalanceReceive({ json: JSON.stringify(valid) })).sequence, 1);
    assert.ok(JSON.parse(g.ashBalanceReceive({ json: '{' })).error);
    assert.equal(m.c.heroes.chen.mechanics152.r.hits, 4);
    assert.ok(apply(state, []).error);
    assert.equal(m.c.heroes.chen.mechanics152.r.hits, 4);
    const fresh = begin('chen');
    assert.throws(() => apply(state, []));
    g.ashBalanceClose();
    assert.equal(fresh.c.heroes.chen.mechanics152.r.hits, 10);
});
test('Normal match, room timing, trial, remote human, ended battle and replay gates never accept edits', () => {
    const { g, begin, open, apply } = editor();
    begin('chen', { training: false });
    assert.throws(() => open('chen'));
    g.ashBeginRoom({ ...options, hero: 'chen' });
    assert.throws(() => open('chen'));
    begin('chen', { trial: true, training: false });
    assert.throws(() => open('chen'));
    begin('chen', {
        seats: [
            { team: 'A', id: 'local', hero: 'chen' },
            { team: 'E', id: 'guest', hero: 'eyja' },
        ],
    });
    assert.throws(() => open('chen'));
    const m = begin('chen'),
        state = open('chen');
    m.result = { winner: 'A' };
    assert.throws(() => apply(state, [edit(count, 6)]));
    const csharp = text(scripts + 'Training/TrainingBalance.cs');
    assert.match(csharp, /^#if UNITY_EDITOR_WIN/);
    assert.match(csharp, /room != null \|\| nativeRoom != null \|\| connected \|\| playingReplay != null/);
    assert.ok(!csharp.includes('UnityWebRequest'));
});
test('Offline versioned drafts round trip across operators and reject stale IDs, fields and the legacy review schema', () => {
    const field = Array.from(models.get('zuole').fields.values()).find(
        (f) => f.name === 'tickCount' && f.path.includes('sequence')
    );
    const patch = kit.pack(
        models,
        new Map([
            ['chen', new Map([[count.k, edit(count, 6)]])],
            ['zuole', new Map([[field.k, edit(field, 4)]])],
        ])
    );
    const json = JSON.parse(JSON.stringify(patch)),
        drafts = kit.unpack(models, json);
    assert.equal(drafts.get('chen').get(count.k).value, 6);
    assert.equal(drafts.get('zuole').get(field.k).value, 4);
    assert.equal(JSON.stringify(kit.pack(models, drafts)), JSON.stringify(json));
    assert.throws(() => kit.unpack(models, { reviewOnly: true, apply: false }));
    for (const mutate of [
        (p) => (p.operators[1].edits[0].ref = 'missing'),
        (p) => (p.operators[0].revision = 'old'),
        (p) => (p.operators[1].edits[0].value = null),
        (p) => p.operators.push(p.operators[0]),
    ]) {
        const bad = structuredClone(json);
        mutate(bad);
        assert.throws(() => kit.unpack(models, bad));
    }
});
