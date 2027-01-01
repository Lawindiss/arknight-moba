'use strict';
const fs = require('node:fs');
const path = require('node:path');
const assert = require('node:assert/strict');
const test = require('node:test');
const read = name => fs.readFileSync(path.join(__dirname,'../../unity/Assets/Resources',name),'utf8');
const id = 'sanctuary-forest-185';
const engine = {exports:{}};
const {geometry,cover} = new Function('module',read('Match/Core.bytes')+'\nreturn {geometry:Arena160,cover:BRUSH9};')(engine);
const api = new Function('module',read('LocalMatch.js.txt')+`
    return {ashCatalog,ashBegin,ashOrder,ashLocalTick,current:()=>({battle,walkGrid})};
`)(engine);
const catalog = JSON.parse(read('Match/Config.bytes'));
api.ashCatalog(catalog);
function begin(dt=.05,training=false,team='A',operator='chen') {
    api.ashBegin({map:id,grandSanctuary:true,hero:operator,team,summons:['flash','heal'],training},dt);
    const {battle,walkGrid}=api.current();
    assert.ok(walkGrid?.current(),`walk grid disabled for layout signature ${battle.nav.laneMapSignature176}`);
    if(training){
        assert.equal(api.ashOrder({type:'training176',action:'controls',ai:false,minions:false,
            jungle:false,clearMinions:true,clearJungle:true}),'ok');
        for(let i=0;i<5.1/dt;i++)api.ashLocalTick();
    }else battle.t=10; // clear the five-second spawn gate
    return {battle,nav:battle.nav,map:battle.map,hero:battle.players.find(p=>p.id==='local'),grid:walkGrid};
}
const distance=(a,b)=>Math.hypot(a.x-b.x,a.z-b.z);

test('live jungle keeps mirrored rotations, three lanes and one connected walk grid',()=>{
    const {battle,map,grid,nav}=begin();
    assert.equal(map.unityJungle,10);
    assert.equal(catalog.maps17[id].map.unityJungle,4,'do not mutate the replay catalog');
    const jungle=map.walls23.filter(w=>w.layout185?.kind==='jungle');
    assert.equal(jungle.length,24);
    const firstSide=jungle.filter(w=>w.id.startsWith('sr-wall-1'));
    assert.equal(firstSide.length,12);
    for(const wall of firstSide){
        const opposite=jungle.find(w=>w.id===wall.id.replace('sr-wall-1','sr-wall-2'));
        assert.ok(opposite);
        assert.equal(wall.points.length,opposite.points.length);
        wall.points.forEach((p,i)=>assert.ok(distance(p,{x:-opposite.points[i].x,z:-opposite.points[i].z})<.001));
    }
    for(const q of [...map.camps,...map.crabs,...map.objectives,...map.brushes])
        assert.ok(grid.point(q.x,q.z),q.id);
    for(const sign of [-1,1])for(const [x,z,u,v] of [
        [-86,14,-69,62],[-86,14,-106,51],[12,89,54,94],[-14,64,-24,41],
        [-95,-44,-106,-72],[84,-85,102,-89],[-133,108,-128,144]
    ])assert.ok(grid.segment({x:x*sign,z:z*sign},{x:u*sign,z:v*sign}),[x,z,u,v].join(','));
    const seen=nav.block.slice(),queue=[nav.cell({x:0,z:0})];
    seen[queue[0]]=1;
    for(let k=0;k<queue.length;k++){
        const i=queue[k],p=nav.point(i);
        for(const j of [i-1,i+1,i-nav.n,i+nav.n]){
            if(seen[j]===0 && grid.segment(p,nav.point(j))){seen[j]=1;queue.push(j);}
        }
    }
    assert.equal(seen.indexOf(0),-1,'inaccessible walk cell');
    // The four lane waypoints inside tower bases are not walkable while their
    // towers stand. Check the full original centerlines after removing them.
    const towers=battle.units.filter(u=>u.kind==='tower');
    assert.equal(towers.length,22);
    for(const t of towers){
        assert.ok(!grid.point(t.x,t.z),t.id+' missing its footprint');
        t.hp=0;t.alive=false;battle.openTower255(t);
        assert.ok(grid.current() && grid.point(t.x,t.z),t.id+' stayed blocked');
    }
    for(const lane of map.lanes)for(let i=1;i<lane.points.length;i++)
        assert.ok(grid.segment(lane.points[i-1],lane.points[i]),lane.id);
});

