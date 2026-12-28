'use strict';
// Run before and after a Windows build. MatchResources.Sync regenerates this file at import.
const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const vm = require('node:vm');
const load = name => fs.readFileSync(path.join(__dirname, '../..', name), 'utf8').replace(/^\uFEFF/, '');
const asset = name => load('unity/Assets/Resources/' + name);
const source = load('game/lan-server.cjs');
const start = source.indexOf('const createDraft149s=function');
const end = source.indexOf('/* DRAFT_PREVIEW149X server */');
assert(start >= 0 && end > start, 'Update the draft boundaries together with MatchResources.Sync');
const regenerated = source.slice(start, end)
    .replaceAll("require('./lan-core.cjs').TheresisTrial", 'module.exports.TheresisTrial');
assert.equal(regenerated, asset('Match/Draft.bytes'), 'A Unity rebuild would replace the bundled draft');
const game = vm.createContext({module: {exports: {}}});
vm.runInContext('globalThis.now=100000;Date.now=()=>now;',game);
for (const name of ['Match/Core.bytes','Match/Draft.bytes','Match/Studio.bytes','LocalMatch.js.txt']) {
    vm.runInContext(asset(name), game, {filename:name});
}
game.ashCatalog(JSON.parse(asset('Match/Config.bytes')));
const base = {map:'sanctuary-forest-185', hero:'chen', summons:['flash','heal'], team:'A', draft:true};
const set = (state, lane) => game.ashSetSoloLane110({id:state.id,lane});
for (const team of ['A','E']) {
    for (const hexMode of [false,true]) {
        const state = JSON.parse(game.ashStartSoloDraft110({...base,team,hexMode}));
        assert.equal(set({id:state.id+'-retired'},'jungle'),'');
        assert.equal(set(state,'__proto__'),'');
        for (const lane of ['top','jungle','mid','bot','support','auto']) {
            const snap = JSON.parse(set(state,lane));
            assert.equal(snap.seats.find(s=>s.id==='local').lane163, lane==='auto'?null:lane);
        }
        vm.runInContext('now+=120000',game);
        assert.equal(set(state,'support'),'');
    }
}
for (const extra of [{training:true},{trial:true},{draft:false},{map:'prts-duel149h'},{scrim:['chen']}]) {
    const state = JSON.parse(game.ashStartSoloDraft110({...base,...extra}));
    assert.equal(set(state,'top'),'');
}
const regular = JSON.parse(game.ashStartDraft({...base,soloLane110:true}));
assert.equal(set(regular,'bot'),'');
console.log('DRAFT_SYNC110_PASS regenerated=1 sides=2 modes=2 changes=24 excluded=6');
