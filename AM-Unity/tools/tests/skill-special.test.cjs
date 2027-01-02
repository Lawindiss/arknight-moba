'use strict';

const {test} = require('node:test');
const assert = require('node:assert/strict');
const {create} = require('./brush-fixture.cjs');
const {near} = require('./windows-match-fixture.cjs');
const {compileOperator} = require('../../game/skills/Catalog.cjs');

// Exercise the authoring file, its projection and the actual Windows rules.
// A change belongs to this match only, including all nested arrays.
function setup(id, edit) {
    const ctx = create(id);
    const {m,p,u,a} = ctx;
    const definition = structuredClone(require('../../game/skills/operators/' + id + '.json'));
    edit(definition);
    const hero = compileOperator(definition, m.c.heroes[id]);
    m.c = {...m.c, heroes:{...m.c.heroes, [id]:hero}};
    for (const unit of m.players)
        Object.assign(unit, {bot:false, target:null, dest:null, goal:null, path:null});
    Object.assign(p, {x:0,z:0});
    Object.assign(u, {x:4,z:0});
    Object.assign(a, {x:1,z:-3});
    return ctx;
}

function advance(m, ticks) {
    for (let i=0;i<ticks;i++) m.tick(.05);
}

test('A blood column uses its health threshold and restores the caster when possession ends', () => {
    const {m,p,u} = setup('duke234', def => {
        const r = def.skills[2].modules;
        r.special.targetHealthPercent.fill(90);
        r.special.possessionHealthRatio.fill(.3);
        r.special.possessionDuration = .5;
        r.special.returnImmunityDuration = .2;
        r.damage.baseDamage.fill(10000);
    });
    const start = m.t, hp = p.hp, maxHp = u.maxHp;
    u.hp = maxHp * .95;
    assert.equal(m.skill(p,2,u), false);
    u.hp = maxHp * .8;
    assert.equal(m.skill(p,2,u), true);
    advance(m,8);
    assert.equal(u.alive, false);
    assert.equal(p.hero, u.hero);
    assert.equal(p.hp, Math.round(maxHp * .3));
    near(p.court234.body.until, start + .35 + .5, 'windup then possession');
    assert.equal(p.skillLv[2], 0);
    advance(m,10);
    assert.equal(p.hero, 'duke234');
    assert.equal(p.court234.body, null);
    assert.equal(p.hp, hp);
    near(p.court234.immune, start + .35 + .5 + .2, 'immunity after return');
});

test('Blood shortage uses maximum health and the lethal guard has an independent threshold', () => {
    const {m,p} = setup('duke234', def => {
        def.skills[0].modules.cost.blood.fill(20);
        Object.assign(def.talents[1].modules.special, {
            missingBloodHealthRatio:.001, guardMinBlood:12, guardDuration:.4
        });
    });
    p.mp = 15;
    const before = p.hp;
    assert.equal(m.skill(p,0,p), true);
    assert.equal(p.mp, 0);
    assert.equal(p.hp, before - Math.ceil(5 * p.maxHp * .001));
    p.mp = 11;
    assert.equal(m.dukeProtect234(p,p.hp), false);
    p.mp = 12;
    assert.equal(m.dukeProtect234(p,p.hp), true);
    assert.equal(p.mp, 0);
    near(p.court234.immune, m.t + .4, 'guard duration');
});

test('Forced summons obey their cap, zero additional blood cost, lifetime and recharge', () => {
    const {m,p} = setup('duke234', def => {
        const e = def.skills[1].modules;
        e.cost.forceBlood = 0;
        e.cost.blood.fill(13);
        e.timing.cooldowns.fill(1);
        e.special.forceSummonCount.fill(2);
        Object.assign(e.summon, {summonCap:1, summonDuration:.55, summonHealthRatio:0});
        Object.assign(e.special, {summonHealth:340, summonHealthPerRank:0, summonHealthAbilityPowerRatio:0});
    });
    const blood = p.mp, charges = p.court234.charges;
    assert.equal(m.skill(p,1,p), true);
    assert.equal(p.mp, blood - 13);
    assert.equal(p.court234.charges, charges - 1);
    assert.equal(m.bloodCourt234.pets.length, 1);
    const pet = m.bloodCourt234.pets[0];
    assert.equal(pet.maxHp, 340);
    advance(m,5);
    assert.equal(pet.alive, true);
    assert.equal(m.skill(p,1,p), false);
    advance(m,7);
    assert.equal(pet.alive, false);
    assert.equal(p.court234.charges, charges - 1);
    advance(m,9);
    assert.equal(p.court234.charges, charges);
});