test('jungle walls keep a ten-unit gap to adjacent ruins and the river bank',()=>{
    const {map}=begin();
    // Measure both ways so a short spur facing a long edge cannot go unnoticed.
    for(const wall of map.walls23)for(const other of map.walls23){
        if(wall===other || (wall.layout185?.kind!=='jungle' && other.layout185?.kind!=='jungle'))continue;
        let gap=Infinity;
        for(const p of wall.points){
            assert.ok(!geometry.inside(p,other.points),`${wall.id} inside ${other.id}`);
            let a=other.points.at(-1);
            for(const b of other.points){
                gap=Math.min(gap,geometry.segment(p,a,b));
                a=b;
            }
        }
        // Permanent ruins and river banks retain the full ten-unit corridor.
        // The new destructible bases leave at least seven units while standing.
        const tower=wall.kind==='towerFootprint'||other.kind==='towerFootprint';
        assert.ok(gap>=(tower?7:10),`${wall.id} to ${other.id} narrowed to ${gap}`);
    }
});

test('both first waves route around standing towers on all three lanes',()=>{
    const {battle,map}=begin(.05,true);
    assert.equal(api.ashOrder({type:'training176',action:'controls',ai:false,minions:true,jungle:false}),'ok');
    // Crystal departures add the segment from the base to the old lane origin.
    for(let i=0;i<520;i++)api.ashLocalTick();
    for(const team of ['A','E'])for(const {id} of map.lanes){
        const wave=battle.units.filter(u=>u.kind==='minion' && u.team===team && u.lane===id);
        assert.ok(wave.length>=3,team+' '+id+' missing wave');
        const advanced=wave.filter(u=>(team==='A'?1:-1)*(u.x+u.z)>-185);
        assert.ok(advanced.length>=3,team+' '+id+' stalled at allied towers');
    }
});

test('new garden beds give cover without breaking the paths through them',()=>{
    const {map,grid}=begin();
    const beds=map.brushes.filter(b=>b.id.startsWith('garden-'));
    assert.equal(beds.length,4);
    for(const bed of beds){
        const target={x:bed.x,z:bed.z,kind:'hero',team:'E'};
        assert.equal(cover.at(map,target),bed);
        const offset=s=>({x:bed.x-Math.sin(bed.a)*s,z:bed.z+Math.cos(bed.a)*s,r:30});
        const outside=offset(bed.rz+1.5);
        assert.ok(grid.segment(outside,offset(-bed.rz-1.5)),bed.id);
        for(const p of bed.points28)assert.ok(grid.segment(target,p),bed.id);
        assert.equal(cover.visible(map,'A',target,[outside],20),false);
        assert.equal(cover.visible(map,'A',target,[offset(1)],20),true);
    }
});

function* contacts(map,fractions,minLength){
    for(const wall of map.walls23.filter(w=>w.layout185?.kind==='jungle')){
        let a=wall.points.at(-1);
        for(const b of wall.points){
            const length=distance(a,b);
            if(length>minLength)for(const side of [-1,1])for(const f of fractions){
                const dx=(b.x-a.x)/length,dz=(b.z-a.z)/length;
                const start={x:a.x+f*(b.x-a.x)-side*.651*dz,z:a.z+f*(b.z-a.z)+side*.651*dx};
                yield {start,dx,dz,side,id:wall.id};
            }
            a=b;
        }
    }
}

test('oblique stick input slides along both sides of each ruin within the walking budget',()=>{
    const {battle,hero,map,nav}=begin();
    let samples=0;
    for(const {start,dx,dz,side,id} of contacts(map,[.5],1.2)){
        if(!nav.walkClear24(start.x,start.z))continue;
        for(let i=0;i<8;i++){
            const x=Math.cos(i*Math.PI/4),z=Math.sin(i*Math.PI/4);
            if((x*dz-z*dx)*side<.3 || Math.abs(x*dx+z*dz)<.27)continue;
            Object.assign(hero,start);
            battle.tickNo++;
            battle.move(hero,start.x+30*x,start.z+30*z,.025);
            assert.ok(distance(hero,start)>.02 && distance(hero,start)<=hero.speed*.025+1e-7,id);
            assert.ok(nav.walkClear24(hero.x,hero.z),id);
            samples++;
        }
    }
    assert.ok(samples>1000);
});

