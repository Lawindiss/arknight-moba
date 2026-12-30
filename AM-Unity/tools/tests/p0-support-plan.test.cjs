'use strict';
// node --test tools/tests/p0-support-plan.test.cjs
const {test}=require('node:test');
const assert=require('node:assert/strict');
const fs=require('node:fs'),path=require('node:path');
const read=file=>fs.readFileSync(path.join(__dirname,'../..',file),'utf8');
const asset=name=>read('unity/Assets/Resources/'+name);
const spring=read('unity/Assets/Scripts/Battle/Skills/SpringRules125.cs').match(/Source=@"([\s\S]*?)"; } }/)[1].replaceAll('""','"');
const source=[read('game/lan-core.cjs'),asset('Match/Draft.bytes'),asset('Match/Studio.bytes'),asset('LocalMatch.js.txt'),spring,
    'return {ashCatalog,ashBeginRoom,ashBeginSolo87,ashLocalTick,ashOrder,match:()=>battle}'].join('\n;\n');
const game=new Function('module',source)({exports:{}});
const config=JSON.parse(asset('Match/Config.bytes'));
const plan=['arena_3865','arena_3111','arena_3071'];
function start(solo,{custom=plan,recommended,auto=true,grandSanctuary=true}={}){
    const heroes=['mudrock','gladiia','eyja','exusiai','saria','ulpian','texas2','logos','schwarz','haruka'];
    const seats=heroes.map((hero,i)=>({id:i===4?'local':'p'+i,team:i<5?'A':'E',hero,summons:['flash',i%5===1?'smite':'heal']}));
    const catalog=!recommended?config:{...config,heroes:{...config.heroes,saria:{...config.heroes.saria,recommendedBuild149m:recommended.slice()}}};
    game.ashCatalog(catalog);
    game[solo?'ashBeginSolo87':'ashBeginRoom']({map:'sanctuary-forest-185',grandSanctuary,team:'A',hero:'saria',seats,scrim:heroes});
    const m=game.match(),p=m.players.find(q=>q.id==='local');
    assert.equal(m.c.balanceP0,grandSanctuary);
    if(custom)assert.equal(game.ashOrder({type:'customBuild171',items:custom.slice()}),'ok');
    if(!auto)return {p,m};
    assert.equal(game.ashOrder({type:'autoEquip171',enabled:true}),'ok');
    game.ashLocalTick();
    assert.deepEqual(p.items,[plan[0]]);assert.equal(p.gold,250);
    return {p,m};
}
function shopCycle(solo){
    for(let i=0;i<(solo?16:32);i++)game.ashLocalTick();
}
function advance(m,p,amount){
    const gold=p.gold,charges=p.shop160.tributes;
    p.shop160.quest=amount-20;m.supportQuest160(p);
    assert.equal(p.shop160.quest,amount);
    assert.equal(p.gold,gold+20);assert.equal(p.shop160.tributes,charges-1);
}
for(const solo of [false,true]){
    test((solo?'20':'40')+' Hz support upgrades keep the saved build progressing through all five rewards',()=>{
        const rewards=config.items.filter(i=>i.quest160&&i.effects160?.support).map(i=>i.id);
        assert.equal(rewards.length,5);assert(rewards.includes('arena_3877'));
        for(const reward of rewards){
            const {p,m}=start(solo);
            // Bring the real tribute handler to each threshold, with an ally nearby.
            for(const [before,after] of [[480,'arena_3866'],[980,'arena_3867']]){
                p.shop160.quest=before;m.supportQuest160(p);
                assert.equal(p.shop160.quest,before+20);assert.deepEqual(p.items,[after]);
                assert.equal(m.autoEquipNext171(p).target,plan[1]);
            }
            assert(m.purchase(p,reward));assert.deepEqual(p.items,[reward]);
            assert.equal(p.gold,290);assert.equal(m.autoEquipNext171(p).target,plan[1]);
            p.gold=6000;
            shopCycle(solo);
            assert.deepEqual(p.items,[reward,...plan.slice(1)]);
            assert.deepEqual(p.customBuild171,plan);
            assert.equal(m.autoEquipNext171(p).done,true);
        }
    });
    test((solo?'20':'40')+' Hz system recommendation also accepts an evolved eye',()=>{
        const {m,p}=start(solo,{custom:null,recommended:plan});
        p.shop160.quest=480;m.supportQuest160(p);p.gold=2000;
        assert.equal(m.autoEquipNext171(p).id,plan[1]);
        shopCycle(solo);
        assert(p.items.includes('arena_3866')&&p.items.includes(plan[1])&&!p.items.includes(plan[0]));
    });
    test((solo?'20':'40')+' Hz selling a completed support reward never blocks the rest of a saved plan',()=>{
        const {m,p}=start(solo);
        advance(m,p,500);advance(m,p,1000);
        assert.equal(game.ashOrder({type:'buy',id:'arena_3877'}),'ok');
        assert.equal(game.ashOrder({type:'sell',id:'arena_3877'}),'ok');
        p.gold=6000;
        assert.equal(game.ashOrder({type:'buy',id:plan[0]}),'rejected');
        assert.equal(m.autoEquipNext171(p).id,plan[1]);
        shopCycle(solo);
        assert.deepEqual(p.items,plan.slice(1));assert.deepEqual(p.customBuild171,plan);
        assert.equal(p.shop160.quest,1000);assert(m.autoEquipNext171(p).done);
    });
    test((solo?'20':'40')+' Hz selling a starter and changing plans preserves progress without forcing another starter',()=>{
        for(const threshold of [0,500,1000]){
            const {m,p}=start(solo,{custom:null,recommended:[plan[1]]});
            if(threshold)advance(m,p,threshold);
            const charges=p.shop160.tributes;
            assert.equal(game.ashOrder({type:'sell',id:p.items[0]}),'ok');
            p.gold=6000;shopCycle(solo);
            assert.deepEqual(p.items,[plan[1]]);
            const gold=p.gold;
            assert.equal(game.ashOrder({type:'customBuild171',items:plan.slice(0,2)}),'ok');
            shopCycle(solo);
            assert.deepEqual(p.items,threshold<1000?[plan[1],plan[0]]:[plan[1]]);
            assert.equal(p.gold,gold-(threshold<1000?400:0));
            assert.equal(p.shop160.quest,threshold);assert.equal(p.shop160.tributes,charges);
            assert(m.autoEquipNext171(p).done);
            assert.equal(game.ashOrder({type:'customBuild171',op:'default'}),'ok');
            shopCycle(solo);assert(m.autoEquipNext171(p).done);
            if(threshold===500){
                advance(m,p,520);assert(p.items.includes('arena_3866'));
            }
        }
    });
    test((solo?'20':'40')+' Hz a planned reward buys the prerequisite once and claims only the first eligible reward',()=>{
        // 3877 occupies another shop group, so both choices fit in a saved plan.
        const custom=['arena_3870','arena_3877',plan[1]];
        const {m,p}=start(solo,{custom,auto:false});
        shopCycle(solo);assert.deepEqual(p.items,[]);
        assert.equal(game.ashOrder({type:'autoEquip171',enabled:true}),'ok');
        game.ashLocalTick();assert.deepEqual(p.items,[plan[0]]);assert.equal(p.gold,250);
        advance(m,p,500);p.gold=3000;shopCycle(solo);
        assert.deepEqual(p.items,['arena_3866',plan[1]]);
        advance(m,p,1000);
        const gold=p.gold;
        shopCycle(solo);
        assert.deepEqual(p.items,[plan[1],custom[0]]);
        assert.equal(p.gold,gold);assert.deepEqual(p.customBuild171,custom);
        assert.equal(game.ashOrder({type:'sell',id:custom[0]}),'ok');
        shopCycle(solo);assert.deepEqual(p.items,[plan[1]]);assert(m.autoEquipNext171(p).done);
    });
    test((solo?'20':'40')+' Hz the quest ring converts in a full inventory with all five ordinary items intact',()=>{
        const parts=Array(5).fill('arena_1028'),reward='arena_3877',custom=[reward,...parts];
        const {m,p}=start(solo,{custom});
        p.gold=6000;shopCycle(solo);
        assert.deepEqual(p.items,[plan[0],...parts]);
        advance(m,p,500);advance(m,p,1000);
        const gold=p.gold;
        assert.deepEqual(m.autoEquipNext171(p),{id:reward,target:reward,cost:0});
        shopCycle(solo);
        assert.deepEqual(p.items,[...parts,reward]);assert.equal(p.gold,gold);
        assert(m.autoEquipNext171(p).done);
    });
}
test('legacy layouts do not infer a support starter from a saved reward',()=>{
    const reward='arena_3870';
    const {m,p}=start(false,{custom:[reward],auto:false,grandSanctuary:false});
    assert.equal(game.ashOrder({type:'autoEquip171',enabled:true}),'ok');
    assert.equal(m.autoEquipNext171(p).target,reward);
    game.ashLocalTick();assert.deepEqual(p.items,[]);
});