test('Wisadel shadows inherit configured stats and reserve ammo keeps fractional rounds', () => {
    const {m,p,u} = setup('wisdel', def => {
        const q = def.skills[0].modules;
        q.timing.duration = .45;
        Object.assign(q.summon, {summonCap:1, summonHealthRatio:.38});
        Object.assign(q.special, {summonRangeRatio:.73, summonAttackSpeedRatio:.63});
        def.skills[2].modules.cost.ammoCap = 2;
        Object.assign(def.skills[2].modules.special, {
            minorKillQuarters:2, majorKillQuarters:7, cooldownMultipliers:[1,1,0]
        });
    });
    const point = {x:2,z:0};
    assert.equal(m.skill(p,0,point), true);
    assert.equal(m.skill(p,0,point), false);
    const shadow = m.ewShadows195(p)[0];
    near(shadow.maxHp, .38 * p.maxHp, 'summon HP');
    near(shadow.range, .73 * p.range, 'summon range');
    near(shadow.as, .63 * p.as, 'summon attack speed');
    m.ewReserveKill195(p,{kind:'minion'},'kill');
    assert.equal(p.ew195.reserveQuarters, 2);
    assert.equal(m.skill(p,2,p), false);
    m.ewReserveKill195(p,u,'kill');
    assert.equal(p.ew195.reserveQuarters, 8);
    assert.equal(m.skill(p,2,p), true);
    assert.equal(p.ew195.r.ammo, 2);
    assert.equal(m.skill(p,2,p), true);
    assert.equal(p.ew195.reserveQuarters, 8);
    assert.equal(p.skillCd[2], 0);
    advance(m,10);
    assert.equal(m.ewShadows195(p).length, 0);
});

test('Theresis clone count, inherited HP, bonus charges and passive stacks are independent', () => {
    const {m,p,u} = setup('theresis', def => {
        const r = def.skills[2].modules.special;
        r.cloneCount = 2;
        r.bonusCharges = 0;
        r.hp.fill(.5);
        Object.assign(def.talents[0].modules.stacks, {maxStacks:1, damageRatioPerStack:.13});
    });
    const charges = p.theresis.qCharges;
    assert.equal(m.skill(p,2,p), true);
    assert.equal(p.theresis.qCharges, charges);
    const clones = m.units.filter(t=>t.kind==='theresisClone' && t.owner===p.id);
    assert.equal(clones.length, 2);
    for (const clone of clones) near(clone.maxHp,.5*p.maxHp,'clone maximum HP');
    m.damage(p,u,10,false);
    m.damage(p,u,10,false);
    const [entry] = m.theresisState(p).offense;
    assert.equal(entry.stacks, 1);
    near(entry.bonus,.13,'offense bonus in snapshot');
});

test('Doctor and pet read their own match rules before the first pet spawn', () => {
    const {m,p} = setup('kaltsit', def => {
        def.shared.mechanics201.pet.healthFraction = .35;
        def.skills[2].modules.timing.duration = .6;
    });
    assert.equal(m.skill(p,2,p), false);
    advance(m,1);
    const pet = m.units.find(t=>t.kaltsitPet201);
    near(pet.maxHp, p.kaltsit201.raw.maxHp * .35, 'pet health fraction');
    assert.equal(m.skill(p,2,p), true);
    near(p.kaltsit201.r.end,m.t+.6,'meltdown duration');
    assert.equal(m.skill(p,1,p), true);
});

test('Magallan drone vision, recharge and ally stealth use independent rules', () => {
    const {m,p,a} = setup('magallan', def => {
        def.skills[1].modules.cost.charges = 4;
        def.skills[1].modules.timing.rechargeInterval = .3;
        def.skills[1].modules.targeting.visionRadius = 9;
        def.talents[0].modules.timing.stealthDuration = .2;
    });
    assert.equal(m.skill(p,1,{x:2,z:1}), true);
    assert.equal(p.trioState209.charges, 3);
    near(a.trioStealthUntil209, m.t+.2, 'ally stealth');
    const sight = m.visionSources(p.team).find(v=>v.kind==='trio209');
    assert.equal(sight.r,9);
    advance(m,7);
    assert.equal(p.trioState209.charges, 4);
});

test('Ray loads the configured magazine and spends one round when the aimed shot fires', () => {
    const {m,p,u} = setup('ray', def => {
        def.talents[0].modules.cost.ammoCap = 4;
        def.skills[2].modules.special.aimDuration = .33;
        def.skills[2].modules.timing.reloadInterval = .7;
    });
    assert.equal(m.skill(p,2,u), true);
    assert.equal(p.trioState209.ammo, 4);
    assert.equal(m.skill(p,2,u), true);
    near(p.trioState209.aim.end,m.t+.33,'aim time');
    advance(m,8);
    assert.equal(p.trioState209.ammo, 3);
    advance(m,14);
    assert.equal(p.trioState209.ammo, 4);
});

