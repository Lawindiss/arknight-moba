'use strict';

const {test} = require('node:test');
const assert = require('node:assert/strict');
const {create, skill} = require('./brush-fixture.cjs');
const {near} = require('./windows-match-fixture.cjs');

// Override only this match. Other cases still start from the shipped catalogue.
function setup(id, configure) {
    const fixture = create(id);
    const {m, p, u} = fixture;
    const hero = structuredClone(m.c.heroes[id]);
    configure(hero);
    m.c = {...m.c, heroes:{...m.c.heroes, [id]:hero}};
    for (const h of m.players) {
        Object.assign(h, {bot:false, target:null, dest:null, goal:null, path:null});
    }
    Object.assign(p, {x:0, z:0, cd:0});
    Object.assign(u, {x:4, z:0});
    function advance(ticks) {
        for (let i=0; i<ticks; i++) m.tick(.05);
    }
    const events = type => m.events.filter(e => e.from === p.id && e.type === type);
    return {...fixture, hero, advance, events};
}

test('Ines deploys a configured sentry and can refund charge time without healing', () => {
    const {m, p} = setup('ines', h => {
        Object.assign(h.skills[0], {radius:2, cooldowns:[6,5,4,3,2]});
        Object.assign(h.talents[1], {baseHealth:137, ownerHealthRatio:0, healMaxHealthRatio:0});
        h.pickupQCooldownRefund195 = .5;
    });
    assert.equal(skill(0, {x:8,z:0}), 'ok');
    const [sentry] = m.sentries149(p);
    assert.equal(sentry.maxHp, 137);
    assert.equal(sentry.radius149, 2);
    near(p.ines149.recharge, 2, 'rank five recharge');
    p.hp = 80;
    assert.ok(m.pickSentry149(p, sentry));
    near(p.ines149.recharge, 1, 'refund on pickup');
    assert.equal(p.hp, 80);
});

test('Eyja team attack, spell power and basic attack scale independently', () => {
    const {m, p, hero} = setup('eyja', h => {
        Object.assign(h.talents[0], {attackBonus:0, skillPowerRatio:.5, basicPowerRatio:0});
    });
    m.stats(p);
    const base = p.ad;
    p.ap = 100;
    near(m.artsPower160(p), m.artsBase160(p) + 50, 'spell AP contribution');
    near(m.artsAttack160(p), m.artsBase160(p), 'zero basic AP contribution');
    hero.talents[0].attackBonus = .15;
    m.stats(p);
    near(p.ad, base * 1.15, 'team attack');
});

test('Saria survival threshold and healing refund accept independent zero bonuses', () => {
    const {m, p, hero} = setup('saria', h => {
        Object.assign(h.talents[0], {delay:100, attackBonus:.3, armorBonus:0, refundDuration:0});
    });
    m.stats(p);
    const {armor, ad} = p;
    hero.talents[0].delay = m.t;
    m.stats(p);
    near(p.ad, ad * 1.3, 'survival attack');
    near(p.armor, armor, 'unchanged armor');
    p.skillCd[2] = 10;
    assert.ok(m.sariaReduce1511(p));
    near(p.skillCd[2], 10, 'zero cooldown refund');
});

test('Ascalon poison ticks on the configured interval and expires with its slow', () => {
    const {m, p, u, advance, events} = setup('ascln', h => {
        Object.assign(h.talents[0], {slowRatio:.15, interval:.1, duration:.6});
    });
    assert.ok(m.attack(p, u));
    advance(7);
    near(u.slowPct23, .15, 'slow');
    const hits = events('hit').filter(e => e.to === u.id);
    assert.equal(hits.length, 3);
    near(hits[1].time - hits[0].time, .1, 'first poison tick');
    near(hits[2].time - hits[1].time, .1, 'subsequent tick');
    advance(10);
    assert.ok(!u.ascDot154?.[p.id]);
    assert.ok(!(u.slow > 0));
});

test('Exusiai enemy covenant applies both reductions and breaks at the configured distance', () => {
    const {p, u, advance} = setup('exusiai', h => {
        Object.assign(h.skills[1], {breakDistance:6, enemyAttackReduction:0, enemyAttackSpeedReduction:.4});
    });
    assert.equal(skill(1, u), 'ok');
    assert.equal(u.exuSteal51.source169, p.id);
    near(u.exuSteal51.adPct, 0, 'attack reduction');
    near(u.exuSteal51.asPct, .4, 'attack speed reduction');
    u.x = 7;
    advance(1);
    assert.ok(!u.exuSteal51);
});

test('Swire pays the Q price and locks the R firing schedule at cast time', () => {
    const {m, p, u, advance, events, hero} = setup('swire2', h => {
        h.mechanics158.q.coinCost = 0;
        Object.assign(h.mechanics158.r, {windup:.15, coinInterval:.1, recovery:.2});
    });
    p.hp = 50;
    assert.equal(skill(0, p), 'ok');
    advance(4);
    assert.ok(p.hp > 50);
    assert.equal(p.swire158.coins, 3);
    const start = m.t;
    assert.equal(skill(2, u), 'ok');
    hero.mechanics158.r.coinInterval = .5;
    advance(7);
    const shots = events('swire158').filter(e => e.action === 'shot');
    assert.equal(shots.length, 3);
    for (let i=0; i<shots.length; i++) near(shots[i].time - start, .15 + i*.1, 'coin ' + i);
    assert.equal(p.swire158.coins, 0);
});

