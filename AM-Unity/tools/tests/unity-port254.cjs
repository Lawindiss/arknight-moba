'use strict';
// UNITY-MIG-01 R1/R3. Run with node tools/tests/unity-port254.cjs.
// Exercise the same core, training commands and projected frames as EmbeddedMatch.
// This checks the serialized JS boundary, not C# rendering, input devices or audio playback.
const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const vm = require('node:vm');
const {createHash} = require('node:crypto');
const read = p => fs.readFileSync(path.join(__dirname, '../..', p), 'utf8');
const asset = p => read('unity/Assets/Resources/' + p);
const sha = text => createHash('sha256').update(text).digest('hex');
const coreHash = sha(asset('Match/Core.bytes'));
assert.equal(coreHash, sha(read('game/lan-core.cjs')), 'Unity core differs from the imported server core');
const config = JSON.parse(asset('Match/Config.bytes'));
// Unity adapts map geometry, so compare the operator data separately.
assert.deepEqual(config.heroes.duke234, JSON.parse(read('game/lan-config.json')).heroes.duke234);
const game = vm.createContext({module:{exports:{}}});
for (const file of ['Match/Core.bytes','Match/Draft.bytes','Match/Studio.bytes','LocalMatch.js.txt']) {
    vm.runInContext(asset(file),game,{filename:file});
}
game.ashCatalog(config);
const frame = ticks => JSON.parse(game.ashStep(ticks));
const unit = (f,id='local') => {
    const u = f.units.find(row=>row.id===id);
    assert(u, 'Missing projected unit '+id);
    return u;
};
const blood = f => {
    const u = unit(f), d = u.duke234;
    assert(d && u.hero==='duke234');
    assert.equal(d.blood,u.mp);
    assert.equal(d.maxBlood,u.maxMp);
    assert(d.blood>=0 && d.blood<=d.maxBlood);
    return d;
};
const pets = f => f.units.filter(u => u.kind==='spawn234' && u.ownerId==='local' && u.alive);
const effects = (f,action) => f.events.filter(e=>e.from==='local' && e.type==='duke234' && e.action===action);
const hits = (f,slot) => f.events.filter(e=>e.from==='local' && e.type==='hit' && e.slot===slot);
const close = (a,b) => assert(Math.abs(a-b)<1e-6,a+' != '+b);
const train = (action,params={}) => assert.equal(game.ashOrder({type:'training176',action,...params}),'ok',action);
const cast = (i,{x,z}={x:0,z:0},result='ok') => assert.equal(game.ashOrder({type:'skill',i,p:{x,z}}),result,'QER'[i]);
function setup(checkLevels=false) {
    game.ashBegin({map:'prts-duel149h',team:'A',training:true,seats:[
        {id:'local',hero:'duke234',team:'A',dukeTrialUnlocked:true,summons:['flash','ignite']},
        {id:'U',hero:'eyja',team:'E',summons:['flash','heal']}
    ]});
    const match=vm.runInContext('battle',game);
    const player = match.players.find(p=>p.id==='local');
    train('controls',{ai:false,minions:false,jungle:false,clearMinions:true,clearJungle:true});
    frame(170); // let the ordinary spawn sequence finish
    if (checkLevels) {
        for (let level=1; level<=18; level++) {
            train('level',{value:level});
            const view=frame(0);
            assert.equal(unit(view).level,level);
            assert.equal(blood(view).maxBlood,100+4*(level-1));
        }
    } else train('level',{value:18});
    for (const [i,rank] of [[0,5],[1,5],[2,3]]) {
        for (let n=0;n<rank;n++) assert.equal(game.ashOrder({type:'learn',i}),'ok');
    }
    // Fixed positions and disabled ordinary attacks isolate skill hit attribution.
    player.x=player.z=0;
    match.attack=()=>false;
    const view=frame(0);
    assert.deepEqual(unit(view).skillLv,[5,5,3]);
    assert.equal(blood(view).blood,168);
    return match;
}

