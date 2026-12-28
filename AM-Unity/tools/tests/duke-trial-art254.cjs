'use strict';
// UNITY-MIG-02 R4. Offline snapshot projections, model geometry and Spine sheet contract.
const assert=require('node:assert/strict'),fs=require('node:fs'),path=require('node:path'),vm=require('node:vm');
const read=n=>fs.readFileSync(path.join(__dirname,'../../unity/Assets/Resources',n));
const game=vm.createContext({module:{exports:{}}});
for(const n of ['Match/Core.bytes','Match/Draft.bytes','Match/Studio.bytes','LocalMatch.js.txt'])
    vm.runInContext(read(n).toString(),game,{filename:n});
game.ashCatalog(JSON.parse(read('Match/Config.bytes')));
const trials=[];
for(const mode of ['normal','theresis','duke234']){
    const duke=mode==='duke234';
    game.ashBegin({hero:'ulpian',team:'A',map:'prts-duel149h',summons:['flash','ignite'],trial:mode!=='normal',dukeTrial:duke});
    const battle=vm.runInContext('battle',game);
    assert.equal(JSON.parse(game.ashDeltaStep(1)).frame.dukeChests234?.version===1,duke);
    assert.equal(JSON.parse(game.ashDeltaStep(1)).frame.dukeChests234?.version===1,duke);
    const peek=()=>JSON.parse(game.ashLocalSnapshot(battle.snapshot()));
    const current=peek();
    const towers=current.units.filter(u=>u.dukePool234);
    assert.equal(towers.length,duke?1:0);
    if(duke)assert(towers[0].kind==='tower'&&towers[0].team==='E');
    if(mode==='normal'){assert(!current.theresisTrial);continue;}
    const stamp=battle.snapshot().dukeChests234||current.theresisTrial;
    for(let i=0;i<300&&!battle.units.some(u=>u.kind==='minion');i++)battle.tick(.05);
    // Jump only the clock to the first scheduled chest; keep the authoritative tick and entity rules.
    battle.t=stamp.nextChestAt-.025;battle.tick(.05);
    const units=peek().units;
    const boxes=units.filter(u=>u.kind==='trialChest');
    assert.equal(boxes.length,2);
    const troops=units.filter(u=>u.dukeWave234);
    assert.equal(troops.length>0,duke);
    assert(troops.every(u=>u.kind==='minion'&&u.team==='E'));
    if(duke)assert.deepEqual([...new Set(troops.map(u=>u.dukeWave234))].sort(),['gift','touch']);
    assert(boxes.every(u=>u.id.startsWith(duke?'duke-trial-chest-':'theresis-trial-chest-')));
    assert.equal(battle.units.some(u=>u.kind==='tower'&&u.team==='E'&&u.dukePool234),duke);
    trials.push({mode,seconds:battle.t,boxes:boxes.map(u=>u.maxHp),special:troops.length});
}
assert.equal(trials[1].boxes[0],Math.round(trials[0].boxes[0]*1.5));
const scene=read('Court254/Scene.bytes'),groups=[0,0,0];
for(let i=0;i<scene.length;){
    const kind=scene.readInt32LE(i),n=scene.readInt32LE(i+4),tex=scene.readInt32LE(i+8);
    assert(n>0&&n%3===0&&kind>=0&&kind<3);
    groups[kind]+=n/3;
    if(tex>=0)assert(read('Court254/Layer'+tex+'.png').length>100);
    i+=12;
    for(let j=0;j<n;j++,i+=24)for(const k of [0,4,8,16,20])assert(Number.isFinite(scene.readFloatLE(i+k)));
    assert(i<=scene.length);
}
assert(groups.every(v=>v>0));
assert.equal(read('Court254/Minimap.png').readUInt32BE(16),512);
for(const id of ['dukeChest234','dukeTouch234','dukeGift234']){
    const base='Units/'+id,meta=JSON.parse(read(base+'.json')),img=read(base+'.png');
    assert.equal(meta.clips.length,8);
    assert.equal(meta.columns*meta.cellSize,img.readUInt32BE(16));
    assert.equal(meta.rows*meta.cellSize,img.readUInt32BE(20));
    assert(meta.clips.every(c=>c.sourceRow>=0&&c.sourceRow<meta.rows&&c.duration>0));
}
console.log(JSON.stringify({trials,groups},null,2));
