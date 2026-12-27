'use strict';
// UNITY-MIG-06 R4. Exercise the same core, bridge, command and snapshot paths
// used by the Windows client. Fixtures set inventory, balance and UC06 owners.
const assert=require('node:assert/strict'),fs=require('node:fs'),path=require('node:path'),
    vm=require('node:vm'),crypto=require('node:crypto');
const dir=path.resolve(__dirname,'../../unity/Assets/Resources');
const game=vm.createContext({module:{exports:{}}}), digest={};
function read(file){
    const bytes=fs.readFileSync(path.join(dir,file));
    digest[file]=crypto.createHash('sha256').update(bytes).digest('hex');
    return bytes.toString();
}
for(const file of ['Match/Core.bytes','Match/Draft.bytes','Match/Studio.bytes','LocalMatch.js.txt'])
    vm.runInContext(read(file),game,{filename:file});
const config=JSON.parse(read('Match/Config.bytes'));
game.ashCatalog(config);
const evalVM=expr=>vm.runInContext(expr,game);
evalVM('Math.random=(()=>{let seed=42166;return ()=>((seed=(Math.imul(seed,1664525)+1013904223)>>>0)/4294967296);})();');
const quote=evalVM('SYSTEMS.quote');
const report={digest,scope:'Embedded rules in Node VM. Prepared inventories, UC06 grants and fountain placement. No Unity graphics, human input or socket transport.',scans:[],checks:[]};
const boot='arena_1001',sword='arena_1037';
const defaults={team:'A',hero:'chen',map:'sanctuary-forest-185',hexMode:true,summons:['flash','smite']};
function start(mask,opts={}){
    game.ashBegin({...defaults,...opts});
    const m=evalVM('battle'), me=m.players.find(p=>p.id==='local'), foe=m.players.find(p=>p.team!==me.team);
    if(mask&1)assert(m.hexGrant206(me,'UC06'));
    if(mask&2)assert(m.hexGrant206(foe,'UC06'));
    assert.equal(m.hexShopMultiplier206(me),[1,.5,1.2,.6][mask]);
    return {m,me,foe};
}
function command(type,value={},player='local'){
    assert.equal(game.ashRemoteOrder({player,order:{type,...value}}),'ok',type+' '+JSON.stringify(value));
}
const plan=(...items)=>command('customBuild171',{items});
const auto=(enabled=true)=>command('autoEquip171',{enabled});
const own=(frame,id='local')=>frame.units.find(p=>p.id===id);
const step=(ticks=0)=>own(JSON.parse(game.ashStep(ticks)));
const products=config.items.filter(game.module.exports.CustomBuild171.purchasable);
const base=new Map(config.items.map(it=>[it.id,it]));
for(const mask of [0,1,2,3]){
    const {m,me}=start(mask);
    const factor=m.hexShopMultiplier206(me);
    const priced=config.items.map(it=>({...it,cost:Math.ceil(it.cost*factor)}));
    let exact=0,missing=0,deep=0,repeated=0,underpaid=0;
    for(const item of products){
        plan(item.id);
        const stocks=[[]],parts=item.recipe??[];
        if(parts.length>1)stocks.push(parts.slice(0,1));
        if(parts.length)stocks.push(parts.slice());
        const nested=parts.find(id=>base.get(id).recipe?.length);
        if(nested)stocks.push([base.get(nested).recipe[0]]);
        for(const owned of stocks){
            const expected=quote(priced,owned,item.id);
            assert(!expected.full && !expected.conflict);
            const due=expected.cost;
            // At the threshold, the planner must buy the entire upgrade and
            // the real authoritative transaction must consume exactly this amount.
            me.gold=due;me.items=owned.slice();
            const next=m.autoEquipNext171(me);
            assert.equal(next.id,item.id,JSON.stringify({factor,id:item.id,owned,due,next}));
            assert.equal(next.cost,due);
            const bought=m.purchase(me,item.id);
            if(item.quest160&&!owned.includes('arena_3867')){
                assert(!bought && me.gold===due);missing++;continue;
            }
            assert(bought && me.gold===0);
            assert.deepEqual(Array.from(me.items),expected.rest.concat(item.id));
            exact++;
            if(nested && owned[0]===base.get(nested).recipe[0])deep++;
            if(new Set(parts).size!==parts.length && owned.length===parts.length)repeated++;
            if(!due)continue;
            me.gold=due-1;me.items=owned.slice();
            assert.notEqual(m.autoEquipNext171(me).id,item.id);
            assert(!m.purchase(me,item.id) && me.gold===due-1);
            underpaid++;
        }
    }
    assert(exact && missing && repeated && deep && underpaid);
    report.scans.push({factor,products:products.length,exact,missing,deep,repeated,underpaid});
}
for(const mask of [0,1,2,3]){
    const {m,me}=start(mask);
    const cost=Math.ceil(875*m.hexShopMultiplier206(me));
    plan(sword);auto();me.items=[];me.gold=cost-1;
    const first=step(1);
    assert.equal(first.autoShop.next,sword);
    assert.equal(first.autoShop.cost,cost);
    assert.equal(first.items.length,0);
    me.gold=cost;
    assert.equal(step(14).items.length,0,'early scan');
    const after=step(1);
    assert.deepEqual(after.items,[sword]);
    assert.deepEqual(after.autoShop.bought,[sword]);
    assert(after.autoShop.done && me.gold===0);
}
report.checks.push('4 prices, one coin short, exact buy at the next 0.75 s scan');
{
    const {m,me,foe}=start(0);
    plan(boot);auto();me.items=[];me.gold=180;
    assert.equal(step(1).autoShop.cost,300);
    assert(m.hexGrant206(foe,'UC06'));
    assert.equal(step(15).autoShop.cost,360);
    assert(m.hexGrant206(me,'UC06'));
    const after=step(15);
    assert.deepEqual(after.items,[boot]);assert.equal(me.gold,0);
    assert.deepEqual(after.autoShop.bought,[boot]);
}
report.checks.push('same balance and build, enemy price +20%, then both modifiers at 60%');
{
    const {me}=start(1);
    plan('arena_3031');auto();me.items=[sword];me.gold=1312;
    const u=step(1);
    assert.deepEqual(u.items,['arena_3031']);
    assert.deepEqual(u.autoShop.bought,['arena_3031']);assert.equal(me.gold,0);
}
report.checks.push('3500 × 0.5 minus the individually rounded 875 × 0.5 costs 1312');
{
    const {me}=start(2);
    plan('arena_3035');auto();me.items=[];me.gold=1450;
    const before=step(1);
    assert.deepEqual(before.items,['arena_1036','arena_1036']);
    assert.deepEqual(before.autoShop.bought,before.items);
    assert.equal(before.autoShop.next,'arena_3035');assert.equal(before.autoShop.cost,900);
    assert.equal(me.gold,610);
    me.gold=900;
    const after=step(15);
    assert.deepEqual(after.items,['arena_3035']);assert.equal(me.gold,0);
}
report.checks.push('price increase buys two affordable components instead of a rejected full purchase');
{
    const {me,m}=start(1);
    step(129); // Moving away is constrained until initial deployment ends.
    const at={x:me.x,z:me.z};
    plan(boot);auto();me.items=[];me.gold=150;
    me.x=me.z=0;
    m.autoEquipUpdate171();assert(!me.items.length);
    Object.assign(me,at);auto(false);
    m.autoEquipUpdate171();assert(!me.items.length);
    auto();m.autoEquipUpdate171();assert.deepEqual(Array.from(me.items),[boot]);
    me.x=me.z=0;m.autoEquipUpdate171();assert(!step().autoShop);
    Object.assign(me,at);m.autoEquipUpdate171();
    assert(!step().autoShop.bought);
}
report.checks.push('no purchase when disabled or outside fountain, no stale receipt after re-entry');
{
    const {me}=start(0,{training:true,hexMode:false,hero:'ulpian'});
    auto();
    const u=step(1);
    assert(u.autoShop.inside && u.autoShop.bought.length && me.gold<650);
}
report.checks.push('standard training spawn defaults and receipt');
{
    const seats=[
        {id:'local',team:'A',hero:'chen',summons:['flash','heal']},
        {id:'guest1',team:'E',hero:'exusiai',summons:['flash','heal']}];
    const {me}=start(1,{seats,record:true});
    plan(sword);auto();me.gold=438;me.items=[];
    const first=step(1);
    assert.deepEqual(first.customBuild171,[sword]);
    assert.deepEqual(first.autoShop.bought,[sword]);
    const team=JSON.parse(game.ashUnitySeatView({team:'A',player:'local'}));
    assert.deepEqual(own(team).autoShop.bought,[sword]);
    const token=own(team).hex254.token;
    function opponent(f){
        assert(!token || !JSON.stringify(f).includes(token));
        for(const row of [...f.roster,...f.units]){
            if(row.id==='local')assert(!row.autoShop && !row.customBuild171 && !row.autoEquip171);
        }
    }
    opponent(JSON.parse(game.ashUnitySeatView({team:'E',player:'guest1'})));
    opponent(JSON.parse(game.ashTeamView('E')));
    const synthetic={units:[first],roster:[first]};
    const fromOpponent=game.ashLocalView(synthetic,'E');
    assert(!own(fromOpponent).autoShop && !own(fromOpponent).customBuild171);
    const asLegacy=game.ashPresentationView(synthetic,'E');
    assert(!own(asLegacy).autoShop && !own(asLegacy).customBuild171);
    assert(first.autoShop.inside && first.customBuild171.length);
    step(6);
    const meta=JSON.parse(game.ashFinishReplay()),chunk=JSON.parse(game.ashDrainReplay());
    game.ashOpenReplay(meta);game.ashReadChunk(chunk);
    const replay=JSON.parse(game.ashReplayFrame({time:.3,previous:-1,team:'E'}));
    opponent(replay);
    const all=JSON.parse(game.ashReplayFrame({time:.3,previous:-1,team:'all'}));
    opponent(all);assert.deepEqual(own(all).items,[sword]);
}
report.checks.push('private plan, public inventory, team receipt, no opponent planning data or token in opposing view and replay');
if(process.argv[2])fs.writeFileSync(process.argv[2],JSON.stringify(report,null,2)+'\n');
console.log('UNITY_AUTO_SHOP_PASS',report.checks.length,'groups',report.scans.reduce((n,x)=>n+x.exact,0),'exact purchases');
