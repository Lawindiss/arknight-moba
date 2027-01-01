'use strict';
const test=require('node:test');
const assert=require('node:assert/strict');
const fs=require('node:fs');
const path=require('node:path');
const read=f=>fs.readFileSync(path.join(__dirname,'../../unity/Assets',f),'utf8');
function session(){
    const source=['Skills/SpringRules','UnitVisuals/FormationVisual','PatriotRules'].map(name=>
        read('Scripts/Battle/'+name+'.cs').match(/Source\s*=\s*@"((?:[^"]|"")*)";/)[1].replaceAll('""','"'));
    const scripts=['Match/Core.bytes','Match/Draft.bytes','Match/Studio.bytes','LocalMatch.js.txt'].map(s=>read('Resources/'+s));
    const game=new Function('module',scripts.concat(source,
        'return {ashCatalog,ashLocalView,ashOrder,ashBeginSolo87,ashStep,ashBeginRoom,ashRoomBroadcastStep,ashUnityTeamView,ashUnitySeatView,current:()=>battle}').join('\n;\n'))({exports:{}});
    game.ashCatalog(JSON.parse(read('Resources/Match/Config.bytes')));
    return game;
}
test('FX projections contain visible casters only and do not expose inventory or private trap data',()=>{
    const g=session();
    const caster={id:'caster',team:'E',kind:'hero',alive:true,hero:'gdglow',gdglow1516:{qReady:true,qRemaining:.5,eRemaining:2,eRadius:6}};
    const input={time:1,units:[caster],roster:[caster],events:[],swireTraps158:[{owner:'hidden',id:'t',team:'A',x:2,z:3,secret:1}]};
    const v=g.ashLocalView(input,'A');
    assert.equal(v.solo102.fields[0].owner,'caster');
    assert.equal(v.units[0].pulse4,2);
    assert.equal(v.roster[0].pulse4,undefined);
    assert.equal(v.gifts4[0].secret,undefined);
    assert.equal(v.gifts4[0].owner,undefined);
    caster.visible=false;
    const hidden=g.ashLocalView(input,'A');
    assert.equal(hidden.units[0].pulse4,undefined);
    assert.equal(hidden.solo102,undefined);
    caster.visible=true;
    input.winner='E';
    assert.equal(g.ashLocalView(input,'A').solo102,undefined);
});
test('room host, compact team and seat broadcasts agree on visible effects and keep trial state private',()=>{
    const g=session();
    const seats=['gdglow','chen','ceobe','exusiai','saria','ulpian','texas2','logos','schwarz','haruka']
        .map((hero,i)=>({hero,id:i?'seat'+i:'local',team:i<5?'A':'E',bot:false}));
    g.ashBeginRoom({map:'sanctuary-forest-185',grandSanctuary:true,team:'A',hero:'gdglow',seats});
    const host=JSON.parse(g.ashRoomBroadcastStep(1)).frame;
    for(const frame of [host,JSON.parse(g.ashUnityTeamView('A')),JSON.parse(g.ashUnitySeatView({team:'A',player:'seat1'}))]){
        assert.equal(frame.solo102?.enabled,true);
        assert.equal(frame.contract35,undefined);
        assert.equal(frame.units.find(u=>u.id==='local').power4,0);
    }
    const enemy=JSON.parse(g.ashUnityTeamView('E'));
    assert.equal(enemy.solo102?.fields?.some(f=>f.owner==='local')||false,false);
    assert.equal(g.current().cc35,undefined);
});

test('operator FX assets fit the APK reader limit',()=>{
    const res=path.join(__dirname,'../../unity/Assets/Resources');
    for(const [name,count] of Object.entries({Idle257:64,Facet257D:65,ScriptFX:6,Dawn124:6,Spring125:18})){
        const dir=path.join(res,'../StreamingAssets',name);
        const files=fs.readdirSync(dir).filter(file=>!file.endsWith('.meta'));
        assert.equal(files.length,count,name);
        for(const file of files){
            const n=fs.statSync(path.join(dir,file)).size;
            assert(n>0 && n<=16*1024*1024,file);
        }
    }
});

