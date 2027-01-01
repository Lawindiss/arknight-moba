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

// Ten human seats, including two requests submitted from the same snapshot.
const seats = ['A','E'].flatMap(team=>Array.from({length:5},(_,i)=>({id:team+(i+1),team})));
const openDraft = () => JSON.parse(game.ashStartDraft({...base,seats}));
const update = input => JSON.parse(game.ashDraftUpdate(input));
let view = openDraft();
const act = (player,pick,revision=view.revision) => {
    view=update({player,pick,draftId:view.id,revision});
};
const free = () => view.available.filter(h=>!['duke234','theresis'].includes(h));
const rounds = ['ban A1','ban E1','ban A2','ban E2','pick A1 A2','pick E1 E2',
    'pick A3','pick E3','ban A4','ban E4','pick A4','pick E4 E5','pick A5'];
assert.deepEqual(view.sequence.map(t=>[t.kind,...t.seatIds].join(' ')),rounds);
for(const [i,round] of rounds.entries()){
    const [phase,...ids]=round.split(' ');
    assert.equal(view.turnIndex,i);
    assert.equal(view.phase,phase);
    assert.deepEqual(view.turn.seatIds,ids);
    const {revision,deadline}=view;
    const [first,second]=free();
    assert.throws(()=>act(ids[0],first,revision-1));
    if(ids.length===2){
        act(ids[1],first);
        assert.equal(view.deadline,deadline);
        assert.deepEqual(view.turn.seatIds,[ids[0]]);
        assert.throws(()=>act(ids[1],second));
        assert.throws(()=>act(ids[0],first,revision));
        act(ids[0],second,revision);
    } else act(ids[0],first);
}
assert.equal(view.phase,'confirm');
assert.equal(new Set(view.history.map(h=>h.hero)).size,16);
for(const {id} of seats)view=update({player:id,draftId:view.id,summons:base.summons});
assert.equal(view.phase,'complete');

view=openDraft();
for(let i=0;i<4;i++)act(view.turn.seatId,free()[0]);
const online=seats.map(s=>s.id).filter(id=>id!=='A2');
update({online});
vm.runInContext('now+=3500',game);
view=update({online});
assert.deepEqual(view.turn.seatIds,['A1']);
assert.equal(view.history.at(-1).reason,'disconnected');
act('A1',free()[0]);
vm.runInContext('now+=60000',game);
view=update({});
assert.equal(view.turnIndex,6);
assert.deepEqual(view.history.slice(-2).map(h=>h.reason),['timeout','timeout']);
assert.equal(view.remainingMs,view.turnMs);
console.log('DRAFT_ROUNDS_PASS rounds=13 bans=6 picks=10');

view=openDraft();
const started=game.now;
for(const round of rounds){
    assert.equal(view.phase,round.split(' ')[0]);
    const ms=20000;
    assert.equal(view.turnMs,ms);
    assert.equal(view.remainingMs,ms);
    game.now+=ms-1;
    assert.equal(update({}).remainingMs,1);
    game.now++;
    view=update({});
}
assert.equal(view.phase,'confirm');
assert.equal(view.confirmMs,30000);
assert.equal(view.remainingMs,30000);
game.now+=29999;
assert.equal(update({}).phase,'confirm');
game.now++;
assert.equal(update({}).phase,'complete');
assert.equal(game.now-started,290000);
console.log('DRAFT_TIMING_PASS ban=20 pick=20 confirm=30 total=290');
assert.deepEqual(view.bans,{A:['','',''],E:['','','']});
assert.equal(new Set([...view.picks.A,...view.picks.E]).size,10);

view=openDraft();
const poolBeforeBan=view.available;
const connected=seats.map(s=>s.id).filter(id=>id!=='A1');
update({online:connected});
game.now+=19999;
assert.equal(update({online:connected}).turn.seatId,'A1');
game.now++;
view=update({online:connected});
assert.deepEqual(view.bans.A,['']);
assert.deepEqual(view.available,poolBeforeBan);
assert.equal(view.turn.seatId,'E1');
const banned=free()[0];
act('E1',banned);
assert.deepEqual(view.bans.E,[banned]);
assert(!view.available.includes(banned));

view=JSON.parse(game.ashStartDraft({...base,team:'E'}));
game.now+=3500;
view=update({});
assert.equal(view.history[0].reason,'ai');
assert(view.bans.A[0]);
console.log('DRAFT_EMPTY_BAN_PASS timeout=6 disconnected=1 manual=1 ai=1');

function confirmStage(players=seats,trial=false){
    view=JSON.parse(game.ashStartDraft({...base,seats:players}));
    while(view.turn){
        const hero=trial && view.phase==='pick' && view.turn.seatId==='A1'?'theresis':free()[0];
        act(view.turn.seatId,hero);
    }
    assert.equal(view.phase,'confirm');
}
const seat=id=>view.seats.find(s=>s.id===id);
const swap=(player,swapAction,swapTarget,revision=view.revision)=>{
    view=update({player,swapAction,swapTarget,revision,draftId:view.id});
};
const confirmPlayer=id=>{view=update({player:id,draftId:view.id,revision:view.revision,summons:seat(id).summons});};
confirmStage();
const [one,two]=[seat('A1'),seat('A2')],originalDeadline=view.deadline;
assert.throws(()=>swap('A1','request','E1'));
assert.throws(()=>swap('A1','request','A1'));
swap('A1','request','A2');
assert.equal(seat('A1').hero,one.hero);
const old=view.revision;
assert.throws(()=>swap('A1','accept','A2'));
assert.throws(()=>swap('A3','request','A2'));
swap('A2','decline','A1');
swap('A1','request','A2');
assert.throws(()=>swap('A2','accept','A1',old));
swap('A1','cancel','A2');
swap('A1','request','A2');
const offer=view.swaps[0];
confirmPlayer('E1');
game.now+=20000;
swap('A2','accept','A1',offer.version);
assert.deepEqual(seat('A1'),{...one,hero:two.hero,swapRevision:view.revision});
assert.deepEqual(seat('A2'),{...two,hero:one.hero,swapRevision:view.revision});
assert.equal(view.deadline,originalDeadline);
assert.equal(view.remainingMs,10000);
assert.throws(()=>update({player:'A1',draftId:view.id,revision:old,summons:base.summons}));
confirmPlayer('A1');
assert.throws(()=>swap('A2','request','A1'));
swap('A3','request','A4');
game.now+=10000;
view=update({});
assert.equal(view.swaps.length,0);
assert.equal(view.phase,'complete');
game.ashBeginRoom({...base,seats});
const finalRoster=vm.runInContext('battle.players.map(p=>[p.id,p.hero,p.draftRole163])',game);
for(const [id,hero,lane] of finalRoster){
    assert.equal(hero,seat(id).hero);
    assert.equal(lane,seat(id).lane163);
}
confirmStage([{id:'A1',team:'A'}]);
const ai=seat('botA1'),beforeAI=seat('A1');
swap('A1','request',ai.id);
assert.equal(seat('A1').hero,ai.hero);
assert.equal(seat(ai.id).hero,beforeAI.hero);
assert.equal(view.swaps.length,0);
confirmStage(seats.map(s=>({...s,theresisTrialUnlocked:s.id==='A1'})),true);
assert.throws(()=>swap('A1','request','A2'));
assert.equal(seat('A1').hero,'theresis');
console.log('DRAFT_SWAP_PASS human ai consent stale locked timeout trial match lanes');
