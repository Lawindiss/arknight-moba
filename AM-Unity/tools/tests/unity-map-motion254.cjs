'use strict';
// node tools/tests/unity-map-motion254.cjs
// Differential model of the C# projection, run on the actual embedded VM's
// 5v5 visibility and combat streams. Counters are work estimates, not frame times.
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

vm.runInContext('Math.random=(()=>{let seed=42205;return ()=>((seed=(Math.imul(seed,1664525)+1013904223)>>>0)/4294967296);})();',game);
const {map}=JSON.parse(game.ashBegin({map:'sanctuary-forest-185',team:'A',hero:'chen',summons:['flash','ignite']}));
const N=192,lights=new Float32Array(N*N),dx=2*map.halfX/N,dz=2*map.halfZ/N;
const stats={ticks:0,fogSamples:0,pixels:0,gradientPixels:0,changedFrames:0,events:0,fullVisits:0,remainingVisits:0,comparedActors:0};
let prev=null;
function fog(sources) {
    lights.fill(0);
    for(const s of sources){
        if(s.r<=0)continue;
        const f=Math.min(10,s.r*.65),inner=s.r-.35*f,outer=s.r+.65*f,x=(s.x+map.halfX)/dx-.5,y=(s.z+map.halfZ)/dz-.5;
        const x0=Math.max(0,Math.ceil(x-outer/dx)),x1=Math.min(N-1,Math.floor(x+outer/dx));
        const y0=Math.max(0,Math.ceil(y-outer/dz)),y1=Math.min(N-1,Math.floor(y+outer/dz));
        for(let j=y0;j<=y1;j++)for(let i=x0;i<=x1;i++){
            const k=j*N+i;
            if(lights[k]>=1)continue;
            const d2=((i-x)*dx)**2+((j-y)*dz)**2;
            if(d2>=outer*outer)continue;
            if(d2<=inner*inner)lights[k]=1;
            else lights[k]+=((outer-Math.sqrt(d2))/f)**2;
        }
    }
    const original=new Uint8Array(lights.length);
    let changed=!prev;
    for(let i=0;i<lights.length;i++){
        const t=lights[i],p=sources.length?Math.min(1,t):1;
        original[i]=Math.round(164*(1-p*p*(3-2*p)));
        const updated=!sources.length||t>=1?0:t<=0?164:Math.round(164*(1-t*t*(3-2*t)));
        assert.equal(updated,original[i]);
        if(!changed && updated!==prev[i])changed=true;
        if(t>0&&t<1)stats.gradientPixels++;
    }
    stats.fogSamples++;stats.pixels+=lights.length;stats.changedFrames+=+changed;
    prev=original;
}
let sequence=0,tracked=new Map();
function compare(frame){
    const prior=sequence,events=frame.events;
    let skip=0;
    while(skip<events.length&&events[skip].id<=prior)skip++;
    for(const e of events)if(e.time<=frame.time)sequence=Math.max(sequence,e.id);
    const next=new Map();
    for(const u of frame.units){
        if(!u.alive||!['hero','minion','summon'].includes(u.kind))continue;
        const last=tracked.get(u.id)||0;
        function visit(start){
            let seen=last;
            const ids=[];
            for(let i=start;i<events.length;i++){
                const e=events[i];
                if(e.id<=seen||e.time>frame.time+.0001)continue;
                seen=e.id;ids.push(e.id);
            }
            return {seen,ids};
        }
        const start=last>=prior?skip:0,actual=visit(start);
        assert.deepEqual(actual,visit(0));
        next.set(u.id,actual.seen);
        stats.fullVisits+=events.length;stats.remainingVisits+=events.length-start;stats.comparedActors++;
    }
    tracked=next;stats.events+=events.length;stats.ticks++;
}
game.ashStep(900);
for(let tick=0;tick<210;tick++){
    const frame=JSON.parse(game.ashStep(1));
    if(tick%3===0)fog(frame.vision);
    compare(frame);
}
assert(stats.fullVisits>stats.remainingVisits && stats.gradientPixels<stats.pixels);
console.log(JSON.stringify({arena:'sanctuary-forest-185',seed:42205,...stats}));
tracked.clear();sequence=0;
const sample={id:'new',alive:true,kind:'hero'};
for(const [time,ids] of [[6,[3,2,4]],[6,[3,2,4]],[7,[1,5,4,3]],[8,[5,8,7]],[11,[8,7,11]]]){
    compare({time,units:[sample],events:ids.map(id=>({id,time:id===8?10:time}))});
}
fog([]);fog([]);fog([{x:0,z:0,r:7}]);fog([{x:0,z:0,r:7}]);
console.log('OK: duplicated / reordered / future events, reveal-all, empty and unchanged views');
