'use strict';
const test = require('node:test');
const assert = require('node:assert/strict');
const { lookup, hints } = require('./lookup.cjs');
const { baseLimits, modules } = require('../../../../AM-Unity/game/skills/Catalog.cjs');
const { heroes } = require('../../../../AM-Unity/game/lan-config.json');

const first = (term, id) => lookup(term, id)[0].examples[0];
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
