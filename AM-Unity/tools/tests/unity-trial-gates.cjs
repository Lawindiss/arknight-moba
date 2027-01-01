'use strict';
// UNITY-MIG-01 R1/R3. No Unity, local save, or network required.
const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const vm = require('node:vm');
const asset = name => fs.readFileSync(path.join(__dirname, '../../unity/Assets/Resources', name), 'utf8');
const game = vm.createContext({module:{exports:{}}});
for (const filename of ['Match/Core.bytes', 'Match/Draft.bytes', 'Match/Studio.bytes', 'LocalMatch.js.txt']) {
    vm.runInContext(asset(filename), game, {filename});
}
const config = JSON.parse(asset('Match/Config.bytes'));
const catalog = JSON.parse(game.ashCatalog(config));
const bosses = ['theresis','duke234'];
const normal = {hero:'ulpian', team:'A', map:'prts-duel149h', summons:['flash','ignite']};
const battle = () => vm.runInContext('battle', game);
assert.equal(Object.keys(config.heroes).length, 46);
assert.equal(catalog.heroes.length, 43);
assert(catalog.heroes.some(h => h.id==='patriot'), 'Patriot is available by default');
assert.deepEqual(Object.keys(config.heroes).filter(id => !catalog.heroes.some(h => h.id===id)).sort(), ['amiya',...bosses].sort());
for (const id of bosses) assert.equal(JSON.parse(game.ashUnlockedHero(id)).id, id);

for (const unlocked of [false,true]) for (const dukeTrialUnlocked of [false,true]) {
    const options = {...normal, unlocked, dukeTrialUnlocked};
    const allowed = {theresis:unlocked, duke234:dukeTrialUnlocked};
    for (const hero of bosses) {
        const begin = () => game.ashBegin({...options,hero});
        if (allowed[hero]) begin();
        else assert.throws(begin, /试炼|解锁/);
    }
    const opts = {...options, map:'sanctuary-forest-185', draft:true};
    let view = JSON.parse(game.ashStartDraft(opts));
    const draft = vm.runInContext('draft',game);
    assert(bosses.every(id => view.available.includes(id)), 'Both bosses can be banned');
    let checked = false;
    for (let i=0; i<30 && view.phase!=='complete'; i++) {
        if (view.turn) {
            const {kind,seatId} = view.turn;
            let id = view.available.find(hero => !bosses.includes(hero));
            if (kind==='pick') {
                for (const boss of bosses) {
                    const canPick = seatId==='local' && allowed[boss];
                    assert.equal(view.available.includes(boss), canPick);
                    if (seatId==='local' && !canPick) assert.throws(() => draft.choose(seatId,boss), /试炼/);
                    if (canPick) id=boss;
                }
                if (seatId==='local') checked = true;
            }
            draft.choose(seatId,id);
        } else draft.confirm('local',normal.summons);
        view = draft.snapshot();
    }
    assert(checked);
    const seat = draft.roster().find(s => s.id==='local');
    assert.equal(seat.dukeTrialUnlocked, dukeTrialUnlocked);
    assert.equal(seat.theresisTrialUnlocked, unlocked);
    game.ashBegin(opts);
    assert.equal(battle().players.find(p=>p.id==='local').hero, seat.hero);
}

for (const dukeTrial of [false,true]) for (const side of ['A','E']) {
    game.ashBegin({...normal,trial:true,dukeTrial});
    const match = battle();
    assert.equal(match.players.find(p=>p.team==='E').hero, dukeTrial?'duke234':'theresis');
    assert.equal(JSON.parse(game.ashDeltaStep(1)).frame.dukeCompleted234, false);
    // Exercise the original damage and end-event path. Only the damage amount is accelerated.
    const source = match.players.find(p=>p.team===side);
    for (const u of match.units.filter(u=>u.kind==='tower' && u.team!==side)) match.damage(source,u,1e6,'true');
    const base = match.units.find(u=>u.kind==='base' && u.team!==side);
    match.damage(source,base,1e6,'true');
    const delta = JSON.parse(game.ashDeltaStep(1));
    assert(delta.basis>0);
    for (const frame of [delta.frame,JSON.parse(game.ashStep(0))]) {
        assert.equal(frame.winner,side);
        assert.equal(frame.dukeCompleted234,dukeTrial && side==='A');
        assert.equal(!!frame.theresisTrial?.completion,!dukeTrial && side==='A');
    }
    if (dukeTrial && side==='A') {
        const correctId=match.dukeCompletion234.matchId;
        match.dukeCompletion234.matchId='unrelated';
        assert.equal(JSON.parse(game.ashStep(0)).dukeCompleted234,false);
        match.dukeCompletion234.matchId=correctId;
        match.dukeInvalid234=true;
        assert.equal(JSON.parse(game.ashStep(0)).dukeCompleted234,false);
    }
}
console.log('UNITY-MIG-01 R1/R3 PASS: 46 records, 43 default, 4 unlock/Draft combinations, 2 trials win+loss, stale+invalid denied.');
