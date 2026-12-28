'use strict';
// node tools/tests/unity-summons254.cjs. Exercises both packed and full views of the embedded game.
// Does not measure Unity frame rate or assert that a rendered sprite was seen on a device.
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
for(const hero of ['cqbw','silence2','dionysus','theresis','kaltsit','ray','magallan']){
    game.ashBegin({map:'prts-duel149h',team:'A',training:true,seats:[
        {id:'local',hero,theresisTrialUnlocked:true,team:'A',summons:['flash','ignite']},
        {id:'U',hero:'eyja',team:'E',summons:['flash','heal']}
    ]});
    const match=vm.runInContext('battle',game);
    const player = match.players.find(p=>p.id==='local'), enemy = match.players.find(p=>p.id==='U');
    train('controls',{ai:false,minions:false,jungle:false,clearMinions:true,clearJungle:true});
    game.ashStep(170);
    train('level',{value:18});
    player.x=player.z=enemy.z=0;
    enemy.x=9;
    match.attack=()=>false;

    const step = (ticks=0) => JSON.parse(game.ashStep(ticks));
    const p = {x:3,z:0};
    const cast = i => game.ashOrder({type:'skill',i,slot:i,p});
    for(const i of [0,1,2])assert.equal(game.ashOrder({type:'learn',i}),'ok');

    const read=(team='A')=>JSON.parse(game.ashTeamView(team));
    const tokens=frame=>frame.displayTokens254||[];
    function checkToken(kind,mode){
        const frame=step(), current=tokens(frame);
        assert.equal(current.length,1,hero+' '+kind+' count');
        const unit=current[0];
        assert.equal(unit.kind,kind);
        if(mode)assert.equal(unit.mode,mode);
        assert(!frame.units.some(u=>u.id===unit.id),'duplicate or targetable companion');
        assert.deepEqual(tokens(read()),current);
        assert.deepEqual(tokens(JSON.parse(game.ashUnityTeamView('A'))),current);
        const full=JSON.parse(game.ashDeltaStep(0));
        assert.deepEqual(tokens(full.frame),current);
        game.ashUnityTeamView('A');
        const delta=JSON.parse(game.ashDeltaStep(1));
        assert.equal(delta.basis,full.sequence);
        assert.deepEqual(tokens(delta.frame),tokens(JSON.parse(game.ashUnityTeamView('A'))));
        assert(tokens(delta.frame).some(u=>u.id===unit.id));
        if(hero==='cqbw'||hero==='magallan')assert(!tokens(read('E')).some(u=>u.id===unit.id),'hidden token leaked');
        return unit;
    }
    if(hero==='theresis'){
        assert.equal(cast(2),'ok');
        const shades=step(17).units.filter(u=>u.kind==='theresisClone');
        assert.equal(shades.length,3);
        assert.equal(cast(0),'ok');
        const frame=step(1);
        for(const u of shades){
            assert(u.theresisClone.spawnAt>0);
            assert(frame.events.some(e=>e.type==='theresisQ' && e.phase==='cast' && e.from===u.id));
        }
    }else if(hero==='kaltsit'){
        const pet=step().units.find(u=>u.role==='kaltsit-mon3tr');
        assert(pet && pet.kind==='summon' && read().units.some(u=>u.id===pet.id));
        assert.equal(cast(1),'ok');
        assert(step(1).events.some(e=>e.type==='kaltsit201' && e.action==='eCast' && e.from===pet.id));
    }else if(hero==='magallan'){
        for(const mode of ['frost','laser','armed']){
            assert.equal(cast(1),'ok');
            checkToken('drone',mode);
            assert.equal(cast(0),'ok');
            assert.equal(tokens(step(90)).length,0);
        }
    }else if(hero==='ray'){
        assert.equal(cast(0),'ok');
        checkToken('sandbeast');
        assert.equal(cast(0),'ok');
        assert.equal(tokens(step(60)).length,0);
    }else{
        assert.equal(cast(1),'ok');
        step(17);
        checkToken({cqbw:'wbox1514',silence2:'silenceDrone1512',dionysus:'instinct24'}[hero]);
        assert.equal(tokens(step(400)).length,0);
    }
    console.log(hero,'OK');
}
