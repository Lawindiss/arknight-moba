'use strict';
// Query only this checkout's reviewed catalog. No evaluation of JSON, behavior or VM scripts.
const fs = require('node:fs');
const path = require('node:path');
const dir = path.resolve(__dirname, '../../../../AM-Unity/game/skills');
const { baseLimits, modules, aliases } = require(path.join(dir, 'Catalog.cjs'));

// Search hints only. The live schema, examples, constraints and engine keys come from the checkout.
const hints = {
    'base.hp': '生命上限 生命值 血量 血量上限 最大生命',
    'base.hpPer': '生命成长 每级生命 血量成长',
    'base.mp': '法力上限 蓝量 蓝量上限 血液上限 资源上限',
    'base.mpPer': '法力成长 蓝量成长 血液成长',
    'base.mpRegen': '每秒回蓝 法力回复 资源回复',
    'base.ad': '攻击力 基础攻击力 物理攻击',
    'base.adPer': '攻击力成长 每级攻击力',
    'base.ap': '技艺强度 源石技艺强度 法强',
    'base.armor': '护甲 物理防御', 'base.armorPer': '护甲成长',
    'base.mr': '法术抗性 法抗 魔抗', 'base.mrPer': '法抗成长 魔抗成长',
    'base.as': '攻击速度 攻速 每秒普攻次数', 'base.asPer': '攻速成长',
    'base.speed': '移速 移动速度', 'base.haste': '技能急速',
    'base.range': '攻击范围 普攻射程 普攻距离 普攻范围 攻击距离',
    'base.level': '目录等级', resourceKind: '资源类型 法力 有蓝 无蓝 无蓝条 血液',
    'shared.bloodRegenRatio': '血液回复', formRanges: '形态射程 形态普攻距离',
    'targeting.castRange': '施法距离 施法范围 技能射程',
    'shared.mechanics201.pet.range': '宠物射程 宠物普攻距离 召唤物射程',
    'targeting.width': '宽度', 'targeting.radius': '半径', 'targeting.maxTargets': '目标上限',
    'timing.cooldown': '冷却 固定冷却', 'timing.cooldowns': '冷却 逐级冷却',
    'timing.duration': '持续时间', 'timing.windup': '前摇', 'timing.interval': '间隔',
    'sequence.tickCount': '段数 连斩次数', 'sequence.interval': '段间隔 间隔',
    'sequence.windup': '前摇', 'sequence.duration': '持续时间', 'damage.finalWeight': '末段权重 最后一击权重',
    'cost.manaCost': '法力消耗 蓝耗', 'cost.manaRanks': '逐级蓝耗 逐级法力消耗',
    'cost.blood': '血液消耗', 'cost.maxCharges': '充能上限',
    'damage.baseDamage': '基础伤害', 'damage.attackDamageRatio': '攻击力加成 总攻击力加成',
    'damage.bonusAttackDamageRatio': '额外攻击力加成', 'damage.abilityPowerRatio': '法强加成 技艺强度加成',
    'control.stunDuration': '眩晕 眩晕时长', 'control.slowRatio': '减速比例',
    'sustain.baseHeal': '基础治疗', 'sustain.baseShield': '基础护盾',
    'stacks.maxStacks': '层数上限 最大层数', 'movement.dashDistance': '位移距离 冲刺距离',
    'projectile.projectileSpeed': '弹道速度 弹速', 'summon.summonRange': '召唤物射程',
    'mechanism.values.shield': '护盾',
    'mechanism.values.nonStandardShield': '非标准护盾 非标准模式护盾 护盾',
};