test('Talulah extra skill accepts zero cost and cooldown while applying its configured shield', () => {
    const {m,p,a} = setup('talulah', def => {
        const extra = def.extra202.modules;
        extra.timing.cooldowns.fill(0);
        extra.cost.manaCost = 0;
        extra.movement.dashSpeed = 34;
        extra.sustain.shieldDuration = .4;
    });
    const mp = p.mp;
    assert.equal(m.intent(p.id,{type:'talulahExtra',target:a.id}), true);
    assert.equal(p.mp,mp);
    assert.equal(p.talulah202.extraCd,0);
    assert.equal(p.talulah202.dash.speed,34);
    advance(m,2);
    near(a.talulahShields202['e:'+p.id].until,m.t+.4,'ally shield duration');
});

test('Logos projectile fields use the configured range, angle and zero speed multiplier', () => {
    const {m,p,u} = setup('logos', def => {
        const r = def.skills[2];
        r.modules.targeting.castRange = 5;
        r.modules.targeting.angleDegrees = 60;
        r.mechanism.values.projectileSpeedMultiplier = 0;
    });
    assert.equal(m.skill(p,2,u), true);
    const factor = (x,z)=>m.projectileFields195({team:u.team,x,z}).speedFactor;
    assert.equal(factor(4,0), 0);
    assert.equal(factor(6,0), 1);
    assert.equal(factor(0,4), 1);
});

test('Trial warnings use each boss skill and that contract’s own modifiers', () => {
    const {game,config,battle} = require('./windows-match-fixture.cjs');
    for (const dukeTrial of [false,true]) {
        const id = dukeTrial ? 'duke234' : 'theresis';
        const def = structuredClone(require('../../game/skills/operators/' + id + '.json'));
        const q = def.skills[0].modules, r = def.skills[2].modules;
        if (dukeTrial) {
            q.targeting.radius = 6;
            q.special.trial.radiusPerLevel = .75;
            r.targeting.width = 3;
            r.special.trial.widthPerLevel = .25;
        } else {
            q.targeting.width = 4;
            q.special.trial.widthPerLevel = .2;
        }
        const hero = compileOperator(def,config.heroes[id]);
        try {
            game.ashCatalog({...config, heroes:{...config.heroes,[id]:hero}});
            // Slot 5 is level two. Slot 11 selects the alternate level-one rule.
            const trialCode35 = 'CC35-' + (dukeTrial?'D':'T') + '-00000200000A';
            game.ashBeginContract35({
                team:'A', hero:'chen', summons:['flash','heal'], trial:true, dukeTrial, trialCode35
            });
            const m = battle(), p = m.cc35.boss;
            p.level = 18;
            p.skillLv = [5,5,3];
            p.skillCd = [0,0,0];
            m.stats(p);
            p.mp = p.maxMp;
            assert.equal(m.skill(p,0,m.cc35.player),true);
            if (dukeTrial) {
                near(m.cc35.column,3.25,'blood column width');
                const caster = m.snapshot(p.team).units.find(t=>t.id===p.id);
                near(caster.duke234.zones[0].r,7.5,'fog snapshot');
                const event = m.events.find(e=>e.type==='duke234' && e.action==='q');
                near(event.radius,7.5,'fog warning');
            } else {
                const event = m.events.find(e=>e.type==='theresisQ' && e.phase==='cast');
                near(event.width,4.4,'sword warning');
            }
        } finally {
            game.ashCatalog(config);
        }
    }
});

test('Skadi reports the next sector and actual combo window for a four-stage wave', () => {
    const {m,p} = setup('skadi', def => {
        const e = def.skills[1], r = def.skills[2];
        e.modules.targeting.radius = 4.5;
        Object.assign(e.mechanism.values, {stages:4, window:1.9, halfAngle:50});
        Object.assign(e.mechanism.values.final, {radius:8, halfAngle:33});
        r.modules.targeting.castRange[2] = 24;
        r.modules.targeting.radius = 7.5;
    });
    const state = ()=>m.snapshot(p.team).units.find(t=>t.id===p.id).skadi210;
    const start = state();
    assert.equal(start.rRange,24);
    assert.equal(start.rRadius,7.5);
    for (let stage=0;stage<4;stage++) {
        const next = state();
        assert.equal(next.eStage,stage);
        assert.equal(next.eStages,4);
        assert.equal(next.eWindow,1.9);
        assert.equal(next.eRadius,stage===3?8:4.5);
        assert.equal(next.eAngle,stage===3?66:100);
        assert.equal(m.skill(p,1,{x:p.x+4,z:p.z}),true);
        advance(m,5);
    }
    assert.equal(state().eWindowRemaining,0);
    assert.equal(state().eStage,0);
});
