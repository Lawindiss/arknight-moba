'use strict';
const test = require('node:test');
const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const vm = require('node:vm');
const project = require('../ash-balance/project.js');
const { toolkit, dataset } = require('../ash-balance/build.cjs');
const root = path.resolve(__dirname, '../..');
const kit = toolkit(root), data = dataset(root);
const initial = project.prepare(kit, project.pack(data), data);
const script = name => fs.readFileSync(path.join(__dirname, '../ash-balance', name), 'utf8');
const projectSync = vm.runInNewContext(script('sync.js') + '\nprojectSync', { AshBalanceProject: project });
const trainingSession = vm.runInNewContext(script('session.js') + '\ntrainingSession',
    { AshBalanceModel: kit, setInterval: () => 0, clearInterval() {} });

// Read actual files through the same directory/file interface as the browser.
// All mutations are overlays in memory, including stale and partial Git pulls.
function directory(rootPath = root) {
    const files = new Map(), reads = new Map();
    let generation = 0;
    function set(name, text) {
        files.set(name, text == null ? null : { text, lastModified: ++generation });
    }
    function folder(location = '') {
        function find(name, isDirectory) {
            assert.match(name, /^[\w.-]+$/);
            assert.notEqual(name, '..');
            const file = location ? location + '/' + name : name;
            const full = path.join(rootPath, file);
            if (files.get(file) === null || (!files.has(file) &&
                (!fs.existsSync(full) || fs.statSync(full).isDirectory() !== isDirectory)))
                throw Object.assign(new Error(file), { name: 'NotFoundError' });
            return file;
        }
        return {
            name: path.basename(location || rootPath),
            async getDirectoryHandle(name) { return folder(find(name, true)); },
            async getFileHandle(name, options) {
                assert.equal(options, undefined, 'never request file creation');
                const file = find(name, false), full = path.join(rootPath, file);
                return {
                    async getFile() {
                        const mock = files.get(file);
                        const stat = mock ? null : fs.statSync(full);
                        return {
                            size: mock ? Buffer.byteLength(mock.text) : stat.size,
                            lastModified: mock ? mock.lastModified : stat.mtimeMs,
                            async text() {
                                reads.set(file, (reads.get(file) || 0) + 1);
                                return mock ? mock.text : fs.readFileSync(full, 'utf8');
                            },
                        };
                    },
                };
            },
        };
    }
    return { dir: folder(), reads, set };
}
function variant(range) {
    const dataCopy = structuredClone(project.pack(data));
    const def = dataCopy.definitions.ulpian;
    def.skills[0].modules.targeting.castRange = range;
    dataCopy.heroes.ulpian = kit.compileOperator(def, dataCopy.heroes.ulpian);
    return dataCopy;
}
const key = 'ulpianAnchorThrow:modules.targeting.castRange';
function draft(id, value) {
    const { ref, path, before } = initial.models.get('ulpian').fields.get(id);
    return new Map([['ulpian', new Map([[id, { ref, path, before, value }]])]]);
}

test('The browser reads the project and repo roots, checks generator parity and caches unchanged files', async () => {
    const { dir, set, reads } = directory();
    const reader = await project.open(dir, kit, data);
    assert.equal(reader.kind, '工程');
    const loaded = await reader.load();
    assert.equal(loaded.revision, initial.revision);
    assert.deepEqual(loaded.data.stats, data.stats);
    assert.equal(await reader.load(), loaded);
    assert.ok([...reads.values()].every(n => n === 1));
    const next = variant(23);
    set('game/skills/operators/ulpian.json', JSON.stringify(next.definitions.ulpian));
    await assert.rejects(reader.load(), /ulpian.*不一致/);
    set('game/lan-config.json', JSON.stringify({ heroes: next.heroes }));
    await assert.rejects(reader.load(), /Config.bytes/);
    set('unity/Assets/Resources/Match/Config.bytes', JSON.stringify({ heroes: next.heroes }));
    const result = await reader.load();
    assert.equal(result.models.get('ulpian').fields.get(key).before, 23);
    assert.equal(loaded.models.get('ulpian').fields.get(key).before, 18);
    assert.equal(reads.get('game/skills/operators/chen.json'), 1);
    assert.equal(reads.get('game/lan-core.cjs'), 1);
    set('game/skills/operators/ulpian.json', '{"partial":');
    await assert.rejects(reader.load(), /写入未完成/);
    set('game/skills/operators/ulpian.json', JSON.stringify(next.definitions.ulpian));
    set('unity/Assets/Resources/Match/Core.bytes', 'out of sync');
    await assert.rejects(reader.load(), /Core.bytes/);
    const repo = directory(path.dirname(root));
    repo.set('AM-Unity/tools/ash-balance/model.js', null);
    repo.set('AM-Unity/tools/ash-balance/labels.json', null);
    const main = await project.open(repo.dir, kit, data);
    assert.equal((await main.load()).revision, loaded.revision);
    repo.set('AM-Unity/game/skills/Catalog.cjs', 'throw Error("unexpected script execution")');
    await assert.rejects(main.load(), /编译规则/);
});

