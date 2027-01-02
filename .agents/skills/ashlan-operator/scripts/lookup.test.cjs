'use strict';
const test = require('node:test');
const assert = require('node:assert/strict');
const { lookup, hints } = require('./lookup.cjs');
const { baseLimits, modules } = require('../../../../AM-Unity/game/skills/Catalog.cjs');
const { heroes } = require('../../../../AM-Unity/game/lan-config.json');

const first = (term, id) => lookup(term, id)[0].examples[0];
const examples = (term, id) => lookup(term, id).flatMap(f => f.examples);
const read = (obj, key) => key.replace(/\[(\d+)\]/g, '.$1').split('.').reduce((o, k) => o?.[k], obj);

test('lookup uses the current schema and returns verifiable source and projection paths', () => {
    const catalog = lookup('*');
    const names = new Set(catalog.map(f => f.field));
    for (const k of Object.keys(hints)) assert.ok(names.has(k) || catalog.some(f => f.field.startsWith(k + '.')), k);
    for (const [k, bounds] of Object.entries(baseLimits)) {
        const f = catalog.find(entry => entry.field === 'base.' + k);
        assert.deepEqual(f.limits, bounds);
        assert.equal(f.count, Object.keys(heroes).length);
    }
    for (const [group, keys] of Object.entries(modules))
        for (const k of keys) assert.ok(names.has(group + '.' + k));
    for (const f of catalog) for (const entry of f.examples) {
        const def = require('../../../../' + entry.file);
        assert.deepEqual(read(def, entry.source), entry.value, entry.source);
        const value = entry.value === 'base.range' ? def.base.range : entry.value;
        for (const target of entry.targets)
            assert.deepEqual(read(heroes[def.ownerId], target), value, def.ownerId + ' ' + target);
    }
});

test('base stats, stance ranges, summon deployment, skill range and mode overrides stay separate', () => {
    assert.ok(first('普攻射程', 'mon3tr').targets.includes('mechanics170.medicalRange'));
    assert.ok(first('base.range', 'typhon').targets.includes('skills[0].nearRange'));
    assert.equal(first('形态射程', 'amiya').value, 'base.range');
    assert.ok(first('施法距离', 'kaltsit').targets.includes('mechanics201.pet.deployRange'));
    assert.ok(lookup('生命上限', 'viviana').some(f => f.field === 'shared.modeOverrides.unity.base.hp'));
    assert.equal(first('血液回复', 'duke234').value, heroes.duke234.bloodRegenRatio);
});