test('visible channel owners and public whirlpool survive projection without hidden caster IDs',()=>{
    const g=session();
    const units=[
        {hero:'gdglow',gdglow1516:{qReady:true,eRemaining:2,eRadius:6}},
        {hero:'mlynar',buffs:{mlynar2:{t:5}}},
        {hero:'talulah',talulah202:{channel:{origin:{x:1,z:1},dir:{x:1,z:0},start:0,end:3}}},
        {hero:'gladiia'}
    ].map(u=>({...u,id:u.hero,team:'E',alive:true,kind:'hero'}));
    const view={units,roster:units,time:1,events:[],gladiiaZones171:[{owner:'gladiia',start:0,end:3,phase:'channel'}]};
    assert.deepEqual(g.ashLocalView(view,'A').solo102.fields.map(f=>f.owner),units.map(u=>u.id));
    for(const u of units)u.visible=false;
    const fields=g.ashLocalView(view,'A').solo102.fields;
    assert.equal(fields.length,1);
    assert.equal(fields[0].owner,undefined);
});

for(const room of [false,true])test('Logos Q/E/R effects and ongoing channel state in '+(room?'room':'solo'),()=>{
    const g=session();
    for(const i of [0,1,2]){
        const summons=['flash','ignite'];
        const seats=['logos','gdglow'].map((hero,j)=>({hero,id:j?'enemy':'local',team:j?'E':'A',bot:false,connected:true,summons}));
        const options={team:'A',hero:'logos',map:'prts-duel149h',summons,seats};
        (room?g.ashBeginRoom:g.ashBeginSolo87)(options);
        const m=g.current();
        m.t=27;
        g.ashStep(1);
        for(const u of m.players){
            Object.assign(u,{level:18,points:18,x:u.id==='local'?0:4,z:0});
            m.stats(u);
            u.hp=u.maxHp;
            u.mp=u.maxMp;
        }
        g.ashStep(1);
        assert.ok(m.learn(m.players.find(p=>p.id==='local'),i));
        assert.equal(g.ashOrder({type:'skill',i,p:{x:4,z:0}}),'ok');
        const views=room?[JSON.parse(g.ashRoomBroadcastStep(2)).frame,JSON.parse(g.ashUnityTeamView('A')),
            JSON.parse(g.ashUnitySeatView({team:'E',player:'enemy'}))]:[JSON.parse(g.ashStep(2))];
        for(const frame of views){
            const state=frame.units.find(u=>u.id==='local').logos195;
            assert.equal(state['QER'[i]+'active'],true);
            assert.equal(state.evolved.length,3);
            assert.ok(frame.events.some(e=>e.type==='logos195'+'qer'[i]+'Cast'));
            assert.equal(frame.solo102?.enabled,true);
            if(i===1)assert.equal(state.ETarget,'enemy');
            if(i===2)assert.equal(state.field.arc,240);
        }
    }
});

test('Ray keeps the target selection and aiming phases when projecting ammunition',()=>{
    const {game,duel}=require('./windows-match-fixture.cjs');
    const {learn,cast,m,p}=duel('ray');
    const state=()=>JSON.parse(game.ashStep(2)).units.find(u=>u.id==='local').trio209;
    learn(2);
    cast(2);
    const select=state();
    assert.equal(select.ammo,10);
    assert.equal(select.rPhase,'select');
    assert.ok(select.selectRemaining>0);
    cast(2);
    assert.ok(Math.abs(p.trioState209.aim.end-m.t-.75)<1e-6);
    const aim=state();
    assert.equal(aim.ammo,10);
    assert.equal(aim.rPhase,'aim');
    assert.equal(aim.targetId,'enemy');
    assert.ok(aim.aimRemaining>0 && aim.aimRemaining<=.75);
});
