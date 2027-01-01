'use strict';

const { test } = require('node:test');
const assert = require('node:assert/strict');
const { compileOperator } = require('../../game/skills/Catalog.cjs');
const { game, config, battle } = require('./windows-match-fixture.cjs');

function start(hero) {
    game.ashBeginSolo87({
        team: 'A', map: 'prts-duel149h', training: true, hero,
        summons: ['flash', 'ignite'], unlocked: true, dukeUnlocked: true
    });
    const match = battle();
    const player = match.players.find(p => p.id === 'local');
    const profile = () => JSON.parse(game.ashSkillProfile(hero));
    return { match, player, profile };
}

function definition(id) {
    return structuredClone(require('../../game/skills/operators/' + id + '.json'));
}

test('The local profile follows match rules across replacements and resets without changing the lobby', () => {
    const { match, player, profile } = start('ulpian');
    const before = profile();
    const revision = () => JSON.parse(game.ashStep(0)).units.find(u => u.id === 'local').AimRevision;
    const first = revision();
    assert.ok(first > 0);
    assert.equal(revision(), first);
    const original = match.c.heroes.ulpian;
    const lobby = structuredClone(config.heroes.ulpian);
    const d = definition('ulpian');
    Object.assign(d.skills[0].modules.targeting, { castRange: 24, width: 6 });
    d.skills[0].modules.cost.manaCost = 31;
    const edited = compileOperator(d, original);
    const replace = row => {
        match.c = { ...match.c, heroes: { ...match.c.heroes, ulpian: row } };
    };
    replace(edited);
    assert.notEqual(revision(), first);
    const [q] = profile().skills;
    assert.equal(q.range, 24);
    assert.equal(q.width, 6);
    assert.equal(q.width + 2 * profile().previewLineAllowance, 7.8);
    assert.equal(q.markDistance, before.skills[0].markDistance);
    assert.equal(game.ashSkillState28(player, match.t).cost[0], 31);
    assert.equal(game.ashHero('ulpian', edited).aim[0].range, 24);
    assert.equal(game.ashSkillProfile('toString'), '');
    replace(original);
    assert.equal(revision(), first);
    assert.deepEqual(profile(), before);
    assert.deepEqual(config.heroes.ulpian, lobby);
    assert.deepEqual(start('ulpian').profile(), before);
});

test('The preview uses the selected form, additional command, rank and recast cost', () => {
    const { match, player } = start('amiya');
    const row = structuredClone(match.c.heroes.amiya);
    const guard = row.forms1512.guard.skills[0];
    guard.mana = 27;
    match.c = { ...match.c, heroes: { ...match.c.heroes, amiya: row } };
    player.amiya1512.form = 'guard';
    assert.equal(game.ashSkillState28(player, match.t).cost[0], 27);
    player.amiya1512.form = 'medic';
    assert.equal(game.ashSkillState28(player, match.t).cost[0], row.forms1512.medic.skills[0].mana);
    const extra = start('chongyue');
    const kit = structuredClone(extra.match.c.heroes.chongyue);
    kit.extraSkill202.manaRanks250 = [23, 33, 43];
    extra.match.c = { ...extra.match.c, heroes: { ...extra.match.c.heroes, chongyue: kit } };
    extra.player.op250 = { ...extra.player.op250, extraLv: 2 };
    assert.equal(game.ashSkillState28(extra.player, extra.match.t).cost[3], 33);
    const t = start('typhon');
    t.player.typhonShotsP0 = 1;
    assert.equal(game.ashSkillState28(t.player, t.match.t).cost[2], 0);
});

test('Owner hints are absent from opposing and public snapshots, including a live recast', () => {
    const { match, player } = start('mon3tr');
    const row = team => game.ashLocalUnit(player, match.players, team, match.t);
    player.mon3tr170 = { mode: 'meltdown', marks: 99, markUntil: match.t + 1 };
    assert.equal(row(player.team).AimOverload, true);
    for (const side of ['E', null]) {
        assert.equal(row(side).AimOverload, undefined);
        assert.equal(row(side).skill28, undefined);
        assert.equal(row(side).AimRevision, undefined);
    }
    player.mon3tr170 = { mode: 'medical', body: 'companion' };
    assert.equal(row(player.team).AimRecall, true);
    assert.equal(row('E').AimRecall, undefined);
    const t = start('theresis');
    t.player.theresis = { eRecast: { ready: true, until: t.match.t + 1 } };
    const at = (team, time) => game.ashLocalUnit(t.player, t.match.players, team, time);
    assert.equal(at('A', t.match.t).AimRecast, true);
    assert.equal(at('E', t.match.t).AimRecast, undefined);
    assert.equal(at('A', t.match.t+2).AimRecast, undefined);
});

test('Local preview covers the full training roster and exports only resolved skill data', () => {
    for (const id of Object.keys(config.heroes)) {
        const { match, profile } = start(id);
        const row = profile();
        const active = match.c.heroes[id];
        assert.equal(row.key, id);
        assert.ok(Number.isFinite(row.previewRangeOffset), id);
        assert.ok(row.previewMapSpan > 0, id);
        assert.deepEqual(row.skills, JSON.parse(JSON.stringify(active.skills)), id);
        assert.deepEqual(row.talents, JSON.parse(JSON.stringify(active.talents)), id);
        assert.equal(row.players, undefined);
        assert.equal(row.units, undefined);
    }
    const e = start('eyja').profile();
    e.skills[1].radius = 8.75;
    assert.equal(game.ashHero('eyja', e).aim[1].radius, 8.75);
});

test('Shared geometry cannot replace rules, install unsafe paths or supply invalid dimensions', () => {
    const attempt = change => {
        const d = definition('kaltsit');
        change(d.skills[0], d.skills[1], d.shared);
        return () => compileOperator(d, config.heroes.kaltsit);
    };
    assert.throws(attempt((q,e,s) => { s.mechanics201.pet.deployRange = 15; }), /Duplicate or invalid/);
    assert.throws(attempt((q,e) => { e.sharedBindings = q.sharedBindings; }), /Duplicate or invalid/);
    assert.throws(attempt(q => { q.sharedBindings['mechanics201.pet.constructor'] = 'targeting.castRange'; }), /Invalid shared/);
    assert.throws(attempt(q => { q.sharedBindings['missing.pet.deployRange'] = 'targeting.castRange'; }), /Missing reference/);
    assert.throws(attempt((q,e) => { e.derive.range.from = 'mechanics201.pet.unknown'; }), /Missing reference/);
    assert.throws(attempt((q,e) => { e.derive.range.from = 'mechanics201.pet'; }), /Invalid shared value/);
    const reverse = attempt((q,e) => {
        q.derive.testValue = { op: 'shared', from: 'mechanics201.pet.later' };
        e.sharedBindings = { 'mechanics201.pet.later': 'targeting.radius' };
    })();
    assert.equal(reverse.skills[0].testValue, reverse.skills[1].radius);
    const s = definition('saria');
    s.skills[0].derive.width.factor = -1;
    assert.throws(() => compileOperator(s, config.heroes.saria), /Invalid geometry scale/);
    const w = definition('cqbw');
    w.skills[2].mechanism.values.angles = [-181, 181];
    assert.throws(() => compileOperator(w, config.heroes.cqbw), /Invalid shot spread/);
});