test('stable IDs find their actual slot and legacy bindings, including a form and a talent', () => {
    assert.ok(first('前摇', 'chenAbsoluteSlash').targets.includes('mechanics152.r.windup'));
    assert.equal(first('宠物射程', 'kaltsit').source, 'shared.mechanics201.pet.range');
    assert.equal(first('无蓝条').value, 'none');
    assert.equal(lookup('部署距离', 'kaltsit')[0].count, 1);
    assert.ok(lookup('skills[0].range', 'amiya').flatMap(f => f.examples).every(e => e.source.startsWith('skills[0].')));
    assert.equal(first('血液').value, 'blood');
    assert.equal(first('skills[0].nearRange').file, 'AM-Unity/game/skills/operators/typhon.json');
    assert.equal(first('mechanics201.pet.deployRange').source, 'skills[0].modules.targeting.castRange');
    assert.equal(lookup('mechanics152.r.hits')[0].count, 1);
    assert.equal(first('skills[1].modules.damage.bonusAttackDamageRatio', 'ray').uid, 'rayAwareness');
    const sequence = first('段数', 'chenAbsoluteSlash');
    assert.equal(sequence.source, 'skills[2].modules.sequence.tickCount');
    assert.deepEqual(sequence.targets, ['mechanics152.r.hits']);
    assert.equal(first('mechanics152.r.hits', 'chen').source, sequence.source);
    assert.equal(first('unlockLevel', 'amiyaTalentAmiyaForms1512').uid, 'amiyaTalentAmiyaForms1512');
    assert.match(first('*', 'amiyaGuardNight').source, /^forms\.guard\[/);
    assert.throws(() => lookup('hp', 'notRegistered'), /ID/);
    assert.deepEqual(lookup('unknownField'), []);
});

test('all owners round-trip every source and direct target, including sparse mode slots', () => {
    function verifyLayer(node, path, entries) {
        if (node == null) return;
        if (Array.isArray(node) && !node.every(Number.isFinite)) {
            node.forEach((item, i) => verifyLayer(item, path + '[' + i + ']', entries));
        } else if (typeof node === 'object' && !Array.isArray(node)) {
            for (const [key, value] of Object.entries(node))
                if (!['textRules', 'desc', 'textBindings'].includes(key))
                    verifyLayer(value, path + '.' + key, entries);
        } else if (!Array.isArray(node) || node.length) {
            const hit = entries.get('shared.' + path);
            assert.ok(hit, path);
            assert.deepEqual(hit.targets, [path]);
            assert.equal(hit.mode, path.split('.')[1]);
            assert.equal(hit.modeTarget, path.split('.').slice(2).join('.'));
            assert.ok(hit.scope);
        }
    }
    for (const [id, hero] of Object.entries(heroes)) {
        const def = require('../../../../AM-Unity/game/skills/operators/' + id + '.json');
        const hits = examples('*', id);
        const entries = new Map(hits.map(e => [e.source, e]));
        assert.equal(entries.size, hits.length, id);
        for (const e of hits) {
            assert.equal(e.file, 'AM-Unity/game/skills/operators/' + id + '.json');
            assert.deepEqual(read(def, e.source), e.value, e.source);
            for (const t of e.targets)
                assert.deepEqual(read(hero, t), e.value === 'base.range' ? def.base.range : e.value, id + ' ' + t);
            if (e.baseSource) assert.ok(entries.has(e.baseSource), e.baseSource);
            if (e.indexSource) assert.equal(read(def, e.indexSource).length, e.value.length);
            assert.doesNotMatch(e.source, /\.textRules\b|\.textBindings\b|\.desc\b/);
        }
        verifyLayer(def.shared.modeOverrides, 'modeOverrides', entries);
    }
});

test('stable skill IDs include their mode tree, preserve false and reject sibling or unrelated matches', () => {
    const id = 'eyjaVolcano';
    const hits = examples('*', id);
    assert.ok(hits.some(e => e.source === 'skills[2].modules.targeting.castRange'));
    assert.ok(hits.some(e => e.modeTarget === 'skills[2].self' && e.value === false));
    assert.ok(hits.some(e => e.modeTarget === 'skills[2].shape' && e.value === 'line'));
    assert.ok(hits.every(e => e.uid === id && e.file.endsWith('/eyja.json')));
    const tree = examples('springRide', 'eyja');
    assert.ok(tree.some(e => e.modeTarget.endsWith('volcano.maxHits')));
    assert.ok(tree.every(e => e.uid === id && e.mode === 'unity'));
    assert.deepEqual(examples('springRide', id), tree);
    assert.deepEqual(examples('springRide', 'eyjaIgnition'), []);
    assert.deepEqual(examples('springRide', 'chen'), []);
    assert.deepEqual(examples('普攻射程', 'eyja').map(e => e.source), ['base.range']);
    assert.deepEqual(examples('移动速度', 'eyja').map(e => e.source), ['base.speed']);
    assert.deepEqual(examples('护甲', 'eyja').map(e => e.source), ['base.armor']);
    assert.deepEqual(examples('shared.modeOverrides.unity.base', 'crownslayerSmoke'), []);
    assert.deepEqual(examples('textRules'), []);
    assert.deepEqual(examples('autoHeal', 'silence2Initiative').map(e => e.value), [false, true]);
});

test('dot or bracket paths address the source, compiled patch, merged path and individual curve items', () => {
    const id = 'eyjaVolcano', tail = 'springRide.guard.baseDamage';
    const path = 'shared.modeOverrides.unity.skills[2].' + tail;
    const row = first(path, id);
    assert.deepEqual(row.value, heroes.eyja.modeOverrides.unity.skills[2].springRide.guard.baseDamage);
    assert.equal(row.source, path);
    for (const prefix of ['shared.modeOverrides.unity.skills.2.', 'modeOverrides.unity.skills[2].', 'skills[2].', '']) {
        assert.deepEqual(first(prefix + tail, id), row);
        const item = first(prefix + tail + '.1', id);
        assert.equal(item.source, path + '[1]');
        assert.equal(item.value, row.value[1]);
        assert.equal(read(heroes.eyja, item.targets[0]), item.value);
        assert.equal(item.modeTarget, 'skills[2].' + tail + '[1]');
        assert.deepEqual(first(prefix + tail + '[1]', id), item);
    }
    assert.deepEqual(lookup(path + '[3]', id), []);
    assert.equal(first('skills.0.modules.damage.baseDamage.0', 'chen').value, heroes.chen.mechanics152.q.base[0]);
    assert.equal(first('mechanics152.q.base[1]', 'chen').value, heroes.chen.mechanics152.q.base[1]);
    assert.ok(examples('springRide.guard', id).every(e => e.modeTarget.includes('.guard.')));
});

test('slot selectors never pick another slot’s rank, and nested module arrays can be addressed directly', () => {
    const slot = examples('shared.modeOverrides.unity.skills.2', 'crownslayer');
    assert.ok(slot.length > 0);
    assert.ok(slot.every(e => e.uid === 'crownslayerDetonate' && e.modeTarget.startsWith('skills[2].')));
    assert.deepEqual(lookup('shared.modeOverrides.unity.skills.1', 'eyja'), []);
    assert.deepEqual(lookup('springRide.guard.1', 'eyjaVolcano'), []);
    assert.ok(examples('skills.1', 'eyja').every(e => e.uid === 'eyjaLava'));
    const finisher = first('skills.0.finisher.controls.1.slowRatio', 'crownslayerSmoke');
    assert.equal(finisher.source, 'skills[0].modules.special.finisher.controls[1].slowRatio');
    assert.equal(read(heroes.crownslayer, finisher.targets[0]), finisher.value);
    const group = first('placement.group[1][0]', 'swire2');
    assert.equal(group.source, 'skills[1].modules.placement.group[1][0]');
    assert.equal(read(heroes.swire2, group.targets[0]), group.value);
    const rank = first('modeOverrides.unity.skills.0.baseDamage.2', 'crownslayer');
    assert.equal(rank.baseSource, 'skills[0].modules.damage.baseDamage[2]');
});

test('mode aliases resolve through the authored module, engineKeys, mechanism or extra skill', () => {
    const overlay = (term, uid) => examples(term, uid).find(e => e.mode);
    const dash = overlay('施法距离', 'dionysusEcho');
    assert.equal(dash.baseSource, 'skills[0].modules.targeting.castRange');
    assert.equal(dash.modeTarget, 'skills[0].range');
    assert.equal(overlay('额外攻击力加成', 'crownslayerSmoke').modeTarget, 'skills[0].bonusAdRatio');
    const extra = overlay('damage.bonusAttackDamageRatio', 'crownslayerEdge');
    assert.equal(extra.baseSource, 'extra202.modules.damage.bonusAttackDamageRatio');
    assert.equal(extra.modeTarget, 'extraSkill202.bonusAdRatio');
    assert.equal(overlay('基础伤害', 'nearl2RadiantBlade').mode, 'local');
    assert.equal(overlay('冷却', 'nearl2RadiantBlade').modeTarget, 'mechanics167.q.cd');
    assert.equal(overlay('reward', 'nearl2RadiantBlade').mode, 'unity');
    assert.equal(overlay('reward', 'nearl2TalentNearlCharge167').definedBy, 'nearl2RadiantBlade');
    assert.equal(overlay('finalDamage', 'vivianaSwiftSword').baseSource, 'skills[0].mechanism.values.finalDamage');
    assert.deepEqual(lookup('modeOverrides.unity.mechanics196.q.finalDamage', 'vivianaCandle'), []);
});

test('declared dependencies stay in the selected owner, after fields defined by that skill', () => {
    for (const id of Object.keys(heroes)) {
        const def = require('../../../../AM-Unity/game/skills/operators/' + id + '.json');
        const rows = [...def.skills, ...def.talents, ...(def.extra ?? []),
            ...(def.extra202 ? [def.extra202] : []), ...Object.values(def.forms ?? {}).flat()];
        for (const row of rows) {
            const uid = row.skillId ?? row.talentId;
            const hits = examples('*', uid);
            assert.ok(hits.length, uid);
            for (const hit of hits) {
                assert.equal(hit.uid, uid);
                assert.ok(hit.file.endsWith('/' + id + '.json'), uid);
                if (hit.reference) {
                    assert.ok(row.modules.references.includes(hit.reference));
                    const paths = hit.mode ? [hit.modeTarget] : hit.targets;
                    assert.ok(paths.some(p => p === hit.reference || p.startsWith(hit.reference + '.')));
                }
            }
        }
    }
    assert.equal(first('mechanics152.passive.interval', 'chenTalentChen152').reference, 'mechanics152.passive');
    assert.equal(first('base.hp', 'ulpianTalentLineage').reference, 'base.hp');
    assert.equal(first('*', 'amiyaMedicEcho').reference, undefined);
    assert.deepEqual(lookup('mechanics1512.aura.healLow', 'silence2TalentSilenceAura1512'), []);
});

test('the non-standard Nearl shield points to the consumed source, not the unused patch value', () => {
    const stale = first('modeOverrides.nonStandard.mechanics167.r.shield', 'nearl2Landing');
    assert.equal(stale.value, heroes.nearl2.modeOverrides.nonStandard.mechanics167.r.shield);
    assert.match(stale.note, /不参与实际护盾结算/);
    assert.equal(stale.effectiveSource, 'skills[2].mechanism.values.nonStandardShield');
    const active = first('非标准护盾', 'nearl2Landing');
    assert.equal(active.source, stale.effectiveSource);
    assert.equal(active.value, stale.effectiveValue);
    assert.equal(active.value, heroes.nearl2.mechanics167.r.nonStandardShield);
    assert.ok(examples('护盾', 'nearl2Landing').some(e => e.mode === 'nonStandard'));
});

test('healing search separates base amounts, ratios, skill ranks, operator levels and energy tiers', () => {
    const q = first('治疗曲线', 'mon3trOverload');
    assert.equal(q.source, 'skills[0].modules.special.healBase');
    assert.equal(q.scaling, '技能等级');
    assert.deepEqual(first('基础治疗', 'mon3trOverload').value, q.value);
    assert.equal(first('逐级治疗', 'mon3trOverload').source, q.source);
    const levels = first('干员等级治疗', 'mon3trProtocol');
    assert.equal(levels.source, 'skills[2].modules.special.returnHealBase');
    assert.equal(levels.indexSource, 'skills[2].modules.special.returnLevels');
    const entry = examples('治疗曲线', 'mon3trProtocol').find(e => e.scaling === '重构能量');
    assert.equal(entry.indexSource, 'skills[2].modules.special.energyThresholds');
    assert.deepEqual(lookup('技能等级治疗', 'mon3trProtocol'), []);
    assert.equal(first('治疗比例', 'sariaInjector').source, 'skills[0].modules.sustain.healAdRatio');
    assert.equal(first('治疗曲线', 'hellagurTalentHellagur250').scaling, '干员等级');
    assert.equal(first('治疗基础', 'kaltsitTalentKaltsitDoctor201').source, 'shared.mechanics201.doctor.healBase');
    assert.ok(examples('治疗量', 'haruka').some(e => e.source === 'shared.mechanics149y.bubble.healPer'));
    assert.ok(examples('治疗比率', 'mudrockQuake').some(e => e.source === 'skills[1].mechanism.values.heal'));
    assert.deepEqual(lookup('基础治疗', 'mudrockQuake'), []);
});

test('healing lookup follows specific consumers, without classifying all damage or health as healing', () => {
    assert.equal(first('治疗曲线', 'silence2NightLight').source, 'skills[1].modules.damage.baseDamage');
    assert.deepEqual(lookup('治疗', 'chenScabbardStrike'), []);
    assert.equal(first('治疗量', 'amiyaMedicEcho').source, 'skills[1].mechanism.values.medic.base');
    assert.deepEqual(examples('治疗量', 'amiyaMedicMercy').map(e => e.source), ['skills[2].mechanism.values.medic.regen']);
    assert.deepEqual(lookup('治疗', 'amiyaGuardNight'), []);
    assert.ok(examples('治疗', 'silence2Initiative').some(e => e.modeTarget === 'skills[0].autoHeal'));
    assert.ok(examples('治疗量', 'silence2Initiative').every(e => !e.source.includes('autoHeal')));
    assert.ok(examples('治疗', 'mon3trProtocol').every(e => !/HealPerEnergy|healthCost|HealthThreshold/.test(e.source)));
    for (const q of ['治疗', '治疗量', '治疗曲线']) {
        const hits = lookup(q);
        assert.ok(hits.some(h => h.count > 0));
        assert.ok(hits.every(h => h.examples.length <= 2));
    }
});