function checkE() {
    setup(true);
    const check=(ticks,charges,nextIn,reserve,spawnCount)=>{
        const f=frame(ticks),d=blood(f);
        assert.equal(d.charges,charges);
        close(d.nextIn,nextIn);
        close(unit(f).skillCd[1],charges===0?nextIn:0);
        close(d.blood,reserve);
        if (spawnCount!=null) assert.equal(pets(f).length,spawnCount);
    };
    check(0,2,0,168,0);
    cast(1);
    check(0,1,6,140,3); // 18 blood + 10 without amber; R1 ordinary play has 0 innate haste
    check(4,1,5.8,140.84,3);
    cast(1);
    check(4,0,5.6,113.68,6);
    cast(1,undefined,'rejected');
    check(0,0,5.6,113.68,6);
    check(111,0,.05,136.99,6);
    check(1,1,6,137.2,6);
    check(120,2,0,162.4);
    check(80,2,0,168,0);
    return {bloodCap:[100,168],regenPerSecond:4.2,eCharges:[2,1,0,1,2],eSpawns:6};
}
function checkQ() {
    setup();
    train('dummyAdd',{x:3,z:3,maxHp:90000,mr:0,mode:'durable'});
    const target=frame(0).units.find(u=>u.trainingDummy176);
    assert(target,'Training dummy not projected');
    cast(0,target);
    const initial=frame(0);
    const [mist]=effects(initial,'q');
    assert(mist && mist.duration===5 && mist.radius===4.5);
    close(mist.tx,target.x); close(mist.tz,target.z);
    close(unit(initial,target.id).stun,.35);
    assert.equal(blood(initial).blood,146);
    const damage=[];
    let hp=target.hp;
    for(let i=1;i<=10;i++){
        const f=frame(10),dummy=unit(f,target.id);
        const pulse=hits(f,0).filter(e=>e.to===target.id && Math.abs(e.time-f.time)<1e-6);
        assert.equal(pulse.length,1);
        const hit=pulse[0];
        close(hit.time-mist.time,i*.5);
        assert.equal(hit.audioSlot,0);
        assert.equal(hp-dummy.hp,hit.n);
        damage.push(hit.n);
        hp=dummy.hp;
        if (i===4) close(dummy.stun,1.2);
    }
    assert.deepEqual(damage,[33,40,47,54,61,69,76,83,90,98]);
    assert.equal(unit(frame(10),target.id).hp,hp,'Damage persisted after the fog ended');
    return {qDamage:damage,qStuns:[.35,1.2]};
}
function checkR() {
    const match=setup(),foe=match.players.find(p=>p.id==='U');
    assert.equal(game.ashRemoteOrder({player:'U',order:{type:'training176',action:'level',value:18}}),'ok');
    foe.x=foe.z=11;
    assert.equal(blood(frame(0)).unlocked,false);
    cast(2,foe,'rejected');
    foe.hp=910; // real enemy hero below R3's 40% threshold
    for (const [id,x,z] of [['m1',3,3],['m2',7,7],['behind',12,12],['offAxis',1,-3]]) {
        match.add({id,kind:'minion',role:'melee',team:'E',x,z,hp:8000,maxHp:8000,
            ad:0,armor:0,mr:0,items:[],buffs:{},speed:0,range:0,cd:100,stun:9,home:{x,z}});
    }
    const before=frame(0);
    assert(blood(before).unlocked);
    assert.equal(blood(before).targetId,'U');
    cast(2,foe);
    const start=JSON.parse(game.ashDeltaStep(0));
    assert.equal(blood(start.frame).blood,103);
    const [beam]=effects(start.frame,'r');
    close(Math.hypot(beam.tx-beam.x,beam.tz-beam.z),32);
    const windup=JSON.parse(game.ashDeltaStep(6));
    assert.equal(windup.basis,start.sequence);
    assert.equal(pets(windup.frame).length,0);
    const impact=JSON.parse(game.ashDeltaStep(1));
    assert.equal(impact.basis,windup.sequence);
    const after=frame(0);
    const ids=['m1','m2','U'];
    for(const f of [impact.frame,after]) {
        assert.deepEqual(hits(f,2).map(e=>e.to),ids);
        assert.equal(pets(f).length,3);
        const births=effects(f,'spawn');
        assert.equal(births.length,3);
        for(const [i,id] of ids.entries()) {
            const target=unit(before,id), birth=births[i], pet=unit(f,birth.to);
            assert.equal(pet.ownerId,'local');
            assert.equal(pet.kind,'spawn234');
            close(birth.time-beam.time,.35);
            close(birth.tx,target.x); close(birth.tz,target.z);
            close(pet.x,target.x); close(pet.z,target.z);
            assert(unit(f,id).hp<target.hp);
        }
    }
    for(const id of ['behind','offAxis']) assert.equal(unit(after,id).hp,unit(before,id).hp);
    assert(unit(after,'U').alive);
    return {rVictims:ids,rSpawns:3,rMisses:['behind','offAxis']};
}
console.log('UNITY_PORT254_PASS',JSON.stringify({coreHash,...checkE(),...checkQ(),...checkR()}));