test('The portable catalog only contains data, regenerates counts, supports roster changes and rejects invalid keys', () => {
    const payload = variant(25);
    assert.equal(payload.schema, project.schema);
    assert.equal(payload.art, undefined);
    assert.equal(payload.stats, undefined);
    delete payload.heroes.chen;
    delete payload.definitions.chen;
    payload.stats = { operators: 10000 };
    payload.art = { ulpian: { portrait: 'external' } };
    const candidate = project.prepare(kit, payload, data);
    assert.equal(candidate.data.stats.operators, data.stats.operators - 1);
    assert.equal(candidate.data.art, data.art);
    assert.equal(candidate.models.get('ulpian').preview([]).skills[0].range, 25);
    const bad = { ...payload, versions: { ...payload.versions, policy: 'old' } };
    assert.throws(() => project.prepare(kit, bad, data), /联调规则/);
    assert.throws(() => project.prepare(kit, { ...payload, schema: 'unknown' }, data), /格式/);
    assert.throws(() => project.prepare(kit, { ...payload, heroes: { '../x': {} } }, data), /列表/);
    const unsafe = JSON.parse('{"__proto__":{"owner":"unsafe"}}');
    assert.throws(() => project.prepare(kit, { ...payload, labels: unsafe }, data));
    payload.definitions.ulpian.skills[0].modules.targeting.castRange = 32;
    assert.throws(() => project.prepare(kit, payload, data), /不一致/);
});

test('Changes keep compatible edits and never overwrite conflicting drafts or an older active training owner', () => {
    const next = project.prepare(kit, variant(26), data);
    const conflict = draft(key, 30);
    const compatible = draft('ulpianAnchorThrow:modules.special.lineBase', 205);
    assert.equal(project.blocker(initial, next, compatible), '');
    assert.match(project.blocker(initial, next, conflict), /草稿冲突/);
    assert.equal(conflict.get('ulpian').get(key).before, 18);
    assert.equal(conflict.get('ulpian').get(key).value, 30);
    const state = owner => ({ owner, revision: initial.models.get(owner).revision });
    assert.match(project.blocker(initial, next, compatible, state('ulpian')), /训练/);
    assert.equal(project.blocker(initial, next, compatible, state('chen')), '');
    const fresh = kit.unpack(next.models, kit.pack(next.models, compatible));
    assert.equal(fresh.get('ulpian').size, 1);
    assert.throws(() => kit.unpack(next.models, kit.pack(initial.models, conflict)), /版本/);
});

test('Remembered read-only access, rejected permission, half-written files, busy state and retries are recoverable', async () => {
    const source = directory(path.join(root, 'tools/ash-balance'));
    const { dir, set } = source;
    set(project.filename, JSON.stringify(variant(24)));
    let permission = 'prompt', busy = false, saved = dir, live = initial, requests = 0;
    dir.queryPermission = async ({ mode }) => { assert.equal(mode, 'read'); return permission; };
    dir.requestPermission = async ({ mode }) => {
        assert.equal(mode, 'read');
        requests++;
        return permission = 'granted';
    };
    const options = {
        kit, initial, builtIn: data, busy: () => busy, session: {}, getDrafts: () => new Map(),
        adopt: next => { live = next; }, notify() {},
        async bookmark(action, handle) {
            if (action === 'get') return saved;
            saved = handle;
        },
    };
    const sync = projectSync(options);
    await sync.restore();
    assert.equal(sync.describe().mode, 'permission');
    assert.equal(requests, 0);
    assert.equal(live, initial);
    await sync.resume();
    assert.equal(requests, 1);
    assert.equal(live.data.heroes.ulpian.skills[0].range, 24);
    set(project.filename, '{');
    await assert.rejects(sync.ensure(), /写入未完成/);
    assert.equal(live.data.heroes.ulpian.skills[0].range, 24);
    set(project.filename, JSON.stringify(variant(29)));
    busy = true;
    await sync.refresh();
    assert.equal(sync.describe().mode, 'paused');
    assert.equal(live.data.heroes.ulpian.skills[0].range, 24);
    busy = false;
    await sync.refresh();
    assert.equal(live.data.heroes.ulpian.skills[0].range, 29);
    assert.equal(sync.describe().mode, 'synced');
    permission = 'denied';
    await assert.rejects(sync.ensure(), /授权/);
    await sync.stop();
    assert.equal(saved, undefined);
    assert.equal(sync.describe().mode, 'offline');
    assert.equal(sync.describe().snapshot, true);
    assert.equal(requests, 1);
});

test('A stopped or replaced binding cannot publish an older in-flight read', async () => {
    const { dir, set } = directory(path.join(root, 'tools/ash-balance'));
    set(project.filename, JSON.stringify(variant(20)));
    let release;
    const delayed = new Promise(resolve => { release = resolve; });
    dir.queryPermission = () => delayed;
    const adopted = [], notifications = [];
    const sync = projectSync({ kit, initial, builtIn: data, session: {}, busy: () => false,
        getDrafts: () => new Map(), bookmark: async () => {}, adopt: v => adopted.push(v),
        notify: s => notifications.push(s.mode) });
    const starting = sync.attach(dir);
    await sync.stop();
    release('granted');
    await starting;
    assert.deepEqual(adopted, []);
    assert.deepEqual(notifications, ['checking', 'offline']);
});

