'use strict';
// Shared by the offline page and the training VM. Only scalar leaves present in
// the trusted operator definition can be addressed. Never traverse an input path.
const AshBalanceModel = (() => {
    const schema = 'ash-balance/training-1';
    const clone = (x) => JSON.parse(JSON.stringify(x));
    const check = (ok, message) => {
        if (!ok) throw Error(message);
    };
    const read = (root, path) => path.reduce((v, k) => v?.[k], root);
    const key = (ref, path) => ref + ':' + path;

    function compiler(factory) {
        const m = { exports: {} };
        function dependency(name) {
            check(name === 'node:assert/strict', '无法识别的编译器依赖');
            return Object.assign(check, {
                equal: (a, b, message) => check(Object.is(a, b), message || '字段校验失败'),
            });
        }
        factory(m, dependency, clone);
        return m.exports.compileOperator;
    }
    // A change detector for exported drafts, never used as an authorization token.
    function stamp(data) {
        const text = JSON.stringify(data);
        let h = 2166136261;
        for (let i = 0; i < text.length; i++) h = Math.imul(h ^ text.charCodeAt(i), 16777619);
        return text.length + '-' + (h >>> 0).toString(16);
    }
    function entries(d) {
        const rows = [];
        function add(group, source, records) {
            for (const [i, r] of (records || []).entries())
                rows.push({
                    group,
                    i,
                    id: r.skillId || r.talentId,
                    name: r.name,
                    key: r.label || r.key || '',
                    src: group === 'extra202' ? source : [...source, String(i)],
                    rank: r.maxRank,
                    refs: r.modules.references || [],
                    fields: [],
                });
        }
        add('main', ['skills'], d.skills);
        add('extra', ['extra'], d.extra);
        if (d.extra202) add('extra202', ['extra202'], [d.extra202]);
        for (const [form, list] of Object.entries(d.forms || {})) add(form, ['forms', form], list);
        add('talent', ['talents'], d.talents);
        return rows;
    }
    function projected(hero, id) {
        const list = [...hero.skills, ...hero.talents, ...(hero.extraSkills || []), hero.extraSkill202];
        for (const form of Object.values(hero.forms1512 || {})) list.push(...form.skills);
        return list.find((r) => (r?.skillId || r?.talentId) === id);
    }

    // Explicit bounds for fields that can safely be represented as numbers.
    // Other numeric configuration is kept in the draft, not sent into a live VM.
    function limits(owner, row, path, name, value) {
        const [section, group] = path;
        let min = value < 0 ? -100000 : 0,
            max = Math.max(100000, value);
        let integer = false,
            live = false;
        const limit = (lo, hi, whole = false) => {
            min = lo;
            max = hi;
            integer = whole;
            live = value >= lo && value <= hi && (!whole || Number.isInteger(value));
        };
        if (section === 'modules' && path.length <= 4) {
            switch (group) {
                case 'damage':
                    if (name === 'finalWeight') limit(0.01, 100);
                    else if (/Ratio$|Multiplier$|Growth$|Ad$|^ad$/.test(name)) limit(0, 100);
                    else limit(0, 100000);
                    break;
                case 'timing':
                    if (['cooldown', 'cooldowns', 'internalCooldown'].includes(name)) limit(0, 3600);
                    if (['windup', 'duration', 'markDuration', 'revealDuration', 'stealthDuration'].includes(name))
                        limit(0, 300);
                    if (['recharge', 'interval', 'castInterval', 'tickInterval', 'shotGap'].includes(name))
                        limit(0.02, 300);
                    break;
                case 'cost':
                    if (['manaCost', 'manaRanks', 'manaRefund'].includes(name)) limit(0, 100000);
                    break;
                case 'sequence':
                    if (name === 'tickCount') limit(1, 100, true);
                    else limit(name === 'interval' ? 0.02 : 0, 120);
                    break;
                case 'targeting':
                    if (
                        [
                            'castRange',
                            'width',
                            'radius',
                            'auraRadius',
                            'impactRadius',
                            'aoe',
                            'returnRadius',
                            'splashRadius',
                        ].includes(name)
                    )
                        limit(0, 200);
                    if (name === 'angleRadians') limit(0, Math.PI * 2);
                    if (name === 'angleDegrees') limit(0, 360);
                    if (['maxTargets', 'maxHealTargets'].includes(name)) limit(1, 100, true);
                    break;
                case 'sustain':
                    if (['damageReduction', 'lowHealthRatio'].includes(name)) limit(0, 1);
                    else if (name === 'healInterval') limit(0.02, 300);
                    else if (name.endsWith('Ratio')) limit(0, 100);
                    else limit(0, 100000);
                    break;
                case 'control':
                    if (name === 'slowRatio') limit(0, 1);
                    if (name.endsWith('Duration') || name === 'wallStun') limit(0, 120);
                    break;
                case 'projectile':
                    if (name === 'projectileSpeed') limit(0.1, 1000);
                    if (name === 'projectileRadius') limit(0, 100);
                    if (name === 'minFlightTime') limit(0, 30);
                    break;
                case 'modifiers':
                    if (['dodgeChance', 'enemyAttackSpeedReduction', 'enemyAttackReduction'].includes(name))
                        limit(0, 1);
                    if (name.endsWith('Multiplier')) limit(0.01, 10);
                    if (['attackBonus', 'armorBonus', 'attackSpeedRatio', 'moveSpeedFlat'].includes(name))
                        limit(0, 500);
                    break;
            }
        }
        if (owner === 'chen' && path.slice(0, 3).join('.') === 'shared.mechanics152.passive') {
            if (name === 'stacksPerHit') limit(0, 100, true);
            if (name === 'physicalPerStack') limit(0, 1);
            if (name === 'interval') limit(0.02, 300);
        }
        // Values captured on entering a mode or overridden by a separate rule
        // must never be acknowledged as live edits to the base definition.
        if (
            row?.group === 'main' &&
            ((owner === 'eyja' && row.i === 2) ||
                (owner === 'nearl2' && /cooldown|baseDamage|shieldHpRatio/.test(name)) ||
                (owner === 'dionysus' && row.i === 0 && name === 'castRange'))
        )
            live = false;
        if ((owner === 'crownslayer' || owner === 'viviana') && group === 'damage') live = false;
        if (!live) {
            min = Math.min(min, value);
            max = Math.max(max, value);
        }
        return { min, max, integer, live };
    }

    function create(def, base, compile) {
        const owner = def.ownerId;
        check(owner === base.key, '干员不匹配');
        const rows = entries(def),
            fields = new Map(),
            revision = stamp(def);
        const shared = { group: 'shared', name: '共享参数', id: '@shared', src: [], fields: [] };
        function walk(row, path, value) {
            if (typeof value === 'number') {
                const text = path.join('.'),
                    k = key(row.id, text);
                const name = path.filter((t) => !/^\d+$/.test(t)).pop();
                if (['version', 'i', 'id', 'slot', 'index'].includes(name) || name.startsWith('__')) return;
                const f = {
                    ref: row.id,
                    path: text,
                    name,
                    before: value,
                    k,
                    src: row.src.concat(path),
                    ...limits(owner, row, path, name, value),
                };
                check(!fields.has(k), '参数重复 ' + k);
                fields.set(k, f);
                row.fields.push(f);
            } else if (value && typeof value === 'object') {
                for (const [k, child] of Object.entries(value)) walk(row, path.concat(k), child);
            }
        }
        walk(shared, ['shared'], def.shared);
        for (const row of rows) {
            const rec = read(def, row.src);
            for (const [mod, data] of Object.entries(rec.modules)) {
                if (!['display', 'references'].includes(mod)) walk(row, ['modules', mod], data);
            }
            walk(row, ['mechanism', 'values'], rec.mechanism?.values);
            for (const f of shared.fields) {
                if (row.refs.some((r) => f.path === 'shared.' + r || f.path.startsWith('shared.' + r + '.')))
                    row.fields.push(f);
            }
        }
        // Some talents depend on a skill's bound rules table instead of shared.
        for (const row of rows) {
            for (const ref of row.refs) {
                for (const skill of rows.filter((r) => r.group === 'main')) {
                    const rule = read(def, skill.src).mechanism;
                    if (!rule) continue;
                    const prefix = rule.table + '.' + rule.part;
                    if (ref !== prefix && !ref.startsWith(prefix + '.')) continue;
                    const suffix = ref.slice(prefix.length + 1);
                    const path = rule.bind?.[suffix]
                        ? 'modules.' + rule.bind[suffix]
                        : 'mechanism.values' + (suffix ? '.' + suffix : '');
                    for (const f of skill.fields) {
                        if ((f.path === path || f.path.startsWith(path + '.')) && !row.fields.includes(f))
                            row.fields.push(f);
                    }
                }
            }
        }
        if (shared.fields.length) rows.push(shared);
        function resolve(change) {
            check(change && typeof change.ref === 'string' && typeof change.path === 'string', '缺少字段标识');
            const f = fields.get(key(change.ref, change.path));
            check(f && change.ref === f.ref && change.path === f.path, '字段不存在或不可编辑');
            check(change.before === f.before, '原值不匹配，请重新导出方案');
            return f;
        }
        function preview(edits, requireLive = false) {
            check(Array.isArray(edits) && edits.length <= fields.size, '改动数量无效');
            const edited = clone(def),
                seen = new Set();
            for (const change of edits) {
                const f = resolve(change),
                    n = change.value;
                check(!seen.has(f.k), '同一字段不能重复提交');
                seen.add(f.k);
                check(!requireLive || f.live, '该参数仅供试算 ' + f.path);
                check(
                    Number.isFinite(n) && n >= f.min && n <= f.max && (!f.integer || Number.isInteger(n)),
                    f.name + ' 需为 ' + f.min + ' 到 ' + f.max + (f.integer ? ' 之间的整数' : ' 之间的数值')
                );
                const parent = read(edited, f.src.slice(0, -1));
                parent[f.src[f.src.length - 1]] = n;
            }
            try {
                return compile(edited, base);
            } catch (err) {
                if (String(err.message).includes('Invalid tick sequence'))
                    throw Error('末段超出持续时间，请调整段数、前摇、间隔或持续时间。');
                throw err;
            }
        }
        return { owner, revision, rows, fields, preview, resolve };
    }

    function pack(models, drafts) {
        const operators = [];
        for (const [owner, values] of drafts) {
            if (!values.size) continue;
            const model = models.get(owner);
            const edits = Array.from(values.values());
            model.preview(edits);
            operators.push({ owner, revision: model.revision, edits });
        }
        return { schema, purpose: 'draft', operators };
    }
    function unpack(models, file) {
        check(
            file?.schema === schema && file.purpose === 'draft' && Array.isArray(file.operators),
            '请选择训练版导出的方案，旧版试算稿只能在原工具中复核。'
        );
        const next = new Map();
        for (const { owner, revision, edits } of file.operators) {
            const model = models.get(owner);
            check(model && model.revision === revision && !next.has(owner), '干员版本不匹配或重复 ' + owner);
            model.preview(edits);
            const items = new Map();
            for (const edit of edits) {
                const { ref, path, before, k } = model.resolve(edit);
                if (before !== edit.value) items.set(k, { ref, path, before, value: edit.value });
            }
            next.set(owner, items);
        }
        return next;
    }
    return { schema, create, compiler, projected, stamp, pack, unpack, clone, check, key };
})();