// LocalMatch.js.txt applies local, then nonStandard when applicable. SpringRules.cs
// adds unity last. Targets always refer to the catalog, not to a merged match.
const modeScopes = {
    local: 'LocalMatch.js.txt 调用 ashSoloBalance123 的对局',
    nonStandard: '应用 local 层后且 balanceP0 为假的对局',
    unity: 'SpringRules.cs 启用 unitySkills256 后应用的 Unity 层',
};
const dotted = s => s.replace(/\[(\d+)\]/g, '.$1');
const uidOf = row => row.skillId ?? row.talentId;
const enginePath = at => at.replace(/^extra\[/, 'extraSkills[').replace(/^extra202$/, 'extraSkill202')
    .replace(/^forms\.(\w+)\[/, 'forms1512.$1.skills[');

function* leaves(value, prefix = '', mode = false) {
    if (mode && Array.isArray(value) && value.some(v => v && typeof v === 'object')) {
        // Empty slots and null placeholders do not change the skill at that index.
        for (const [i, v] of value.entries())
            if (v != null) yield* leaves(v, prefix + '[' + i + ']', true);
    } else if (value && typeof value === 'object' && !Array.isArray(value)) {
        for (const [k, v] of Object.entries(value)) {
            if (mode && ['textRules', 'textBindings', 'desc'].includes(k)) continue;
            yield* leaves(v, prefix ? prefix + '.' + k : k, mode);
        }
    } else yield [prefix, value];
}

function* rows(def) {
    for (const key of ['skills', 'talents', 'extra'])
        for (const [i, row] of (def[key] ?? []).entries()) yield [key + '[' + i + ']', row];
    if (def.extra202) yield ['extra202', def.extra202];
    for (const [form, list] of Object.entries(def.forms ?? {}))
        for (const [i, row] of list.entries()) yield ['forms.' + form + '[' + i + ']', row];
}

// A heal may be stored in a shared table, in a mechanism, or even in a
// general damage module. Only the specific consumers below repurpose a key.
function healing(uid, field, value, targets) {
    const key = field.split('.').at(-1);
    const skill = '技能等级', hero = '干员等级';
    const base = '基础治疗', ratio = '治疗比率', growth = '治疗成长';
    let meaning, scaling, indexSource;
    if (uid === 'mon3trProtocol' && key === 'returnHealBase') {
        meaning = base;
        scaling = hero;
        indexSource = 'returnLevels';
    } else if (uid === 'mon3trProtocol' && key === 'enterHealRatios') {
        meaning = ratio;
        scaling = '重构能量';
        indexSource = 'energyThresholds';
    } else if (uid === 'mon3trProtocol' && ['returnBonusHealthRatio', 'returnApRatio'].includes(key)) {
        meaning = ratio;
    } else if (uid === 'silence2NightLight' && field.startsWith('damage.')) {
        if (key === 'baseDamage') meaning = base;
        if (['attackDamageRatio', 'abilityPowerRatio'].includes(key)) meaning = ratio;
    } else if (targets.includes('mechanics1512.e.medic.base')) {
        meaning = base;
    } else if (targets.some(t => /^mechanics1512\.e\.medic\.(ad|ap)$/.test(t)) ||
        ['mechanism.values.medic.regen', 'shared.mechanics149y.bubble.ap'].includes(field) ||
        (uid === 'mon3trReconstruction' && ['regenBonusHealthRatio', 'regenApRatio'].includes(key)) ||
        (uid === 'harukaFeather' && key === 'abilityPowerRatio') ||
        (uid === 'theresisProtection' && key === 'allyRestoreRatio') ||
        (uid === 'zuoleSwiftSlash' && key === 'missingHealthRatio')) {
        meaning = ratio;
    } else if (['sariaInjector', 'sariaDispensing'].includes(uid) && ['ratioGrowth', 'healAdRatio'].includes(key)) {
        meaning = key === 'ratioGrowth' ? growth : ratio;
        scaling = skill;
    } else if (['healPer', 'healPerLevel', 'healMaxHealthRatioGrowth', 'healMaxLevel'].includes(key)) {
        meaning = growth;
        scaling = hero;
    } else if (['healLow', 'healHigh'].includes(key)) {
        meaning = ratio;
        scaling = hero;
    } else if (['baseHeal', 'healBase', 'monsterHeal', 'minHeal'].includes(key) ||
        field === 'shared.mechanics149y.bubble.heal' ||
        (key === 'heal' && ['bagpipeCharge', 'harukaFeather', 'surtrFlameSword'].includes(uid))) {
        meaning = base;
    } else if (/[Hh]eal(?!th)/.test(key)) {
        // Health, weapon recovery, mana regeneration and energy conversion are not healing amounts.
        if (/HealPerEnergy$/.test(key)) return;
        if (/Interval|Targets|Cap|Threshold|^autoHeal$/.test(key)) meaning = '治疗条件';
        else if (/Multiplier|BonusStep|PerStack|^healing$|^fullHeal$|^healDecay$/.test(key)) meaning = '治疗修正';
        else meaning = ratio;
    }
    if (!meaning) return;
    if (!scaling && Array.isArray(value)) scaling = skill;
    return { meaning, scaling, indexSource };
}

function matchesHealing(q, info) {
    if (!info) return false;
    const { meaning, scaling } = info;
    if (q === '治疗') return true;
    if (q === '治疗量') return meaning !== '治疗条件';
    if (/^(基础治疗量?|治疗基础值?)$/.test(q)) return meaning === '基础治疗';
    if (/^治疗(比率|比例|倍率|系数)$/.test(q)) return meaning === '治疗比率';
    if (/^治疗量?(曲线|成长)$/.test(q)) return !!scaling;
    if (/^(逐级|技能等级|按技能等级)治疗量?$/.test(q)) return scaling === '技能等级';
    if (/^(干员等级|按干员等级|干员每级)治疗量?$/.test(q)) return scaling === '干员等级';
    return false;
}

function lookup(term, filter) {
    const fields = new Map();
    if (term === '部署距离') term = 'deployRange';
    const query = dotted(term).replace(/^modules\./, '');
    const indexed = /^(.*)\.(0|[1-9]\d*)$/.exec(query);
    const kind = { 无蓝: 'none', 无蓝条: 'none', 法力: 'mana', 有蓝: 'mana', 血液: 'blood' }[query];
    const synonyms = Object.keys(hints).filter(k => hints[k].split(' ').includes(query));
    function byName(field) {
        const key = dotted(field);
        return query === '*' || key === query || key.endsWith('.' + query) || key.startsWith(query + '.') ||
            synonyms.includes(key) || (key.startsWith('formRanges.') && synonyms.includes('formRanges'));
    }
    function register(field) {
        if (!fields.has(field)) fields.set(field, { field, count: 0, examples: [] });
        return fields.get(field);
    }
    for (const [key, limits] of Object.entries(baseLimits)) register('base.' + key).limits = limits;
    for (const [group, keys] of Object.entries(modules)) for (const k of keys) register(group + '.' + k);
    const ids = new Set();
    for (const name of fs.readdirSync(path.join(dir, 'operators')).sort()) {
        if (!name.endsWith('.json')) continue;
        const d = JSON.parse(fs.readFileSync(path.join(dir, 'operators', name), 'utf8'));
        const id = d.ownerId;
        const file = 'AM-Unity/game/skills/operators/' + name;
        ids.add(id);
        const bindings = new Map(), slots = new Map();
        const records = [...rows(d)];
        const selected = records.find(([, row]) => uidOf(row) === filter)?.[1];
        if (filter && filter !== id && !selected) continue;
        const refs = selected?.modules?.references ?? [];
        function add(field, source, value, targets, uid, layer) {
            // Keep the reverse index independent of the query and the example limit.
            if (!layer && d.shared?.modeOverrides)
                for (const target of targets) bindings.set(target, { uid, field, source, value });
            if (field === 'resourceKind' && kind && kind !== value) return;
            const origin = layer && bindings.get(layer.modeTarget);
            const semantic = origin?.field ?? field;
            const direct = layer ? [layer.modeTarget] : targets;
            const heal = healing(uid, semantic, value, direct);
            // A form or talent may declare a dependency on another record.
            // Show that path separately. A reference does not prove a runtime read.
            const referenced = filter && filter !== id && filter !== uid;
            const reference = referenced && refs.find(r => direct.some(t => t === r || t.startsWith(r + '.')));
            if (referenced && !reference) return;
            function matches() {
                if (matchesHealing(query, heal) || byName(field)) return true;
                if (dotted(source) === query || (query.includes('.') && dotted(source).startsWith(query + '.'))) return true;
                if (targets.some(t => dotted(t) === query || (!query.includes('.') && t.endsWith('.' + query)))) return true;
                if (!layer) return false;
                if (('.' + dotted(field) + '.').includes('.' + query + '.')) return true;
                if (origin) return byName(origin.field);
                // A mode-only nested damage key may have a standard module name.
                // A summoned unit's range or speed never inherits base.* hints.
                return synonyms.some(k => Object.hasOwn(modules, k.split('.')[0]) &&
                    field.endsWith(k.slice(k.lastIndexOf('.'))));
            }
            if (!matches()) {
                if (!Array.isArray(value)) return;
                if (!layer && value.some(v => v && typeof v === 'object')) {
                    // Preserve the original module array for '*' and whole-field queries.
                    for (const [suffix, item] of leaves(value, '', true))
                        add(field + suffix, source + suffix, item, targets.map(t => t + suffix), uid);
                    return;
                }
                // Only index a complete curve path. A selector ending in skills[2]
                // must not pick index 2 of every curve in the other two slots.
                if (!indexed || !value.every(Number.isFinite) || Number(indexed[2]) >= value.length) return;
                const paths = [field, source, ...targets];
                if (origin) paths.push(origin.field);
                if (!paths.some(p => dotted(p) === indexed[1] || dotted(p).endsWith('.' + indexed[1]))) return;
                const index = '[' + indexed[2] + ']';
                source += index;
                field += index;
                targets = targets.map(t => t + index);
                value = value[Number(indexed[2])];
                if (layer) layer = {
                    ...layer, modeTarget: layer.modeTarget + index,
                    baseSource: Array.isArray(origin?.value) && Number(indexed[2]) < origin.value.length
                        ? origin.source + index : undefined,
                };
            }
            const match = register(field);
            if (matchesHealing(query, heal)) match.label = '治疗';
            if (layer && hints[semantic]) match.label = hints[semantic];
            if (layer && semantic.startsWith('base.')) match.limits = baseLimits[semantic.slice(5)];
            match.count++;
            if (!filter && match.examples.length >= 2) return;
            const example = { file, uid, source, value, targets: [...new Set(targets)], behaviors: d.behaviors, ...layer };
            if (referenced) {
                example.reference = reference;
                if (uid) example.definedBy = uid;
                example.uid = filter;
            }
            if (heal) {
                example.meaning = heal.meaning;
                if (heal.scaling) example.scaling = heal.scaling;
                if (heal.indexSource) example.indexSource = source.slice(0, source.lastIndexOf('.') + 1) + heal.indexSource;
            }
            if (id === 'nearl2' && (layer?.modeTarget === 'mechanics167.r.shield' ||
                targets.includes('mechanics167.r.shield') || targets.includes('mechanics167.r.nonStandardShield'))) {
                const active = bindings.get('mechanics167.r.nonStandardShield');
                example.note = 'NearlAndWang.js 按 balanceP0 分支。标准护盾读取 mechanics167.r.shield，' +
                    '非标准护盾读取 mechanics167.r.nonStandardShield。';
                if (layer?.mode === 'nonStandard' && active) {
                    example.note += '该覆盖值不参与实际护盾结算，请修改 ' + active.source + '。';
                    example.effectiveSource = active.source;
                    example.effectiveValue = active.value;
                }
            }
            match.examples.push(example);
        }
        for (const [key, value] of Object.entries(d.base)) {
            const field = 'base.' + key, targets = [field];
            if (key === 'range') targets.push('range');
            for (const [target, from] of Object.entries(d.baseBindings ?? {})) {
                if (from === '*') targets.push(target + '.' + key);
                if (from === key) targets.push(target);
            }
            for (const [form, range] of Object.entries(d.formRanges ?? {}))
                if (range === field) targets.push('forms1512.' + form + '.range');
            for (const [at, row] of records)
                for (const [keyOut, rule] of Object.entries(row.derive ?? {}))
                    if (rule.op === 'base' && rule.from === key) targets.push(at + '.' + keyOut);
            add(field, field, value, targets);
        }
        add('resourceKind', 'resourceKind', d.resourceKind, ['resourceKind']);
        for (const [form, value] of Object.entries(d.formRanges ?? {}))
            add('formRanges.' + form, 'formRanges.' + form, value, ['forms1512.' + form + '.range']);
        const { modeOverrides, ...shared } = d.shared ?? {};
        for (const [k, v] of leaves(shared))
            if (typeof v === 'number' || (Array.isArray(v) && v.every(Number.isFinite)))
                add('shared.' + k, 'shared.' + k, v, [k]);
        for (const [at, row] of records) {
            const uid = uidOf(row);
            ids.add(uid);
            const m = row.mechanism;
            const table = m && m.table + '.' + m.part + '.';
            const engine = enginePath(at);
            slots.set(engine + '.', uid);
            if (table) slots.set(table, uid);
            for (const [key, value] of leaves(row.modules)) {
                if (key === 'references') continue;
                const [group, field, ...rest] = key.split('.');
                const targets = [];
                for (const [dest, from] of Object.entries(m?.bind ?? {}))
                    if (key === from || key.startsWith(from + '.')) targets.push(table + dest + key.slice(from.length));
                if (group === 'sequence') {
                    if (row.sequenceOutput !== false) targets.push(engine + '.' + key);
                } else if (!targets.length) {
                    const output = group === 'placement' ? key : [row.engineKeys?.[field] ?? aliases[field] ?? field, ...rest].join('.');
                    targets.push(engine + '.' + output);
                }
                for (const [dest, from] of Object.entries(row.sharedBindings ?? {}))
                    if (key === from) targets.push(dest);
                add(key, at + '.modules.' + key, value, targets, uid);
            }
            if (m) for (const [key, value] of leaves(m.values))
                add('mechanism.values.' + key, at + '.mechanism.values.' + key, value, [table + key], uid);
        }
        for (const [mode, patch] of Object.entries(modeOverrides ?? {})) {
            for (const [key, value] of leaves(patch, '', true)) {
                if (value == null || (Array.isArray(value) && (!value.length || !value.every(Number.isFinite)))) continue;
                const binding = bindings.get(key);
                const uid = binding?.uid ?? [...slots].find(([prefix]) => key.startsWith(prefix))?.[1];
                const target = 'modeOverrides.' + mode + '.' + key;
                const source = 'shared.' + target;
                add(source, source, value, [target], uid, {
                    mode, modeTarget: key, scope: modeScopes[mode] ?? '须核查对应模式加载入口',
                    baseSource: binding?.source,
                });
            }
        }
    }
    if (filter && !ids.has(filter)) throw Error('未知干员或技能 / 天赋 ID ' + filter);
    const output = [];
    const directFirst = (a, b) => Number(!!a.reference) - Number(!!b.reference);
    for (const match of fields.values()) {
        const key = match.field;
        if (!match.count && (filter || !byName(key))) continue;
        if (filter) match.examples.sort(directFirst);
        const label = match.label ?? hints[key] ?? (key.startsWith('formRanges.') ? hints.formRanges : undefined);
        output.push({ ...match, label });
    }
    if (filter) output.sort((a, b) => directFirst(a.examples[0], b.examples[0]));
    return output;
}

if (require.main === module) {
    const [term, filter, ...extra] = process.argv.slice(2);
    try {
        if (!term || extra.length) throw Error('用法：node lookup.cjs <中文含义|字段路径|模块名|*> [ownerId|skillId|talentId]');
        const matches = lookup(term, filter);
        if (!matches.length) throw Error('未匹配。先查模块名、英文字段或 *，再核对 references/fields.md 和实际结算。');
        console.log(JSON.stringify(matches, null, 2));
    } catch (error) {
        console.error(error.message);
        process.exitCode = 1;
    }
}
module.exports = { lookup, hints };