test('held input crosses inside bends without wedging at a segment joint',()=>{
    const {battle,hero,map,grid}=begin();
    let samples=0;
    for(const {start,dx,dz,side,id} of contacts(map,[.13,.5,.87],.8)){
        if(!grid.point(start.x,start.z))continue;
        for(const sign of [-1,1])for(const dt of [.025,.05]){
            const x=.8*sign*dx+.6*side*dz,z=.8*sign*dz-.6*side*dx;
            Object.assign(hero,start);
            let stopped=0;
            for(let i=0;i<.45/dt;i++){
                const {x:fromX,z:fromZ}=hero;
                battle.tickNo++;
                battle.move(hero,fromX+30*x,fromZ+30*z,dt);
                const step=Math.hypot(hero.x-fromX,hero.z-fromZ);
                assert.ok(grid.point(hero.x,hero.z) && step<=hero.speed*dt+1e-7,id);
                stopped=step<.002?stopped+dt:0;
                assert.ok(stopped<=.16,`${id} stalled at ${hero.x}, ${hero.z}`);
            }
            samples++;
        }
    }
    assert.ok(samples>6000);
});

test('a hero pressed into a base corner can reverse or path out on the very next tick',()=>{
    const {battle,hero,grid}=begin();
    // The four intersections of the high ground and the outer boundary are
    // true dead ends. Pushing into both faces must not trap the next input.
    for(const dt of [.05,.025])for(const side of [-1,1])for(const [x,z,dx,dz] of [
        [-154.2,-75.6,-.46,.89],[-75.6,-154.2,.89,-.46]
    ]){
        Object.assign(hero,{x:side*x,z:side*z,path:null,pathGoal:null});
        function push(sign){
            const from={x:hero.x,z:hero.z};
            battle.tickNo++;
            battle.move(hero,from.x+sign*side*dx*20,from.z+sign*side*dz*20,dt);
            assert.ok(grid.point(hero.x,hero.z));
            return distance(hero,from);
        }
        for(let i=0;i<.5/dt;i++)push(1);
        assert.ok(push(1)<.002);
        const corner={x:hero.x,z:hero.z};
        assert.ok(push(-1)>.9*hero.speed*dt);
        Object.assign(hero,corner);
        battle.tickNo++;
        battle.navigate(hero,{x:0,z:0},dt);
        assert.ok(grid.point(hero.x,hero.z));
        assert.ok(distance(hero,corner)>.9*hero.speed*dt);
    }
});

test('a retreating jungler rounds the red camp wall on both sides instead of doubling back',()=>{
    for(const dt of [.025,.05])for(const team of ['A','E']){
        const {battle,hero,grid,map}=begin(dt,false,team);
        const side=team==='A'?1:-1;
        const home=team==='A'?map.allyBase:map.enemyBase;
        // At 5:12 in a 5v5, the red camp kept hitting a low-health bot.
        // Short avoidance goals had it switch direction for ten seconds.
        const start={x:-83.3*side,z:12.05*side};
        Object.assign(hero,start,{bot:true,hp:hero.maxHp*.08,lastHit:battle.t,aiThink:2,
            speed:13.8285,goal:null,target:null,path:null});
        battle.ai(hero,dt);
        battle.t+=.35;
        for(let i=0;i<6/dt;i++){
            const before={x:hero.x,z:hero.z};
            battle.tickNo++;
            battle.t+=dt;
            hero.lastHit=battle.t;
            battle.ai(hero,dt);
            assert.equal(battle.aiState198(hero).mode,'withdraw');
            assert.ok(grid.point(hero.x,hero.z));
            assert.ok(distance(before,hero)<=dt*hero.speed+1e-6);
        }
        assert.ok(distance(start,home)-distance(hero,home)>28,`${team} at ${1/dt} Hz stalled near red`);
    }
});

for(const dt of [.05,.025])test(`short ground clicks and rapid retargets at ${1/dt} Hz`,()=>{
    const {hero,battle}=begin(dt,true);
    Object.assign(hero,{x:0,z:0});
    const click=x=>assert.equal(api.ashOrder({type:'moveTo',x,z:0}),'ok');
    for(const x of [.25,-.6,.4,6]){
        click(x);
        assert.ok(battle.movingForAttack153(hero),'short route treated as stationary');
        for(let i=0;hero.dest && i<1/dt;i++)api.ashLocalTick();
        assert.equal(hero.dest,null);
        assert.ok(distance(hero,{x,z:0})<=.15,`stopped at ${hero.x} before ${x}`);
    }
    const start=hero.x;
    click(start+5);
    click(start-.5);
    api.ashLocalTick();
    assert.ok(hero.x<start,'new short click did not replace previous destination');
    click(hero.x);
    api.ashLocalTick();
    assert.equal(hero.dest,null,'click at feet should stop immediately');
});

