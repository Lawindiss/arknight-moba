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

// Follow EmbeddedMatch initialization for both Windows targets. Contracts are
// disabled during single-player training. Native Unity still needs a play test.
function editor(player = false) {
    let seed = 17;
    const math = Object.create(Math);
    math.random = () => (seed = (Math.imul(seed, 1664525) + 1013904223) >>> 0) / 4294967296;
    // The shared Windows fixture includes the exact TrialCore35 hooks, scene
    // patches and player-only rules, even though solo sessions disable trials.
    const windows = player ? require('./windows-match-fixture.cjs') : null;
    const g = windows?.game ?? vm.createContext({ module: { exports: {} }, Math: math });
    const load = (code) => vm.runInContext(code, g);
    const config = windows?.config ?? JSON.parse(text('unity/Assets/Resources/Match/Config.bytes'));
    if (!windows) {
        for (const f of ['Match/Core.bytes', 'Match/Draft.bytes', 'Match/Studio.bytes', 'LocalMatch.js.txt'])
            load(text('unity/Assets/Resources/' + f));
        for (const name of ['Skills/SpringRules', 'PatriotRules']) {
            const quoted = text(scripts + name + '.cs').match(/string Source\s*=\s*(@"(?:[^"]|"")*")\s*;/)[1];
            load(quoted.slice(2, -1).replaceAll('""', '"'));
        }
        g.ashCatalog(config);
    }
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
                trainingRevision: state.trainingRevision,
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
        for (const r of model.rows.filter((x) => !['shared', 'base'].includes(x.group)))
            assert.ok(kit.projected(config.heroes[owner], r.id));
        const m = begin(owner),
            original = m.c.heroes[owner];
        const state = open(owner);
        assert.equal(state.revision, model.revision);
        assert.equal(state.trainingRevision, model.trainingRevision);
        assert.equal(state.view.id, owner);
        for (const row of model.rows.filter(r => !['shared', 'base'].includes(r.group))) {
            assert.equal(state.view.textById[row.id], kit.projected(original, row.id).desc, row.id);
            assert.equal(new Set(row.fields.map(f => f.k)).size, row.fields.length, row.id);
        }
        const field = live.find((f) => f.name === 'manaCost') || stat(owner, 'hp');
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
    assert.equal(models.get('chen').rows.filter((r) => !['shared', 'base'].includes(r.group)).length, 4);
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
                for (const k of Object.keys(x).sort()) {
                    if (k !== 'modeOverrides' && k !== 'textBindings') walk(x[k]);
                }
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
        assert.ok(state.view.skillDescriptions[2].includes('连续斩击' + n + '次'));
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
        { trainingRevision: 'old-base' },
        { trainingRevision: undefined },
        { trainingRevision: null },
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
        trainingRevision: state.trainingRevision,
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

// AimRevision reaches the Unity owner even for heroes outside the draft list.
// The same real skill cast must agree with the dimensions in the HUD.
test('Ulpian Q changes actual damage, reach and contact independently from marking and restores all of them', () => {
    const { g, begin, open, apply } = editor();
    const m = begin('ulpian');
    const p = m.players.find(u => u.id === 'local'), foe = m.players.find(u => u.team !== p.team);
    const model = models.get('ulpian');
    const field = (path, value) => edit(model.fields.get('ulpianAnchorThrow:modules.' + path), value);
    const revision = () => JSON.parse(g.ashStep(0)).units.find(u => u.id === 'local').AimRevision;
    const profile = () => JSON.parse(g.ashSkillProfile('ulpian')).skills[0];
    m.t = 60;
    m.wave = 9999;
    for (const u of m.players) {
        Object.assign(u, { x: 0, z: 0, level: 18, skillLv: [1,1,1], skillCd: [0,0,0] });
        m.stats(u);
        u.hp = u.maxHp;
    }
    function cast(x, z) {
        p.mp = p.maxMp;
        p.skillCd[0] = 0;
        Object.assign(foe, { x, z, hp: foe.maxHp });
        delete foe.buffs.mark;
        assert.ok(m.skill(p, 0, { x: 24, z: 0 }));
        m.t += 1;
        return { damage: foe.maxHp - foe.hp, marked: !!foe.buffs.mark };
    }
    const initial = open('ulpian'), before = revision(), start = profile();
    const direct = cast(5, 0);
    assert.ok(direct.damage > 0 && direct.marked);
    assert.deepEqual(cast(5, 3), { damage: 0, marked: false });
    assert.equal(cast(23, 0).damage, 0);
    const stale = apply(initial, [field('damage.baseDamage', 123)]);
    assert.match(stale.error, /仅供试算/);
    assert.equal(revision(), before);
    const edits = [field('targeting.castRange', 24), field('targeting.width', 6),
        field('special.lineBase', 200), field('special.lineAdRatio', 2)];
    const applied = apply(initial, edits);
    assert.equal(applied.error, '');
    assert.notEqual(revision(), before);
    assert.equal(profile().width, 6);
    assert.equal(applied.view.lineAllowance, data.lineAllowance);
    assert.equal(applied.view.aim[0].width + 2 * applied.view.lineAllowance, 7.8);
    assert.equal(applied.view.markDistance * 2, 5.4);
    assert.equal(profile().range, 24);
    assert.equal(applied.view.textById.ulpianAnchorThrow, profile().desc);
    assert.match(profile().desc, /最远24单位.*宽7\.8.*200（\+200\/224\/248\/272\/296%攻击力/);
    const side = cast(5, 3);
    assert.ok(side.damage > direct.damage);
    assert.equal(side.marked, false);
    assert.equal(cast(23, 0).damage, side.damage);
    const marked = apply(applied, [...edits, field('special.markDistance', 3.5)]);
    assert.equal(marked.error, '');
    assert.deepEqual(cast(5, 3), { damage: side.damage, marked: true });
    const restored = apply(marked, []);
    assert.equal(restored.error, '');
    assert.equal(revision(), before);
    assert.deepEqual(profile(), start);
    assert.deepEqual(cast(5, 0), direct);
    assert.equal(cast(5, 3).damage, 0);
    g.ashBalanceClose();
});

test('Forms, companion orders, mode-specific and linked fields use the active source and one edit key', () => {
    const { g, begin, open, apply } = editor();
    function change(owner, row, ref, path, value) {
        const model = models.get(owner);
        const r = model.rows.find(item => item.id === row);
        const f = model.fields.get(ref + ':' + path);
        assert.ok(f?.live && r.fields.includes(f), row + ' ' + path);
        const m = begin(owner);
        const initial = open(owner);
        const revision = () => JSON.parse(g.ashStep(0)).units.find(u => u.id === 'local').AimRevision;
        const before = revision();
        const applied = apply(initial, [edit(f, value)]);
        assert.equal(applied.error, '');
        assert.notEqual(revision(), before);
        const hero = JSON.parse(g.ashSkillProfile(owner));
        assert.equal(applied.view.textById[row], kit.projected(hero, row).desc);
        assert.equal(applied.edits.length, 1);
        const result = structuredClone(m.c.heroes[owner]);
        assert.equal(apply(applied, []).error, '');
        assert.equal(revision(), before);
        g.ashBalanceClose();
        return result;
    }
    const k = change('kaltsit', 'kaltsitTactics', 'kaltsitFortify', 'modules.targeting.castRange', 17);
    assert.deepEqual([k.skills[0].range, k.skills[1].range, k.mechanics201.pet.deployRange], [17,17,17]);
    const a = change('amiya', 'amiyaGuardShadow', 'amiyaGuardShadow', 'modules.targeting.width', 4.5);
    assert.equal(a.mechanics1512.e.guard.width, 4.5);
    assert.equal(change('amiya', 'amiyaGuardNight', '@shared', 'shared.mechanics1512.qCd.0', 6).mechanics1512.qCd[0], 6);
    assert.equal(change('surtr', 'surtrMoltenShadow', '@shared', 'shared.molten171.e.base.0', 222).molten171.e.base[0], 222);
    assert.equal(change('dionysus', 'dionysusEcho', '@shared', 'shared.modeOverrides.unity.skills.0.range', 21).skills[0].range, 21);
    const w = change('cqbw', 'cqbwClusterBomb', 'cqbwClusterBomb', 'mechanism.values.angles.0', -12);
    assert.equal(w.mechanics1514.r.angles[0], -12);
    const t = change('talulah', 'talulahEscort', 'talulahEscort', 'modules.targeting.castRange', 18);
    assert.equal(t.extraSkill202.range, 18);
});

test('Training accepts only the effective geometry controls, keeping legacy aliases in offline drafts', () => {
    for (const [owner, ref, path] of [
        ['eyja', 'eyjaLava', 'aoe'], ['ascln', 'asclnShadowStep', 'width'],
        ['mon3tr', 'mon3trOverload', 'radius'], ['exusiai', 'exusiaiSkySweep', 'castRange'],
        ['nearl2', 'nearl2Landing', 'radius'], ['ray', 'rayAwareness', 'radius'],
        ['magallan', 'magallanDrone', 'radius'], ['lee', 'leeCharm', 'radius'],
    ]) {
        const model = models.get(owner);
        const field = model.fields.get(ref + ':modules.targeting.' + path);
        assert.equal(field.live, false, ref);
        const edits = [edit(field, field.before + 1)];
        assert.doesNotThrow(() => model.preview(edits));
        assert.throws(() => model.preview(edits, true), /仅供试算/);
    }
});

test('Training checks paired bounds after the entire edit set and rejects invalid requests without changing the match', () => {
    const { g, begin, open, apply } = editor();
    for (const [owner, ref, lo, hi, limit] of [
        ['saria', 'sariaCalcification', 'modules.targeting.minRange', 'modules.targeting.castRange', 18],
        ['patriot', 'patriotCommand', 'modules.special.spear.minRange', 'modules.special.spear.maxRange', 48],
        ['viviana', 'vivianaShadowLight', 'mechanism.values.minimumRadius', 'modules.targeting.radius', 7],
    ]) {
        const match = begin(owner);
        const state = open(owner), model = models.get(owner);
        const before = match.c.heroes[owner];
        const lower = edit(model.fields.get(ref + ':' + lo), limit + 1);
        const upper = edit(model.fields.get(ref + ':' + hi), limit + 1);
        assert.doesNotThrow(() => model.preview([lower])); // Offline drafts stay portable.
        assert.throws(() => model.preview([lower], true), /不能大于/);
        const invalid = apply(state, [lower]);
        assert.match(invalid.error, /不能大于/);
        assert.equal(match.c.heroes[owner], before);
        assert.deepEqual(invalid.edits, []);
        const valid = apply(invalid, [lower, upper]);
        assert.equal(valid.error, '');
        assert.equal(valid.edits.length, 2);
        const restored = apply(valid, []);
        assert.equal(restored.error, '');
        assert.equal(match.c.heroes[owner], before);
        g.ashBalanceClose();
    }
});

function stat(owner, key) {
    const row = models.get(owner).rows.find(r => r.group === 'base');
    const f = row.fields.find(f => f.attribute.key === key);
    assert.ok(f?.live, owner + ' ' + key);
    return f;
}
function statEdits(owner, values) {
    return Object.entries(values).map(([key, value]) => edit(stat(owner, key), value));
}
test('Every applicable stat is editable at the actual solo source, including Unity overrides', () => {
    const { begin, open, apply, g } = editor();
    let checked = 0;
    for (const [owner, model] of models) {
        const row = model.rows.find(r => r.group === 'base');
        const def = data.definitions[owner];
        assert.equal(row.fields.length, new Set(row.fields.map(f => f.k)).size);
        assert.ok(!row.fields.some(f => f.attribute.key === 'level'));
        for (const k of Object.keys(kit.compileOperator.baseLimits)) {
            const applies = !(def.resourceKind === 'none' && k.startsWith('mp')) &&
                !(def.resourceKind === 'blood' && k === 'mpRegen');
            assert.equal(row.fields.some(f => f.attribute.key === k), applies, owner + ' ' + k);
            if (!applies) continue;
            const f = stat(owner, k);
            const override = def.shared.modeOverrides?.unity?.base;
            if (override && Object.hasOwn(override, k)) {
                assert.equal(f, model.fields.get('@shared:shared.modeOverrides.unity.base.' + k));
                assert.ok(!model.fields.has('@base:base.' + k));
            }
            assert.equal(f.before, override?.[k] ?? def.base[k]);
        }
        const m = begin(owner);
        const player = m.players.find(u => u.id === 'local');
        Object.assign(player, { level: 18, items: [], skillLv: [1, 1, 1] });
        m.stats(player);
        const initial = open(owner);
        let state = initial;
        for (const f of row.fields) {
            const key = f.attribute.key;
            assert.equal(f, model.fields.get(f.k));
            checked++;
            if (!Object.hasOwn(kit.compileOperator.baseLimits, key) || key === 'mpRegen') continue;
            const name = key.replace(/Per$/, '').replace(/^hp$/, 'maxHp').replace(/^mp$/, 'maxMp');
            const delta = f.before + 0.01 <= f.max ? 0.01 : -0.01;
            state = apply(state, [edit(f, f.before + delta)]);
            assert.equal(state.error, '', owner + ' ' + f.k);
            assert.equal(state.attributes[name], player[name]);
            assert.ok((player[name] - initial.attributes[name]) * delta > 0, owner + ' ' + f.k);
        }
        const reset = apply(state, []);
        assert.equal(reset.error, '', owner);
        for (const k of ['maxHp', 'maxMp', 'ad', 'ap', 'armor', 'mr', 'as', 'speed', 'haste', 'range'])
            assert.equal(reset.attributes[k], initial.attributes[k], owner + ' ' + k);
        g.ashBalanceClose();
    }
    assert.equal(checked, data.stats.attributes);
});
test('Apply, replace with skill-only, reset and close keep absolute HP/MP, clipping only at the new cap', () => {
    const { begin, open, apply, g, config } = editor();
    const m = begin('chen'), p = m.players.find(u => u.id === 'local');
    const defaults = m.c.heroes.chen;
    const initial = open('chen'), before = { ...initial.attributes };
    p.hp = 500;
    p.mp = 175;
    p.skillCd[0] = 7;
    const equipment = p.items, cooldowns = p.skillCd, buffs = p.buffs;
    const values = () => [p.hp, p.maxHp, p.mp, p.maxMp];
    const up = statEdits('chen', { hp: 2000, mp: 600, range: 12, ad: 113, ap: 20 });
    let state = apply(initial, up);
    assert.equal(state.error, '');
    assert.deepEqual(values(), [500, 2000, 175, 600]);
    assert.deepEqual([p.range, p.ad, p.ap], [12, 113, 20]);
    assert.equal(p.items, equipment);
    assert.equal(p.skillCd, cooldowns);
    assert.equal(p.skillCd[0], 7);
    assert.equal(p.buffs, buffs);
    assert.equal(config.heroes.chen.base.hp, before.maxHp);
    p.hp = 1820;
    p.mp = 540;
    state = apply(state, [edit(count, 6)]);
    assert.equal(state.error, '');
    assert.deepEqual(values(), [before.maxHp, before.maxHp, before.maxMp, before.maxMp]);
    assert.equal(p.range, before.range);
    state = apply(state, statEdits('chen', { hp: 320, mp: 80 }));
    assert.deepEqual(values(), [320, 320, 80, 80]);
    state = apply(state, []);
    assert.equal(state.error, '');
    assert.equal(m.c.heroes.chen, defaults);
    assert.deepEqual(values(), [320, before.maxHp, 80, before.maxMp]);
    state = apply(state, up);
    p.hp = 450;
    p.mp = 522;
    const fresh = JSON.parse(g.ashBalanceRead({}));
    assert.equal(fresh.id, state.id);
    assert.equal(fresh.sequence, state.sequence);
    assert.deepEqual(fresh.edits, state.edits);
    assert.deepEqual([fresh.attributes.hp, fresh.attributes.mp], [450, 522]);
    g.ashBalanceClose();
    assert.deepEqual(values(), [450, before.maxHp, before.maxMp, before.maxMp]);
    assert.equal(m.c.heroes.chen, defaults);
    assert.equal(p.ad, before.ad);
    assert.equal(p.ap, before.ap);
    assert.equal(p.range, before.range);
});
test('Rejected commands leave HP, cooldowns and active settings untouched, and an edit cannot revive a hero', () => {
    const { begin, open, apply, g } = editor();
    const m = begin('chen'), p = m.players.find(u => u.id === 'local');
    const state = apply(open('chen'), statEdits('chen', { hp: 1975 }));
    const original = m.c.heroes.chen;
    p.hp = 600;
    p.skillCd[1] = 3;
    const check = failure => {
        assert.ok(failure.error);
        assert.equal(failure.sequence, state.sequence);
        assert.deepEqual(failure.edits, state.edits);
        assert.equal(JSON.parse(g.ashBalanceRead({})).error, failure.error);
        assert.equal(m.c.heroes.chen, original);
        assert.equal(p.hp, 600);
        assert.equal(p.maxHp, 1975);
        assert.equal(p.skillCd[1], 3);
    };
    check(apply(state, statEdits('chen', { hp: 1, range: 41 })));
    check(apply(state, [{ ref: '@base', path: 'base.level', before: 1, value: 18 }]));
    m.attackIntervals176 = { map: { chen: 1.2 } };
    check(apply(state, statEdits('chen', { hp: 1, as: 1.4 })));
    delete m.attackIntervals176.map.chen;
    const stats = m.stats;
    m.stats = function (who) {
        stats.call(this, who);
        if (who === p && who.maxHp === 7) throw Error('fault in recomputation');
    };
    check(apply(state, statEdits('chen', { hp: 7, mp: 0 })));
    m.stats = stats;
    p.alive = false;
    p.hp = 0;
    const change = apply(state, statEdits('chen', { hp: 2300 }));
    assert.equal(change.error, '');
    assert.equal(p.alive, false);
    assert.equal(p.hp, 0);
    g.ashBalanceClose();
    assert.equal(p.hp, 0);
});

test('Resource recovery uses real ticks, blood scales with the cap and no-mana operators never expose MP', () => {
    const { g, begin, open, apply } = editor();
    for (const owner of models.keys()) {
        const m = begin(owner), p = m.players.find(u => u.id === 'local');
        m.ai = () => {};
        m.wave = 9999;
        m.t = 60;
        m.tick(0.05);
        Object.assign(p, { x: 0, z: 0 });
        const state = open(owner);
        if (data.definitions[owner].resourceKind === 'none') {
            assert.ok(apply(state, [{ ref: '@base', path: 'base.mp', before: 0, value: 120 }]).error);
            assert.equal(p.mp, 0);
            assert.equal(p.maxMp, 0);
        } else {
            const blood = owner === 'duke234';
            p.mp = 10;
            const params = blood ? { mp: 200, bloodRegenRatio: 0.05 } : { mpRegen: 40 };
            const response = apply(state, statEdits(owner, params));
            assert.equal(response.error, '');
            assert.equal(p.mp, 10);
            m.tick(0.05);
            assert.ok(Math.abs(p.mp - (blood ? 10.5 : 12)) < 1e-6, owner + ' ' + p.mp);
            const current = JSON.parse(g.ashBalanceRead({}));
            assert.equal(current.attributes.mp, p.mp);
        }
        g.ashBalanceClose();
    }
});
test('Form switching, shared Q range and a deployed pet follow the same edits with no duplicate draft paths', () => {
    const { g, begin, open, apply } = editor();
    for (const [id, key, activate, radius] of [
        ['amiya', 'guard', p => p.amiya1512.form = 'guard', 10],
        ['amiya', 'medic', p => p.amiya1512.form = 'medic', 17],
        ['mon3tr', 'meltdownRange', p => p.mon3tr170.mode = 'meltdown', 9],
        ['typhon', 'farRange.2', p => { p.typhonFar = true; p.skillLv[0] = 3; }, 23],
    ]) {
        const m = begin(id), p = m.players.find(u => u.id === 'local');
        activate(p);
        m.stats(p);
        const initial = open(id);
        const field = stat(id, key);
        if (id === 'typhon') {
            const fields = models.get(id).rows.find(r => r.id === 'typhonSight').fields;
            assert.ok(fields.includes(field) && fields.includes(stat(id, 'range')));
        }
        const state = apply(initial, [edit(field, radius)]);
        assert.equal(state.error, '', id);
        assert.equal(p.range, radius);
        assert.equal(state.attributes.range, radius);
        assert.equal(apply(state, []).attributes.range, initial.attributes.range);
        g.ashBalanceClose();
    }
    const m = begin('kaltsit'), p = m.players.find(u => u.id === 'local');
    m.tick(0.05);
    const pet = m.units.find(u => u.kaltsitPet201 && u.owner === p.id);
    assert.ok(pet);
    const prior = pet.maxHp;
    p.hp = 200;
    pet.hp = 99;
    const state = apply(open('kaltsit'), statEdits('kaltsit', { hp: 3000 }));
    assert.equal(state.error, '');
    assert.ok(pet.maxHp > prior);
    assert.equal(pet.hp, 99);
    assert.equal(p.hp, 200);
    g.ashBalanceClose();
    assert.equal(pet.maxHp, prior);
    assert.equal(pet.hp, 99);
});

test('Training player, draft and in-game descriptions share the current rules and restore the same default', () => {
    const { begin, open, apply, g } = editor(true);
    const cases = [
        ['eyja', 'eyjaVolcano', '@shared', 'shared.modeOverrides.unity.skills.2.springRide.baseDamage.0', 188, /188/],
        ['viviana', 'vivianaCandle', '@shared', 'shared.modeOverrides.unity.mechanics196.e.magicTotal.0', 120, /60\/14\.5/],
        ['crownslayer', 'crownslayerEdge', '@shared', 'shared.modeOverrides.unity.extraSkill202.baseDamage.0', 139, /139/],
        ['nearl2', 'nearl2SunSummon', null, 'mechanism.values.reduction', 0.16, /16%/],
        ['nearl2', 'nearl2Landing', null, 'mechanism.values.nonStandardShield', 0.37, /37%/],
        ['dionysus', 'dionysusEcho', '@shared', 'shared.modeOverrides.unity.skills.0.range', 21, /21/],
        ['amiya', 'amiyaMedicEcho', null, 'modules.targeting.castRange', 19, /19/],
        ['chen', 'chenTalentChen152', '@shared', 'shared.mechanics152.passive.naturalGain', 3, /3层/],
        ['surtr', 'surtrTalentSuEmber170', '@shared', 'shared.mechanics170.passive.emberHp', 17, /17/],
        ['swire2', 'swire2TalentSwire158', '@shared', 'shared.mechanics158.coins.assistWindow', 7, /7秒/],
        ['silence2', 'silence2Drone', null, 'modules.special.healMaxHealthPerSecond', 0.08, /8%/],
    ];
    for (const [owner, id, ref, path, value, expected] of cases) {
        const model = models.get(owner);
        const field = model.fields.get((ref || id) + ':' + path);
        assert.ok(field?.live && model.rows.find(r => r.id === id).fields.includes(field), id + ' ' + path);
        const m = begin(owner);
        const original = m.c.heroes[owner];
        const initial = open(owner);
        const before = kit.description(data.heroes[owner], id, true);
        assert.equal(initial.view.textById[id], before, id + ' original');
        const edits = [edit(field, value)];
        const draft = kit.description(model.preview(edits, true), id, true);
        assert.notEqual(draft, before, id + ' preview');
        assert.match(draft, expected, id);
        const changed = apply(initial, edits);
        assert.equal(changed.error, '', id);
        assert.equal(changed.view.textById[id], draft, id + ' receipt');
        assert.equal(kit.projected(JSON.parse(g.ashSkillProfile(owner)), id).desc, draft, id + ' game');
        const restored = apply(changed, []);
        assert.equal(restored.error, '', id);
        assert.equal(restored.view.textById[id], before, id + ' reset');
        assert.equal(m.c.heroes[owner], original);
        g.ashBalanceClose();
    }
    const nearl = models.get('nearl2');
    assert.equal(nearl.fields.get('nearl2SunSummon:mechanism.values.auraRadius').live, false);
    assert.equal(nearl.fields.get('nearl2Landing:mechanism.values.shield').live, false);
});

test('All Windows training cards follow the active owner and map without touching the packaged roster', () => {
    const { begin, open, apply, g, config } = editor(true);
    const baseline = JSON.stringify(config.heroes);
    for (const map of ['prts-duel149h', 'sanctuary-forest-185']) {
        let checked = 0;
        for (const [owner, model] of models) {
            const m = begin(owner, { map, team: map === 'prts-duel149h' ? 'A' : 'E' });
            const state = open(owner);
            assert.equal(state.error || '', '', owner + ' ' + map);
            assert.equal(state.trainingRevision, model.trainingRevision, owner);
            for (const row of model.rows.filter(r => !['shared', 'base'].includes(r.group))) {
                const current = kit.projected(m.c.heroes[owner], row.id).desc;
                assert.equal(state.view.textById[row.id], current, map + ' ' + row.id);
                assert.equal(kit.description(data.heroes[owner], row.id, true), current, map + ' ' + row.id);
                checked++;
            }
            const hp = stat(owner, 'hp');
            const changed = apply(state, [edit(hp, hp.before + 1)]);
            assert.equal(changed.error, '', map + ' ' + owner);
            const reset = apply(changed, []);
            assert.equal(reset.error, '', owner);
            assert.deepEqual(reset.view.textById, state.view.textById, owner + ' reset');
            g.ashBalanceClose();
        }
        assert.equal(checked, data.stats.skills + data.stats.talents);
    }
    assert.equal(JSON.stringify(config.heroes), baseline);
});