test('Session handshake detects stale compiled stats even if the skill definition did not change', async () => {
    const base = data.heroes.ulpian;
    const current = initial.models.get('ulpian');
    const stale = kit.create(data.definitions.ulpian, { ...base, base: { ...base.base, hp: base.base.hp + 1 } }, kit.compileOperator);
    assert.equal(current.revision, stale.revision);
    assert.notEqual(current.trainingRevision, stale.trainingRevision);
    const state = { schema: kit.schema, owner: 'ulpian', session: '0'.repeat(32), sequence: 0, edits: [],
        revision: current.revision, trainingRevision: stale.trainingRevision,
        view: { id: 'ulpian', lineAllowance: data.lineAllowance } };
    const dir = { async getFileHandle(name) {
        assert.equal(name, 'Session.json');
        return { async getFile() {
            return { size: 1000, text: () => JSON.stringify({ time: Date.now(), state }) };
        } };
    } };
    const stats = [];
    const link = trainingSession(initial.models, (s, msg, statsOnly) => {
        if (statsOnly) stats.push(s.attributes.hp);
    }, () => data.lineAllowance);
    await assert.rejects(link.connect(dir), /版本不一致/);
    state.trainingRevision = current.trainingRevision;
    state.view.lineAllowance++;
    await assert.rejects(link.connect(dir), /版本不一致/);
    state.view.lineAllowance = data.lineAllowance;
    assert.equal((await link.connect(dir)).owner, 'ulpian');
    state.attributes = { hp: 500, maxHp: 2000 };
    await link.refresh();
    await link.refresh();
    state.attributes.hp = 510;
    await link.refresh();
    assert.deepEqual(stats, [500, 510]);
    link.disconnect();
});

test('Each preview-only field has a reason and the training allow-list is still enforced', () => {
    let count = 0;
    for (const model of initial.models.values()) {
        for (const f of model.fields.values()) {
            if (f.live) assert.equal(kit.draftReason(f), null);
            else {
                count++;
                assert.ok(kit.draftReasons[f.reason]?.[1], f.k);
                assert.ok(kit.draftReason(f)?.[1], f.k);
            }
        }
    }
    assert.equal(count, data.stats.total - data.stats.live);
    const q = initial.models.get('ulpian');
    const field = q.fields.get('ulpianAnchorThrow:modules.damage.baseDamage');
    assert.match(kit.draftReason(field)[1], /lineBase/);
    assert.throws(() => q.preview([{ ...field, value: 72 }], true), /仅供试算/);
});

test('Project refresh preserves independent skill drafts and blocks changed HP or ongoing training', () => {
    const payload = structuredClone(project.pack(data));
    const owner = 'ulpian', id = '@base:base.hp';
    const current = initial.models.get(owner);
    const nextHp = current.fields.get(id).before + 100;
    payload.definitions[owner].base.hp = nextHp;
    payload.heroes[owner] = kit.compileOperator(payload.definitions[owner], payload.heroes[owner]);
    const next = project.prepare(kit, payload, data);
    assert.equal(next.models.get(owner).fields.get(id).before, nextHp);
    assert.notEqual(next.models.get(owner).trainingRevision, current.trainingRevision);
    assert.equal(project.blocker(initial, next, draft(key, 23), null), '');
    assert.match(project.blocker(initial, next, draft(id, nextHp + 10), null), /草稿冲突.*base.hp/);
    assert.match(project.blocker(initial, next, new Map(), { owner, revision: current.revision }), /训练/);
});

test('Project reader resolves generated line padding as data and rejects executable or nonnumeric rules', async () => {
    const {dir, set} = directory();
    const reader = await project.open(dir, kit, data);
    const original = fs.readFileSync(path.join(root, 'game/lan-core.cjs'), 'utf8');
    function change(value) {
        set('game/lan-core.cjs', value);
        set('unity/Assets/Resources/Match/Core.bytes', value);
        return reader.load();
    }
    assert.equal((await reader.load()).data.lineAllowance, data.lineAllowance);
    const override = original.replace(/"linePadding":[\d.]+/, '"linePadding":0.75');
    assert.equal((await change(override)).data.lineAllowance, 0.75);
    assert.equal((await change(original.replace('SKILL_SCALE=operatorLimits.linePadding', 'SKILL_SCALE=0.8'))).data.lineAllowance, 0.8);
    await assert.rejects(change(override.replace('"linePadding":0.75', '"linePadding":"0.75"')), /补偿无效/);
    await assert.rejects(change(override.replace('"linePadding":0.75', '"linePadding":Number(0.75)')), SyntaxError);
    await assert.rejects(change(original.replace('SKILL_SCALE=operatorLimits.linePadding', 'SKILL_SCALE=sideEffect()')), /规则已变化/);
    assert.equal((await change(original)).data.lineAllowance, data.lineAllowance);
});
