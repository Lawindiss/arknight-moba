'use strict';
// Exercise the same fixed tick used by both host and offline matches.
const fs=require('node:fs'),path=require('node:path'),vm=require('node:vm');
const assert=require('node:assert/strict');
const read=name=>fs.readFileSync(path.join(__dirname,'../../unity/Assets/Resources',name),'utf8');
const game=vm.createContext({module:{exports:{}}});
for(const name of ['Match/Core.bytes','Match/Draft.bytes','Match/Studio.bytes','LocalMatch.js.txt'])
    vm.runInContext(read(name),game,{filename:name});
const {Match,ReplayCodec165:codec}=game.module.exports;
const cfg=JSON.parse(read('Match/Config.bytes'));
game.ashCatalog(cfg);
const setMatch=vm.runInContext('(m)=>{battle=m;walkGrid=null;}',game);
const canon=list=>list.map(x=>[x.kind,x.x,x.z,x.r].join(':')).sort().join(',');
function exercise(hero) {
    const match=new Match(structuredClone(cfg),[{hero,id:'local',name:'Host22',team:'A'},
        {hero:'eyja',id:'guest1',name:'Guest22',team:'E'}],{fillAI:true});
    setMatch(match);
    const chunks=[],views=new Map();
    match.startReplay165((_,chunk)=>chunks.push(structuredClone(chunk)),{mode:'unity'});
    for(let i=1;i<=800;i++){
        game.ashLocalTick();
        if(i%2===0)views.set(i,['A','E'].map(team=>{
            const live=match.snapshot(team);
            return [team,canon(live.vision),live.units.map(u=>u.id).sort().join(',')];
        }));
    }
    match.finishReplay165();
    let count=0,prior=-1;
    for(const chunk of chunks){
        let rec=null;
        for(const frame of chunk.frames){
            rec=codec.decode(rec,frame);
            const tick=Math.round(rec.time*20);
            assert(tick>prior,'duplicate or reordered frame'); prior=tick;
            if(!tick)continue;
            for(const [team,circles,ids] of views.get(tick)){
                assert.equal(canon(rec.visionTeams165[team]),circles,'vision: '+hero+' '+team+' '+tick);
                assert.equal([...rec.visibleTeams165[team]].sort().join(','),ids,'visibility: '+team+' '+tick);
            }
            count++;
        }
    }
    assert.equal(count,400);
    console.log('MATCHED',hero,count,'frames on each team');
}
exercise('chen');
exercise('gladiia');
const calls=[];
const mock={replay165:{},tick(){this.gladiiaReplayRequest171={capture:true,force:true,finishReason:'won'};calls.push('tick');},
    captureReplay165(force){assert(force);assert(!this.gladiiaReplayGate171);calls.push('capture');},
    finishReplay165(reason){calls.push(reason);}};
setMatch(mock);
game.ashLocalTick();
mock.tick=function(){this.gladiiaReplayRequest171={capture:true};throw Error('failed step');};
assert.throws(()=>game.ashLocalTick(),/failed step/);
assert(!mock.gladiiaReplayGate171 && !mock.gladiiaReplayRequest171);
assert.deepEqual(calls,['tick','capture','won']);
console.log('REPLAY_TIMING22_PASS');
