'use strict';
// Run node tools/tests/unity-fourth-skill.cjs. Exercises the embedded VM and
// compact/team wire projections. Does not emulate Unity key or touch events.
const fs = require('node:fs');
const assert = require('node:assert/strict');
const path = require('node:path');
const vm = require('node:vm');
const asset = p => fs.readFileSync(path.join(__dirname, '../..', 'unity/Assets/Resources', p), 'utf8');
const game = vm.createContext({module:{exports:{}}});
for (const file of ['Match/Core.bytes','Match/Draft.bytes','Match/Studio.bytes','LocalMatch.js.txt']) {
    vm.runInContext(asset(file),game,{filename:file});
}
game.ashCatalog(JSON.parse(asset('Match/Config.bytes')));
const local = () => JSON.parse(game.ashStep(0)).units.find(u=>u.id==='local');
const network = () => JSON.parse(game.ashTeamView('A')).units.find(u=>u.id==='local');
const train = (action,params={}) => assert.equal(game.ashOrder({type:'training176',action,...params}),'ok',action);
for(const hero of ['chongyue','crownslayer','talulah']){
    game.ashBegin({map:'prts-duel149h',team:'A',training:true,seats:[
        {id:'local',hero,team:'A',summons:['flash','ignite']},
        {id:'U',hero:'eyja',team:'E',summons:['flash','heal']}
    ]});
    const match=vm.runInContext('battle',game);
    const player = match.players.find(p=>p.id==='local'), enemy = match.players.find(p=>p.id==='U');
    train('controls',{ai:false,minions:false,jungle:false,clearMinions:true,clearJungle:true});
    game.ashStep(170);
    const initial=local();
    assert.equal((initial.talulah202?.extraRank??initial.op250?.extraLv),1,hero+' starting rank');
    for(let level=2;level<=18;level++){
        train('level',{value:level});
        const u=local();
        assert.equal(u.talulah202?.extraRank??u.op250?.extraLv,1+Math.floor((level-1)/4),hero+' rank '+level);
    }
    player.x=player.z=enemy.z=0;
    enemy.x=2;
    match.attack=()=>false;
    const cmd = {type:hero==='talulah'?'talulahExtra':'skill', i:3, slot:3, target:'', p:{x:2,z:0,target:''},x:2,z:0};
    if(hero!=='chongyue')cmd.p.target=cmd.target='U';

    const state = u => hero==='talulah'
        ? [u.talulah202.extraRank,u.talulah202.extraCooldown,0]
        : [u.op250.extraLv,u.op250.extraCd,u.op250.activeE];
    const row = view => view.units.find(u=>u.id==='local');
    const ordinary = u => [u.skillLv,u.skillCd,u.sumCd];
    const before=local();
    assert.deepEqual(state(before),[5,0,0]);
    assert.equal(game.ashOrder(cmd),'ok',hero);
    if(hero==='chongyue'){
        assert.deepEqual(state(local()),[5,0,4]);
        assert.deepEqual(state(network()),[5,0,4]);
        assert.equal(game.ashRemoteOrder({player:'local',order:cmd}),'ok','early finish');
    }
    const cd = {chongyue:10,crownslayer:5,talulah:14}[hero];
    assert.deepEqual(state(local()),[5,cd,0]);
    assert.deepEqual(state(network()),state(local()),hero+' network cooldown');
    assert.deepEqual(ordinary(local()),ordinary(before),hero+' normal/summon slots changed');
    assert.equal(game.ashRemoteOrder({player:'local',order:cmd}),'rejected',hero+' cooldown');
    const base=JSON.parse(game.ashDeltaStep(0));
    assert.deepEqual(state(row(base.frame)),[5,cd,0]);
    game.ashUnityTeamView('A');
    const delta=JSON.parse(game.ashDeltaStep(1));
    assert.equal(delta.basis,base.sequence);
    const next=state(row(delta.frame));
    assert(next[1]>0 && next[1]<cd,hero+' missing cooldown tick');
    assert.deepEqual(state(row(JSON.parse(game.ashUnityTeamView('A')))),next);
    console.log(hero,'OK',cd,'s');
}