test('Dusk Q schedules one impact for every offset, including a third segment', () => {
    const {m, p, u, advance, events} = setup('dusk', h => {
        h.mechanics1517.q.segmentOffsets = [0,.05,.14];
    });
    assert.equal(skill(0, p), 'ok');
    assert.ok(m.attack(p, u));
    advance(9);
    const strikes = events('dusk1517').filter(e => e.action === 'qHit');
    assert.deepEqual(Array.from(strikes, e => e.segment), [0,1,2]);
    near(strikes[2].time - strikes[0].time, .15, 'first 50ms tick after the final offset');
});

test('Wang refresh and automatic black stone recovery share the stock cap', () => {
    const {m, p, u, advance} = setup('wang', h => {
        Object.assign(h.mechanics167.black, {stock:2, period:.3});
        h.skills[0].cd = 0;
    });
    m.refreshSkills1512(p);
    assert.equal(p.wang167.black, 2);
    assert.equal(skill(0, u), 'ok');
    assert.equal(p.wang167.black, 1);
    near(p.wangPlaceQ167, m.t, 'zero placement delay');
    advance(5);
    assert.equal(p.wang167.black, 1);
    advance(1);
    assert.equal(p.wang167.black, 2);
    assert.equal(p.wang167.nextBlack, 0);
});

test('Nearl unlocks the permanent reward once at the configured threshold', () => {
    const {m, p, u} = setup('nearl2', h => {
        Object.assign(h.mechanics167.q, {heroCharge:3, threshold:6, reward:25});
    });
    const base = p.ad;
    m.nearlCharge167(p, u);
    assert.equal(p.nearl167.charge, 3);
    assert.equal(p.nearl167.unlocked, false);
    m.nearlCharge167(p, u);
    assert.equal(p.nearl167.unlocked, true);
    m.nearlCharge167(p, u);
    near(p.ad - base, 25, 'permanent attack reward');
});

test('Mon3tr deploys a body with independent health, aura and recall settings', () => {
    const {m, p, advance} = setup('mon3tr', h => {
        Object.assign(h.mechanics170, {bodyHP:.25, bodyDecay:0, recallRefund:1});
        Object.assign(h.skills[1], {attackBonus:.1, attackBonusPerRank:0, resistBonus:[1,2,3,4,5]});
    });
    const {armor, ad} = p;
    assert.equal(skill(1, p), 'ok');
    advance(6);
    const body = m.units.find(a => a.id === p.mon3tr170.body);
    near(body.hp, p.maxHp * .25, 'zero body decay');
    near(p.ad, ad * 1.1, 'aura applied once');
    near(p.armor, armor + 5, 'rank five resistance');
    assert.equal(skill(1, p), 'ok');
    assert.equal(body.alive, false);
    assert.equal(p.mon3tr170.medCd[1], 0);
});

test('Mon3tr selects the entry tier, then pays meltdown costs and cooldowns', () => {
    const {m, p, u, advance} = setup('mon3tr', h => {
        Object.assign(h.skills[2], {
            maxHealthBonuses:[.01,.02,.03,.04], enterDuration:.125, enterHealRatios:[0,0,0,0],
            energyPerSecond:0, healthCostPerSecond:0, heroEnergyRatio:0
        });
        Object.assign(h.skills[0], {energyCost:7, meltdownCooldowns:[9,8,7,6,5]});
    });
    p.hp = 200;
    const max = p.maxHp;
    assert.equal(skill(2, p), 'ok');
    assert.equal(p.maxHp, Math.round(max * 1.04));
    near(p.hp, 200, 'zero entry heal');
    near(p.mon3tr170.transitionUntil188 - m.t, .125, 'transition');
    advance(4);
    near(p.mon3tr170.energy, 100, 'zero passive energy drain');
    assert.equal(skill(0, u), 'ok');
    near(p.mon3tr170.energy, 93, 'bite cost');
    near(p.mon3tr170.meltQ, 5, 'meltdown rank five cooldown');
});

test('Gladiia R uses the configured pulse offsets, with no initial root or pulse pull', () => {
    const {p, u, advance, events} = setup('gladiia', h => {
        Object.assign(h.mechanics171.r, {windup:.1, pulseTimes:[.1,.3], duration:.4, initialRoot:0});
        h.mechanics171.r.pulsePull.distance = 0;
    });
    assert.equal(skill(2, u), 'ok');
    u.x = 5.5;
    advance(3);
    assert.ok(!(u.root23 > 0));
    advance(6);
    const pulses = events('gladiia171').filter(e => e.stage === 'rPulse');
    assert.equal(pulses.length, 2);
    near(pulses[1].time - pulses[0].time, .2, 'pulse interval');
    near(u.x, 5.5, 'no pulse pull');
    advance(2);
    assert.equal(p.gladiiaState171.r, null);
});
