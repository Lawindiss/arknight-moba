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
};

function* leaves(value, prefix = '') {
    if (value && typeof value === 'object' && !Array.isArray(value)) {
        for (const [k, v] of Object.entries(value)) yield* leaves(v, prefix ? prefix + '.' + k : k);
    } else yield [prefix, value];
}

function* rows(def) {
    for (const key of ['skills', 'talents', 'extra'])
        for (const [i, row] of (def[key] ?? []).entries()) yield [key + '[' + i + ']', row];
    if (def.extra202) yield ['extra202', def.extra202];
    for (const [form, list] of Object.entries(def.forms ?? {}))
        for (const [i, row] of list.entries()) yield ['forms.' + form + '[' + i + ']', row];
}

function lookup(term, filter) {
    const fields = new Map();
    if (term === '部署距离') term = 'deployRange';
    const query = term.replace(/^modules\./, '');
    const kind = { 无蓝: 'none', 无蓝条: 'none', 法力: 'mana', 有蓝: 'mana', 血液: 'blood' }[query];
    const synonyms = Object.keys(hints).filter(k => hints[k].split(' ').includes(query));
    function byName(key) {
        return query === '*' || key === query || key.endsWith('.' + query) || key.startsWith(query + '.') ||
            synonyms.includes(key) || (key.startsWith('formRanges.') && synonyms.includes('formRanges')) ||
            (key.startsWith('shared.modeOverrides.') && synonyms.some(k => key.endsWith('.' + k)));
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
        function add(field, source, value, targets, uid) {
            if (filter && filter !== id && filter !== uid) return;
            if (field === 'resourceKind' && kind && kind !== value) return;
            if (!byName(field) && source !== term &&
                !targets.some(t => t === term || (!term.includes('.') && t.endsWith('.' + term)))) return;
            const match = register(field);
            match.count++;
            if (!filter && match.examples.length >= 2) return;
            match.examples.push({ file, uid, source, value, targets: [...new Set(targets)], behaviors: d.behaviors });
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
            for (const [at, row] of rows(d))
                for (const [keyOut, rule] of Object.entries(row.derive ?? {}))
                    if (rule.op === 'base' && rule.from === key) targets.push(at + '.' + keyOut);
            add(field, field, value, targets);
        }
        add('resourceKind', 'resourceKind', d.resourceKind, ['resourceKind']);
        for (const [form, value] of Object.entries(d.formRanges ?? {}))
            add('formRanges.' + form, 'formRanges.' + form, value, ['forms1512.' + form + '.range']);
        for (const [k, v] of leaves(d.shared))
            if (typeof v === 'number' || (Array.isArray(v) && v.every(Number.isFinite)))
                add('shared.' + k, 'shared.' + k, v, [k]);
        for (const [at, row] of rows(d)) {
            const uid = row.skillId ?? row.talentId;
            ids.add(uid);
            const m = row.mechanism;
            const table = m && m.table + '.' + m.part + '.';
            const engine = at.replace(/^extra\[/, 'extraSkills[').replace(/^extra202$/, 'extraSkill202')
                .replace(/^forms\.(\w+)\[/, 'forms1512.$1.skills[');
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
    }
    if (filter && !ids.has(filter)) throw Error('未知干员或技能 / 天赋 ID ' + filter);
    const output = [];
    for (const match of fields.values()) {
        const key = match.field;
        if (!match.count && (filter || !byName(key))) continue;
        const label = hints[key] ?? (key.startsWith('formRanges.') ? hints.formRanges : undefined);
        output.push({ ...match, label });
    }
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
