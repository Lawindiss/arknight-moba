'use strict';
const test = require('node:test');
const assert = require('node:assert/strict');
const { game, normal, duel, tick, config } = require('./windows-match-fixture.cjs');

test('Patriot joins a regular match and gains one charge from W', () => {
    const {m,p,learn,cast} = duel('patriot');
    assert.equal(m.northInstalled2511, true);
    learn(1);
    const before = p.north.charges;
    cast(1);
    tick(40);
    assert.equal(p.north.charges, before + 1);
});

test('a room can exclude leaders without modifying the shared catalogue', () => {
    const seats = [{id:'local',team:'A',hero:'patriot',summons:normal.summons}];
    assert.throws(() => game.ashBeginRoom({...normal, seats, noLeaders:true}), /领袖角色/);
    assert.ok(config.heroes.patriot);
    assert.doesNotThrow(() => game.ashBeginRoom({...normal, seats, noLeaders:false}));
});