for(const dt of [.05,.025])test(`last short click survives attack windup at ${1/dt} Hz`,()=>{
    for(const attack of [{action:'cursorAttack'},{autoAttack199:true}]){
        const {hero,battle}=begin(dt,true);
        const enemy=battle.players.find(p=>p.team!==hero.team);
        Object.assign(hero,{x:0,z:0,cd:0});
        Object.assign(enemy,{x:2,z:0,alive:true,hp:enemy.maxHp});
        assert.equal(api.ashOrder({type:'attack',target:enemy.id,p:{x:2,z:0},...attack}),'ok');
        for(let i=0;i<5 && hero.attack188?.phase!=='windup';i++)api.ashLocalTick();
        assert.equal(hero.attack188?.phase,'windup');
        for(const x of [-3,-.8])assert.equal(api.ashOrder({type:'moveTo',x,z:0}),'ok');
        for(let i=0;i<1/dt;i++)api.ashLocalTick();
        assert.ok(distance(hero,{x:-.8,z:0})<=.15,'buffered click lost after attack');
    }
});

for(const dt of [.05,.025])test(`last click waits for cast or landing at ${1/dt} Hz`,()=>{
    for(const [operator,i] of [['mudrock',1],['hellagur',0],['mon3tr',2]]){
        const {hero,battle}=begin(dt,true,'A',operator);
        Object.assign(hero,{x:0,z:0,level:18,skillLv:[5,5,3]});
        battle.stats(hero);
        hero.mp=hero.maxMp;
        assert.equal(api.ashOrder({type:'skill',i,p:{x:2,z:0}}),'ok',operator);
        api.ashLocalTick();
        for(const x of [8,-5])assert.equal(api.ashOrder({type:'moveTo',x,z:0}),'ok',operator);
        assert.ok(!hero.dest,'started walking during '+operator+' cast');
        api.ashOrder({type:'move',x:0,z:0}); // Idle keyboard samples must not clear the click.
        for(let j=0;j<3/dt;j++)api.ashLocalTick();
        assert.ok(distance(hero,{x:-5,z:0})<=.15,operator+' lost the last click at '+hero.x);
    }
});

test('Texas Q follows a distant click but does not walk back after a short dash aim',()=>{
    for(const x of [-9,-2]){
        const {hero}=begin(.05,true,'A','texas2');
        Object.assign(hero,{x:0,z:0,skillLv:[1,0,0]});
        assert.equal(api.ashOrder({type:'skill',i:0,p:{x:3,z:0}}),'ok');
        assert.equal(api.ashOrder({type:'moveTo',x,z:0}),'ok');
        assert.equal(hero.x,0);
        for(let j=0;j<24;j++)api.ashLocalTick();
        assert.ok(distance(hero,{x:Math.min(-5,x),z:0})<=.15,'unexpected endpoint '+hero.x);
    }
});

test('a cancelled cast must not cause stale movement after crowd control',()=>{
    const {hero}=begin(.05,true,'A','mudrock');
    Object.assign(hero,{x:0,z:0,skillLv:[1,1,0]});
    assert.equal(api.ashOrder({type:'skill',i:1,p:{x:2,z:0}}),'ok');
    assert.equal(api.ashOrder({type:'moveTo',x:5,z:0}),'ok');
    hero.stun=.35;
    for(let j=0;j<20;j++)api.ashLocalTick();
    assert.ok(distance(hero,{x:0,z:0})<=.15);
});

for(const dt of [.05,.025])test(`click paths round wall ends and the boss pit at ${1/dt} Hz`,()=>{
    const {hero,grid}=begin(dt,true);
    // Actual click orders that used to stall near a wall tip or a tiny last turn.
    for(const [x,z,u,v] of [
        [-102.37537510693073,-74.59355039522052,-86.51762816123664,-25.30925274360925],
        [24.4155290722847,-84.81464182958007,-42.688260758295655,-67.53287239465863],
        [-97.64953315258026,-32.51448517665267,-49.105906495824456,-39.30413252208382],
        [51.1491134762764,-5.234587546437979,1.4611177798360586,-63.221688703633845]
    ]){
        Object.assign(hero,{x,z});
        assert.equal(api.ashOrder({type:'moveTo',x:u,z:v}),'ok');
        const goal=hero.dest;
        assert.ok(goal);
        for(let i=0;i<20/dt && hero.dest;i++){
            const start={x:hero.x,z:hero.z};
            api.ashLocalTick();
            assert.ok(grid.point(hero.x,hero.z));
            assert.ok(distance(hero,start)<=hero.walkUsed24+1e-7);
        }
        assert.equal(hero.dest,null);
        assert.ok(distance(hero,goal)<=1.1,`stopped early at ${hero.x}, ${hero.z}`);
    }
});
