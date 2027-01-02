'use strict';
// The browser reads data only. The compiler and training policy always come
// from this copy of the tool, never from a directory selected by the user.
const AshBalanceProject = (() => {
    const schema = 'ash-balance/project-1';
    const filename = 'AshBalanceData.json';
    const oneMB = 1024 * 1024;
    function requireValue(value, message) {
        if (!value) throw Error(message);
    }
    const same = (a, b) => JSON.stringify(a) === JSON.stringify(b);
    const textVersion = (kit, text) => kit.stamp(text.replace(/\r\n/g, '\n').trim());
    const dictionary = (v) => v && typeof v === 'object' && !Array.isArray(v);
    const validId = (key) => /^[a-zA-Z0-9][a-zA-Z0-9_]{0,99}$/.test(key) && !Object.hasOwn(Object.prototype, key);
    function checkData(value, depth = 0) {
        requireValue(depth < 60, '配置嵌套过深');
        if (typeof value === 'number') requireValue(Number.isFinite(value), '工程数值无效');
        if (!value || typeof value !== 'object') return;
        for (const [key, child] of Object.entries(value)) {
            requireValue(!['__proto__', 'prototype', 'constructor'].includes(key), '工程包含不支持的键名');
            checkData(child, depth + 1);
        }
    }
    function owners(heroes) {
        requireValue(dictionary(heroes), '找不到干员配置');
        const ids = Object.keys(heroes);
        requireValue(ids.length > 0 && ids.length <= 1024 && ids.every(validId), '干员列表无效');
        return ids;
    }
    function versions(kit, catalog, policy) {
        return { catalog: textVersion(kit, catalog), policy: textVersion(kit, policy) };
    }
    function pack(data) {
        const { definitions, heroes, roster, lineAllowance, labels, versions } = data;
        return { schema, versions, definitions, heroes, roster, lineAllowance, labels };
    }
    // Construct and validate every model before exposing any part of a new
    // snapshot. Recompute counters and ignore external image URLs or markup.
    function prepare(kit, payload, builtIn) {
        requireValue(payload?.schema === schema, '工程数据格式不兼容，请使用配套的训练工具。');
        const { heroes, definitions, versions, roster, lineAllowance, labels } = payload;
        requireValue(versions?.catalog === builtIn.versions.catalog && versions?.policy === builtIn.versions.policy,
            '技能编译规则或联调规则已变化，请更新工具版本。普通数值更新无需更换网页。');
        const ids = owners(heroes);
        requireValue(dictionary(definitions) && Object.keys(definitions).length === ids.length, '干员定义数量不一致');
        requireValue(dictionary(roster) && dictionary(labels) && Object.values(labels).every(v => typeof v === 'string'),
            '干员名册或字段名称无效');
        requireValue(Number.isFinite(lineAllowance) && lineAllowance >= 0, '直线命中补偿无效');
        const data = { versions, heroes, definitions, roster, lineAllowance, labels };
        checkData(data);
        const models = new Map(), records = new Set();
        const stats = { operators: ids.length, skills: 0, talents: 0, total: 0, live: 0, attributes: 0 };
        for (const id of ids) {
            const base = heroes[id], def = definitions[id], card = roster[id];
            requireValue(def?.ownerId === id && typeof base?.name === 'string' && base.name, id + ' 的干员定义无效');
            requireValue(!card || (dictionary(card) && (!card.role || typeof card.role === 'string') &&
                (!card.skills || (Array.isArray(card.skills) && card.skills.every(v => typeof v === 'string')))),
                id + ' 的名册信息无效');
            try {
                const model = kit.create(def, base, kit.compileOperator);
                requireValue(same(model.preview([]), base), '技能定义与生成配置不一致，请等待工程同步完成');
                for (const row of model.rows) {
                    if (row.group === 'shared') continue;
                    if (row.group === 'base') {
                        stats.attributes += row.fields.length;
                        continue;
                    }
                    requireValue(validId(row.id) && !records.has(row.id) && typeof row.name === 'string',
                        '技能或天赋标识重复、缺失或无效');
                    records.add(row.id);
                    if (row.group === 'talent') stats.talents++;
                    else stats.skills++;
                    if (row.group === 'main') row.name = card?.skills?.[row.i] || row.name;
                }
                stats.total += model.fields.size;
                for (const f of model.fields.values()) if (f.live) stats.live++;
                models.set(id, model);
            } catch (error) {
                throw Error(id + ' · ' + String(error.message).slice(0, 160));
            }
        }
        // Stable IDs associate embedded thumbnails. New entries get initials.
        return { data: { ...data, stats, art: builtIn.art }, models, revision: kit.stamp(data) };
    }

    // Changes in unrelated fields may follow a pull. Never silently replace a
    // modified default, drop an edit or reinterpret an old array position.
    function blocker(active, next, drafts, state) {
        if (state && (!same(active.data.heroes[state.owner], next.data.heroes[state.owner]) ||
                state.revision !== next.models.get(state.owner)?.revision ||
                active.data.lineAllowance !== next.data.lineAllowance))
            return '当前训练仍在使用旧配置。可先恢复本局默认，再断开训练并重新开局。';
        for (const [owner, edits] of drafts) {
            const model = next.models.get(owner), old = active.models.get(owner);
            const conflict = (item) => '草稿冲突 · ' + active.data.heroes[owner].name +
                (item ? ' / ' + item.path : '') + '。旧值已保留，请先导出草稿，再撤销冲突项并刷新。';
            if (!model) return conflict();
            for (const [key, e] of edits) {
                const before = old.fields.get(key), after = model.fields.get(key);
                if (!after || after.before !== e.before || after.live !== before.live ||
                    (/\.\d+$/.test(e.path) && old.revision !== model.revision)) return conflict(e);
            }
            try { model.preview([...edits.values()], [...edits.keys()].every(k => model.fields.get(k).live)); }
            catch { return conflict(); }
        }
        return '';
    }

    function parse(text, name) {
        try { return JSON.parse(text); }
        catch { throw Error(name + ' 写入未完成或格式有误，请稍后重试。'); }
    }
    // Only support the known literal scale rule. Do not evaluate loaded code.
    function allowance(core) {
        // Parse only the generated declaration. Never evaluate scripts selected by the browser.
        const formula = core.match(/^const\s+SKILL_SCALE\s*=\s*(\d*\.?\d+|operatorLimits\.linePadding)\s*,\s*reach\s*=\s*n\s*=>\s*Math\.round\(n\s*\*\s*SKILL_SCALE\s*\*\s*1000\)\s*\/\s*1000\s*;/m);
        requireValue(formula, '直线判定规则已变化，请更新工具版本。');
        let scale = Number(formula[1]);
        if (formula[1] === 'operatorLimits.linePadding') {
            const limits = core.match(/^const\s+operatorLimits\s*=\s*Object\.freeze\((\{[^\r\n]*\})\);/m);
            requireValue(limits, '工程缺少直线命中补偿配置。');
            scale = JSON.parse(limits[1]).linePadding;
        }
        requireValue(Number.isFinite(scale) && scale >= 0, '直线命中补偿无效');
        return Math.round(scale * 1000) / 1000;
    }
    async function optional(action) {
        try { return await action(); }
        catch (error) { if (error.name !== 'NotFoundError') throw error; }
    }
    const obtain = async (dir, name) => (await dir.getFileHandle(name)).getFile();
    const directory = async (parent, path) => {
        let dir = parent;
        for (const name of path.split('/')) dir = await dir.getDirectoryHandle(name);
        return dir;
    };
    async function open(handle, kit, builtIn) {
        const sub = await optional(() => handle.getDirectoryHandle('AM-Unity'));
        const root = sub || handle;
        const project = !!(await optional(() => directory(root, 'game/skills/operators')));
        if (!project) requireValue(await optional(() => handle.getFileHandle(filename)),
            '请选择仓库根目录、AM-Unity 或含 AshBalanceData.json 的数据目录。');
        let cache = new Map(), last;
        async function load(force = false) {
            // A normal check reads only file metadata. For large generated
            // JSON files retain just the hero table, not maps or other assets.
            const next = new Map();
            let changed = false;
            async function read(dir, name, key = name, decode = parse, limit = oneMB) {
                const file = await obtain(dir, name);
                const version = file.lastModified + ':' + file.size;
                const cached = cache.get(key);
                if (!force && cached && cached.version === version) {
                    next.set(key, cached);
                    return cached.value;
                }
                requireValue(file.size > 0 && file.size <= limit, name + ' 大小异常，请核对工程。');
                changed = true;
                const value = decode(await file.text(), name);
                next.set(key, { version, value });
                return value;
            }
            let payload;
            if (project) {
                const game = await root.getDirectoryHandle('game');
                const skills = await game.getDirectoryHandle('skills');
                const ops = await skills.getDirectoryHandle('operators');
                const resources = await directory(root, 'unity/Assets/Resources');
                const match = await resources.getDirectoryHandle('Match');
                const front = await resources.getDirectoryHandle('FrontEnd');
                const tool = await optional(() => directory(root, 'tools/ash-balance'));
                const version = text => textVersion(kit, text);
                const catalog = await read(skills, 'Catalog.cjs', 'catalog', version);
                // main may have no modifier sources, or just an ignored dist directory.
                const policy = (tool && await optional(() => read(tool, 'model.js', 'policy', version))) ?? builtIn.versions.policy;
                const labels = (tool && await optional(() => read(tool, 'labels.json'))) ?? builtIn.labels;
                const roster = await read(front, 'Roster.json', 'roster', text => Object.fromEntries(
                    parse(text, 'Roster.json').heroes.map(h => [h.id, { role: h.role, search: h.search, skills: h.skills }])));
                const extract = (text, name) => parse(text, name).heroes;
                const heroes = await read(game, 'lan-config.json', 'host', extract, 96 * oneMB);
                const unity = await read(match, 'Config.bytes', 'unity', extract, 96 * oneMB);
                const core = await read(game, 'lan-core.cjs', 'core', text => text.replace(/\r\n/g, '\n'), 24 * oneMB);
                const bytes = await read(match, 'Core.bytes', 'bytes', text => text.replace(/\r\n/g, '\n'), 24 * oneMB);
                const definitions = Object.fromEntries(await Promise.all(owners(heroes).map(async id =>
                    [id, await read(ops, id + '.json', 'operator/' + id)])));
                if (!changed && next.size === cache.size && last) return last;
                requireValue(same(heroes, unity), 'lan-config.json 与 Unity Config.bytes 的干员数据不同步。');
                requireValue(core === bytes, 'lan-core.cjs 与 Unity Core.bytes 不同步。');
                payload = { schema, versions: { catalog, policy }, heroes, definitions, roster, labels,
                    lineAllowance: allowance(core) };
            } else {
                payload = await read(handle, filename, 'pack', parse, 32 * oneMB);
                if (!changed && last) return last;
            }
            const result = prepare(kit, payload, builtIn);
            cache = next;
            last = result;
            return result;
        }
        return { load, kind: project ? '工程' : '数据包', name: handle.name, handle };
    }
    return { schema, filename, pack, versions, prepare, blocker, open };
})();
if (typeof module !== 'undefined' && module.exports) module.exports = AshBalanceProject;
