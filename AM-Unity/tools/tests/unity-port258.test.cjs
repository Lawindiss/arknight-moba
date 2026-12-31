'use strict';
const {test}=require('node:test');
const assert=require('node:assert/strict');
const fs=require('node:fs');
const path=require('node:path');
const read=f=>fs.readFileSync(path.join(__dirname,'../..',f),'utf8');
const asset=f=>read('unity/Assets/Resources/'+f);
const battle=f=>read('unity/Assets/Scripts/Battle/'+f+'.cs');
const literal=s=>s.match(/Source=@"((?:[^"]|"")*)";/)[1].replaceAll('""','"');
const list=(s,name)=>Array.from(s.split(name+'={')[1].split('\n};')[0].matchAll(/@"((?:[^"]|"")*)",/g),m=>m[1].replaceAll('""','"'));

test('Windows solo contract hooks match the release core, both trials and ordinary rooms',()=>{
    let core=read('game/lan-core.cjs');
    assert.equal(core===asset('Match/Core.bytes'),true);
    const src=battle('Trials/TrialCore35'),anchors=list(src,'Anchors'),changes=list(src,'Changes');
    assert.equal(anchors.length,19);
    assert.equal(anchors.length,changes.length);
    for(let i=0;i<anchors.length;i++){
        const key=anchors[i];
        assert.equal(core.split(key).length,2,'CC35 hook '+i);
        core=core.replace(key,()=>changes[i]);
    }
    const game=new Function('module',[core,asset('Match/Draft.bytes'),asset('Match/Studio.bytes'),
        asset('LocalMatch.js.txt'),literal(battle('Skills/SpringRules125')),literal(battle('UnitVisuals/FormationVisual257E')),
        literal(src),'return {ashOrder,ashCatalog,ashBeginRoom,ashBeginContract35,ashStep,ashDeltaStep,match:()=>battle}'].join('\n;\n'))({exports:{}});
    game.ashCatalog(JSON.parse(asset('Match/Config.bytes')));
    for(const dukeTrial of [false,true])for(const digits of ['000000000000','333233333333']){
        const trialCode35='CC35-'+(dukeTrial?'D':'T')+'-'+digits;
        const options={team:'A',hero:'chen',summons:['flash','heal'],trial:true,dukeTrial,trialCode35};
        const opened=JSON.parse(game.ashBeginContract35(options));
        assert.equal(opened.map.id,'prts-duel149h');
        const m=game.match();
        assert.equal(m.cc35.boss.hero,dukeTrial?'duke234':'theresis');
        for(const frame of [JSON.parse(game.ashStep(0)),JSON.parse(game.ashDeltaStep(0)).frame,JSON.parse(game.ashStep(140))]){
            assert.equal(frame.contract35?.code,trialCode35);
            assert.equal(frame.contract35.points,digits.startsWith('3')?35:0);
            assert.equal(frame.contract35.attempt,frame.trialMatch29);
        }
        // Spawn through the usual trial tick, then issue the same order as A and touch.
        const state=dukeTrial?m.dukeChestState234:m.theresisTrialState;
        state.nextAt=m.t;
        game.ashStep(1);
        const chest=m.units.find(u=>u.id===state.slots[0].unitId);
        const player=m.players.find(u=>u.id==='local');
        const shot={type:'attack',action:'cursorAttack',target:chest.id,p:{x:chest.x,z:chest.z}};
        player.cd=0;
        player.z=chest.z;
        player.x=chest.x+m.attackReachP0(player,chest)+1;
        assert.equal(game.ashOrder(shot),'rejected');
        player.x=chest.x+1;
        const hp=chest.hp;
        assert.equal(game.ashOrder(shot),'ok');
        assert.equal(game.ashOrder(shot),'rejected');
        game.ashStep(32);
        assert.ok(chest.hp<hp,'cursor attack must damage '+chest.id);
        assert.throws(()=>game.ashBeginContract35({...options,dukeTrial:!dukeTrial}),/invalid contract/);
    }
    const seats=['chen','gladiia','ceobe','exusiai','saria','ulpian','texas2','logos','schwarz','haruka']
        .map((hero,i)=>({hero,id:i?'seat'+i:'local',team:i<5?'A':'E',bot:false}));
    game.ashBeginRoom({map:'sanctuary-forest-185',grandSanctuary:true,team:'A',hero:'chen',seats});
    assert.equal(game.match().players.length,10);
    assert.equal(game.match().c.balanceP0,true);
    assert.equal(game.match().cc35,undefined);
    assert.equal(JSON.parse(game.ashStep(4)).contract35,undefined);
});
