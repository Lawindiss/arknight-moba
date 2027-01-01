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
