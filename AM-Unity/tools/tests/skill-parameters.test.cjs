'use strict';
const {test} = require('node:test');
const assert = require('node:assert/strict');
const {create,skill} = require('./brush-fixture.cjs');
const {near} = require('./windows-match-fixture.cjs');

// Give one match a private definition. Never mutate the shared catalogue.
function setup(slot, patch) {
    const {m,p,a,u} = create('saria');
    const hero = m.c.heroes.saria;
    const skills = hero.skills.slice();
    skills[slot] = {...skills[slot], ...patch};
    m.c = {...m.c, heroes:{...m.c.heroes, saria:{...hero, skills}}};
    for (const unit of m.players) Object.assign(unit, {bot:false,target:null,dest:null,goal:null,path:null});
    Object.assign(p, {x:0,z:0});
    Object.assign(a, {x:3,z:0,hp:250});
    Object.assign(u, {x:9,z:0});
    return {m,p,a,u};
}

test('Injector healing follows the ally-hit coefficient, including zero and legacy defaults', () => {
    for (const ratio of [undefined, 0, 1, 2.1]) {
        const {m,p,a,u} = setup(0, {healAdRatio:ratio});
        const enemyHp = u.hp, ad = p.ad;
        assert.equal(skill(0, {x:12,z:0}), 'ok');
        for (let i=0;i<10;i++) m.tick(.05);
        near(a.hp, 250 + ad * 1.48 * (ratio ?? 2.1), 'ally healing');
        assert.equal(u.hp, enemyHp);
    }
});

test('Medicine Dispensing reads independent heal and damage ratios without changing the slow', () => {
    for (const [healAdRatio,damageAdRatio] of [[undefined,undefined],[0,1],[1,0],[1.4,2.4]]) {
        const {m,p,a,u} = setup(1, {healAdRatio,damageAdRatio});
        const damage = m.damage, power = 1.48 * p.ad;
        let observed = 0;
        m.damage = function(from,to,n,...args) {
            if (from===p && to===u) observed += n;
            return damage.call(this,from,to,n,...args);
        };
        assert.equal(skill(1,p), 'ok');
        near(observed, power * (damageAdRatio ?? 2.4), 'area damage');
        near(a.hp, 250 + power * (healAdRatio ?? 1.4), 'area heal');
        near(u.slow, 3, 'slow duration');
    }
});

test('Typhon E uses different ratios for a second target and a repeated hit', () => {
    const {m,p,u,v} = create('typhon');
    const hero = m.c.heroes.typhon;
    const skills = hero.skills.slice();
    skills[1] = {...skills[1], secondaryAdRatio:0, repeatAdRatio:0.3};
    m.c = {...m.c, heroes:{...m.c.heroes, typhon:{...hero, skills}}};
    Object.assign(p, {x:0,z:0});
    Object.assign(u, {x:4,z:0});
    Object.assign(v, {x:5,z:0});
    assert.equal(skill(1,p), 'ok');
    const other = m.typhonDouble(p,u);
    assert.equal(other.target.id,v.id);
    near(other.damage, p.ad * 0.2, 'rank five secondary arrow');
    v.x = 30;
    const repeat = m.typhonDouble(p,u);
    assert.equal(repeat.target.id,u.id);
    near(repeat.damage, p.ad * 0.5, 'rank five repeated hit');
});

test('Mlynar cooldowns keep the new rank curve and accept a configured zero', () => {
    const {m,p} = create('mlynar');
    const hero = m.c.heroes.mlynar;
    const skills = hero.skills.slice();
    p.haste = 0;
    near(m.cool23(p,2), 55, 'rank three cooldown');
    skills[2] = {...skills[2], cooldowns:[75,65,0]};
    m.c = {...m.c, heroes:{...m.c.heroes, mlynar:{...hero, skills}}};
    near(m.cool23(p,2), 0, 'zero cooldown');
    delete skills[2].cooldowns;
    near(m.cool23(p,2), 55, 'legacy configuration');
});

test('Every skill and talent has a unique source key within its operator, group and form', () => {
    const {heroes} = require('../../game/lan-config.json');
    function checkGroup(scope, records = [], field = 'key') {
        const keys = new Set();
        for (const record of records) {
            const key = record[field];
            assert.ok(typeof key === 'string' && key.trim(), `${scope}: missing ${field} on ${record.name}`);
            assert.ok(!keys.has(key), `${scope}: duplicate ${key}`);
            keys.add(key);
        }
    }
    for (const [id, hero] of Object.entries(heroes)) {
        checkGroup(id + '/main', hero.skills);
        checkGroup(id + '/talent', hero.talents, 'id');
        checkGroup(id + '/extra', hero.extraSkills);
        if (hero.extraSkill202) checkGroup(id + '/extra202', [hero.extraSkill202]);
        for (const [form, data] of Object.entries(hero.forms1512 ?? {})) {
            checkGroup(id + '/form/' + form, data.skills);
        }
    }
});
