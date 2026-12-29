'use strict';
// From AM-Unity: node docs/balance/operator-audit.cjs
// --write replaces only the companion CSV. --roster, --probes, --targets or --builds runs a subset.
const fs = require('node:fs');
const path = require('node:path');
const assert = require('node:assert/strict');
const {read,digests} = require('./match-lab.cjs');
const resource = f => read('unity/Assets/Resources/' + f);
const core = resource('Match/Core.bytes');
const catalog = JSON.parse(resource('Match/Config.bytes'));
const cards = JSON.parse(resource('FrontEnd/Roster.json')).heroes;
const src = read('unity/Assets/Scripts/Battle/SpringRules125.cs').match(/Source=@"([\s\S]*?)"; } }/);
assert(src, 'SpringRules125.Source missing');
assert.equal(core, read('game/lan-core.cjs'), 'Sync Core.bytes before comparing');
const source = JSON.parse(read('game/lan-config.json'));
for (const key of ['heroes','items']) assert.deepEqual(catalog[key],source[key], 'Check sync of ' + key);
const output = (...args) => console.log(...args);
const round = n => +n.toFixed(3);
const stages = [[1,650],[6,3500],[11,8500],[18,18000]];
const offers = {
    theresis:{hp:1280,hpPer:92,ad:88,adPer:4,armor:36,armorPer:3.8,mr:32,mrPer:1.5,as:.8,asPer:.023,haste:10,mpRegen:8},
    duke234:{hp:1120,hpPer:84,ad:82,adPer:3.8,ap:12,armor:26,armorPer:3.4,mr:30,mrPer:1.5,as:.75,asPer:.022,haste:5},
    exusiai:{hp:820,hpPer:75,ad:100}
};
function replaceOnce(s, before, after) {
    assert.equal(s.split(before).length, 2, 'Re-audit candidate fixture ' + before);
    return s.replace(before,after);
}
// B, C and D are isolated 5v5 counterfactuals in memory. Never write game sources.
function build(variant) {
    const config = {...catalog, heroes:structuredClone(catalog.heroes)};
    let rules = core, seed = 0;
    if (variant !== 'A') for (const [id, values] of Object.entries(offers)) Object.assign(config.heroes[id].base,values);
    if (variant === 'C' || variant === 'D') {
        rules = replaceOnce(rules, 'const allTrue=shield(m,p);', 'const allTrue=false;');
        rules = replaceOnce(rules, 'e: { shield:[.30,.35,.40,.45,.50]', 'e: { shield:[.20,.23,.26,.29,.32]');
        rules = replaceOnce(rules, 'const hq51=this.heal(p,p.maxHp*.06,p)', 'const hq51=this.heal(p,p.maxHp*.05,p)');
    }
    if (variant === 'D') {
        rules = replaceOnce(rules, 'q: { ad:[2.4,2.6,2.8,3,3.2]', 'q: { ad:[2.4,2.6,2.8,2.9,3]');
    }
    const math = Object.create(Math);
    math.random = () => (seed=(Math.imul(seed,1664525)+1013904223)>>>0)/4294967296;
    const code = [rules, resource('Match/Draft.bytes'),resource('Match/Studio.bytes'),resource('LocalMatch.js.txt'),
        src[1].replaceAll('""','"'), 'return {ashCatalog,ashOrder,ashBeginRoom,ashBeginSolo87,match:()=>battle,AI_POOL167,SYSTEMS,api:module.exports}'];
    const g = new Function('module','Math',code.join('\n;\n'))({exports:{}},math);
    g.defaultIds = JSON.parse(g.ashCatalog(config)).heroes.map(h => h.id);
    g.ids = g.api.Match.theresisTrialRules.humanPool(config.heroes,[{theresisTrialUnlocked:true,dukeTrialUnlocked:true}]);
    g.open = (id, {enemy='chen', solo=false, allies=[], summons=['flash','heal']}={}) => {
        seed = 79527;
        const team = (key,heroes) => [...new Set([...heroes,'chen','bagpipe','logos','typhon','haruka','ines','zuole'])]
            .slice(0,5).map((hero,i)=>({id:key+i, name:hero, hero, team:key, summons,
                theresisTrialUnlocked:true,dukeTrialUnlocked:true}));
        const seats=[...team('A',[id,...allies]),...team('E',[enemy])];
        seats[0].id='local';
        g[solo?'ashBeginSolo87':'ashBeginRoom']({hero:id,team:'A',map:'sanctuary-forest-185',grandSanctuary:true,summons,seats});
        const m=g.match(), p=m.players[0], u=m.players[5], dt=solo ? .05 : .025;
        assert.equal(m.players.length,10);
        assert.equal(p.hero,id); assert.equal(u.hero,enemy);
        assert(!m.hex206.enabled && m.c.unitySkills256 && !m.c.training176 && !m.players.some(q=>q.bot));
        assert.equal(m.map.unityJungle,10);
        assert.equal(!!m.c.pcOffline256,solo);
        const initialAS = Number.isFinite(p.as) && Number.isFinite(p.atkCd);
        m.tick(dt); // Finish initial stat and pet deployment.
        m.t=30; m.wave=999; // Skip the fountain boost, waves, timed gold and XP.
        return {m,p,u,dt,initialAS};
    };
    return g;
}
function restore(m,p) {
    m.stats(p);p.hp=p.maxHp;p.mp=p.maxMp;m.stats(p);
}
function level(g,m,p,lv) {
    for(let n=1;n<=lv;n++) {
        if(n>1) {p.xp=g.SYSTEMS.xpNeed(p.level);m.levelUp(p);}
        while(p.points>0) assert([2,0,1,3].some(i=>m.learn(p,i)),p.hero+' learn '+n);
    }
    assert.equal(p.level,lv); restore(m,p);
}
function equip(m,p,gold) {
    p.gold=gold;
    for(let k=0;k<32;k++) {
        const next=m.autoEquipNext171(p);
        if(!next.id) break;
        assert(m.purchase(p,next.id),p.hero+' purchase '+next.id);
    }
    assert(p.gold>=0 && !m.autoEquipNext171(p).id);
    restore(m,p);
}
function stats(p) {
    const v=[p.maxHp,p.ad,p.ap,p.armor,p.mr,p.as,p.range,p.speed,p.haste,p.maxMp,p.critChance,p.itemStats160.tenacity||0];
    assert(v.every(Number.isFinite),p.hero+' nonfinite');
    return v.map(round);
}
function distribution(rows,k) {
    const sorted=rows.map(r=>r[k]).sort((a,b)=>a-b);
    return [0,.1,.5,.9,1].map(f=>{
        const i=f*(sorted.length-1), lo=Math.floor(i);
        return round(sorted[lo]+(i-lo)*(sorted[Math.ceil(i)]-sorted[lo]));
    });
}
function roster(g) {
    const fields=['HP','AD','AP','护甲','法抗','攻速','射程','移速','急速','资源上限','暴击率','韧性'];
    const header=['ID','名称','准入','前端职业','AI分路表','等级','技能等级及属性强化','推荐总价','预算','已花','买入ID',
        ...fields.map(f=>'裸装'+f),...fields.map(f=>'配装'+f)];
    const lines=[header], odd=new Set(), plans=new Set(), unassigned=[];
    output('普通池 / 解锁后 / 商店可见',g.defaultIds.length,g.ids.length,catalog.items.filter(i=>!i.hidden160).length);
    for(const [lv,money] of stages) {
        const bare=[], geared=[];
        for(const id of g.ids) {
            const {m,p,initialAS}=g.open(id);
            if(!initialAS)odd.add(id);
            const plan=g.api.AutoEquip171.plan(m,p);
            const price=plan.reduce((s,key)=>s+m.c.items.find(it=>it.id===key).cost,0);
            plans.add(plan.join(' '));
            level(g,m,p,lv);
            const base=stats(p);
            equip(m,p,money);
            const after=stats(p);
            if(lv===18)assert.deepEqual(p.items,plan,'Final plan '+id);
            const standard=g.defaultIds.includes(id);
            const routes=g.AI_POOL167.roles.filter(role=>g.AI_POOL167.lanes[role].includes(id));
            if(standard){
                if(lv===1 && !routes.length)unassigned.push(id);
                bare.push(base);geared.push(after);
            }
            lines.push([id,m.c.heroes[id].name,standard?'普通':'试炼解锁',cards.find(h=>h.id===id).role,
                standard?routes.join(' / ')||'回退 mid':'不参与',lv,[...p.skillLv,p.passiveLv].join(' | '),
                price,money,round(money-p.gold),p.items.join(' '),...base,...after]);
        }
        for(const [label,batch] of [['裸装',bare],['配装',geared]])
            output(lv,label,'[最小 P10 中位 P90 最大]',JSON.stringify(Object.fromEntries(
                fields.slice(0,8).map((v,k)=>[v,distribution(batch,k)]))));
    }
    output('初始攻速异常', [...odd], '无明确分路', unassigned, '实际推荐模板',plans.size);
    const csv='\ufeff'+lines.map(row=>row.map(v=>typeof v==='number'?v:'"'+String(v).replaceAll('"','""')+'"').join(',')).join('\r\n')+'\r\n';
    const target=path.join(__dirname,'operator-roster.csv');
    if(process.argv.includes('--write'))fs.writeFileSync(target,csv);
    else assert(fs.readFileSync(target,'utf8').replaceAll('\r\n','\n')===csv.replaceAll('\r\n','\n'),'Roster changed');
    output('数据行',lines.length-1);
}
function encounter(g,id,{lv=1,money=0,d=6,loadout=[],defense=[],plan=null,...opts}={}) {
    const x=g.open(id,opts),{m,p,u,dt}=x;
    if(plan)assert(m.intent(p.id,{type:'customBuild171',items:plan.map(code=>'arena_'+code)}));
    for(const q of [p,u]) {
        level(g,m,q,lv);
        if(money)equip(m,q,money);
        for(const item of (q===p?loadout:defense)){
            q.gold+=10000;assert(m.purchase(q,'arena_'+item));
        }
        restore(m,q);
    }
    p.x=p.z=0;u.x=d;u.z=0;
    m.tick(dt);m.events.length=0;
    const start=m.t;
    const order=cmd=>assert.equal(g.ashOrder(cmd),'ok',id+' '+JSON.stringify(cmd));
    const aim=t=>({x:t.x,z:t.z,target:t.id});
    return {...x,
        step(seconds){for(let i=0;i<Math.round(seconds/dt);i++)m.tick(dt);},
        skill(i,t=u){order({type:'skill',i,p:aim(t),target:t.id});},
        attack(){order({type:'attack',target:u.id,p:aim(u)});},
        hits(){return m.events.filter(e=>e.type==='hit' && e.to===u.id).map(e=>[round(e.time-start),e.from,e.n,e.damageType160]);}
    };
}
function burst(g,variant,lv,money,solo=false,ultimate=false,enemy='chen') {
    const {m,p,u,step,skill,hits}=encounter(g,'theresis',{lv,money,solo,enemy});
    if(lv>=2){skill(1);step(.25);}
    const shield=p.theresis.shield?.value||0;
    if(ultimate){skill(2);step(.25);}
    skill(0);step(.75);
    if(u.alive)skill(0);
    if(ultimate){step(.75);if(u.alive)skill(0);}
    step(1);
    const sample={盾:round(shield),目标:enemy,敌HP:u.maxHp,剩余:round(u.hp),敌余盾:round(u.shield||0),末击:hits().at(-1)?.[0],
            失血百分比:round(100*(1-u.hp/u.maxHp)),真伤:hits().filter(h=>h[3]==='true').reduce((s,h)=>s+h[2],0),
            盾吸收真伤:m.events.filter(e=>e.type==='hit'&&e.to===u.id&&e.damageType160==='true').reduce((s,e)=>s+(e.absorbed171||0),0),
            复活装:!!u.shop160?.reviving,存储延伤:!!m.burns160?.size};
    if (lv===18) {
        // The post-hit readout precedes 6333's last instalment and 3026's revival.
        step(4.5);sample['7.5秒剩余']=round(u.hp);sample['延伤已结清']=!m.burns160?.size;
        assert(sample['延伤已结清']);
    }
    output('特雷西斯',variant,solo?'单机':'房主',lv,money,ultimate?'E R QQQ':lv>=2?'E QQ':'QQ',JSON.stringify(sample));
    return sample;
}
function targets(g,variant) {
    const samples={};
    for (const enemy of ['hsguma','chen','typhon','logos']) {
        if (variant !== 'D') burst(g,variant,6,0,false,true,enemy);
        samples[enemy]=burst(g,variant,11,8500,false,true,enemy);
    }
    return samples;
}
function compareShields(c,d) {
    // With 3053 equipped, a smaller third Q delays the shield trigger by one hit.
    const hpAndShield=s=>s.剩余+s.敌余盾;
    assert(c.chen.剩余>d.chen.剩余 && hpAndShield(c.chen)<hpAndShield(d.chen),'Re-check 3053 threshold');
    assert(c.chen.盾吸收真伤>d.chen.盾吸收真伤);
}
function shots(g,variant,id,charged=false,solo=false) {
    const {m,p,u,attack,hits,skill,step}=encounter(g,id,{solo});
    p.hp=p.maxHp*.4;const initial=p.hp;
    if(charged){skill(0,u);step(.2);}
    attack();step(charged?5.6:6);
    const n=m.events.filter(e=>e.type==='exusiaiAmmoHeal51').length;
    if(charged)assert.equal(n,6);
    output(id,variant,solo?'单机':'房主',charged?'强化6发':'6秒普攻',JSON.stringify({
        总伤:round(u.maxHp-u.hp),净回复:round(p.hp-initial),命中段数:hits().length,末击:hits().at(-1)?.[0],
        弹药治疗:n}));
}
function mechanics(g) {
    for(const solo of [false,true]) {
        const {m,p,skill,step}=encounter(g,'nearl2',{lv:6,solo});
        skill(2);step(3.25);
        assert(p.shield>0 && m.events.some(e=>e.action==='rArrival'));
        output('耀骑士临光',solo?'单机':'房主','配置 / 实得比例 / 盾 / HP',
            m.c.heroes.nearl2.mechanics167.r.shield,round(p.shield/p.maxHp),p.shield,p.maxHp);
    }
    for (const id of ['ascln','chen'])for(const defense of [[],[3111],[3111,3053]]) {
        const {u,skill,step,dt}=encounter(g,id,{lv:6,defense});
        skill(id==='chen'?0:1);
        for(let i=0;i<10 && !(u.stun>0);i++)step(dt);
        output(id,'韧性 / 初始眩晕',u.itemStats160.tenacity||0,round(u.stun));
    }
    for(const enemy of ['chen','hsguma','ulpian']) {
        const {m,p,u}=encounter(g,'chen',{enemy});
        m.damage(p,u,200,false,false,1);
        output(enemy,'200物理伤害净扣血',round(u.maxHp-u.hp));
    }
    for(const loadout of [[],[3123]])for(const defense of [[],[3065]]) {
        const {m,p,u}=encounter(g,'chen',{loadout,defense});
        u.hp=u.maxHp*.3;
        m.damage(p,u,100,false,false,1);
        output('重伤 / 受疗装备 / 200治疗',loadout.length,defense.length,round(m.heal(u,200)));
    }
    for(const allies of [[],['eyja'],['eyja','schwarz']]) {
        const {m,p}=encounter(g,'exusiai',{allies});
        for(const ally of m.players.filter(q=>q.team===p.team && q!==p && allies.includes(q.hero))) {ally.x=0;ally.z=-5;}
        m.stats(p);
        output('新约能天使光环 AD',allies,round(p.ad));
    }
    const {m,p}=encounter(g,'chen',{summons:['heal','barrier']});
    let total=0;const team=m.players.filter(q=>q.team==='A');
    for(const q of team){q.x=0;q.z=team.indexOf(q)*2;q.hp=q.maxHp/2;total+=q.maxHp;}
    assert(m.summon(p,0));
    output('治疗覆盖5人',team.map(q=>q.hero),round(total),round(team.reduce((s,q)=>s+q.hp,0)-total/2));
    m.shield23(p,p,400,4);
    assert.equal(p.shield,400);
    assert(m.summon(p,1));
    output('普通盾400再用屏障',round(p.shield));
    const z=encounter(g,'saria');
    for(const time of [59.9,60.1]) {
        z.m.t=time;z.m.stats(z.p);
        output('赛雷娅连续存活秒数 / AD / 护甲',time,round(z.p.ad),round(z.p.armor));
    }
    const ex=encounter(g,'chen',{summons:['ignite','exhaust'],enemy:'exusiai'});
    assert(ex.m.summon(ex.p,0,ex.u,ex.u.id));
    output('新约能天使承受点燃',ex.u.maxHp,round(ex.u.maxHp-ex.u.hp));
}
function builds(g) {
    const plans={talulah:[3111,3116,4633,3157,3065,3026], crownslayer:[3158,3142,6692,6694,6695,3026]};
    for (const [id,alt] of Object.entries(plans)) for(const plan of [null,alt]) {
        for (const slot of (id==='talulah'?[0,2]:[0,1,2])) {
            const {p,u,skill,step,hits,attack}=encounter(g,id,{lv:11,money:8500,plan});
            const info={背包:p.items.join('/').replaceAll('arena_',''),HP:p.maxHp,AD:round(p.ad),AP:round(p.ap)};
            skill(slot);
            if(slot===0) {
                attack();
                if(id==='talulah')step(1.75);
                else {step(2.1);skill(0);step(.2);}
            } else if(id==='talulah')step(9);
            else {if(slot===2){step(.65);skill(2);}step(.5);}
            assert(hits().length>0,id+' slot '+slot);
            output('配装试验',id,plan?'备选':'推荐','槽位',slot,JSON.stringify({...info,扣血:round(u.maxHp-u.hp),命中:hits().length}));
        }
    }
}
function main() {
    output('SHA-256 (前 12 位)',JSON.stringify(digests));
    const current=build('A');
    assert.equal(current.defaultIds.length,42);
    assert.deepEqual(current.ids.filter(id=>!current.defaultIds.includes(id)).sort(),['duke234','theresis']);
    if(process.argv.includes('--builds')) return builds(current);
    if(process.argv.includes('--targets')) {
        targets(current,'A');
        return compareShields(targets(build('C'),'C'),targets(build('D'),'D'));
    }
    if (!process.argv.includes('--probes'))roster(current);
    if (process.argv.includes('--roster'))return;
    mechanics(current);builds(current);
    const losses=[];let comparison;
    for (const variant of ['A','B','C']) {
        const g=variant==='A'?current:build(variant);
        burst(g,variant,1,0);burst(g,variant,6,0);
        const six=burst(g,variant,6,0,false,true);
        losses.push(six.失血百分比);
        for(const [lv,gold] of [[6,3500],[11,8500],[18,18000]])burst(g,variant,lv,gold,false,true);
        shots(g,variant,'exusiai',true);
        if(variant!=='C')shots(g,variant,'duke234');
        if(variant!=='B')assert.equal(burst(g,variant,6,0,true,true).剩余,six.剩余);
        if(variant!=='B')comparison=targets(g,variant);
    }
    compareShields(comparison,targets(build('D'),'D'));
    assert(losses[0]>losses[1] && losses[1]>losses[2], 'Review the three tuning scenarios');
    for(const id of ['chen','typhon','exusiai','theresis','ray'])shots(current,'A',id);
}
main();
