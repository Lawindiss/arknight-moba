'use strict';
// node tools/tests/unity-balance-2510.cjs
// Observe the prepared PC simulation. The hooks below forward every call and its result.
const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const zlib = require('node:zlib');
const {game, battle, normal, tick, near, duel, resource, config} = require('./windows-match-fixture.cjs');
assert.deepEqual(config.harvester171, require('../../game/lan-config.json').harvester171);

// Check that the portable changelog is exactly what the player reads.
const board = require('../balance/2.5.10.json');
const archive = fs.readFileSync(path.resolve(__dirname,'../../unity/Assets/Scripts/Frontend/BalanceArchive258.cs'),'utf8');
const history = JSON.parse(archive.match(/string Payload = @"(.*)";/)[1].replaceAll('""','"'));
assert.deepEqual(history.slice(-5).map(v=>v.version),['2.5.10','2.5.9','2.5.8','2.5.7','2.5.6']);
const release = history.find(v=>v.version===board.version);
assert.equal(release.cards.length,board.changes.length);
for (const [i,item] of board.changes.entries()) {
    const {title,rows} = release.cards[i];
    assert.equal(title,item.title);
    const values = a=>a.map(r=>[r.key,r.label,r.before,r.after,r.detail]);
    assert.deepEqual(values(rows),values(item.rows));
    for (const r of item.rows) if (r.icon) assert(resource(r.icon).length>0);
}
const hero=config.heroes.zuole;
assert.equal(hero.mechanicsE154.attackBonus,1.2);
assert.deepEqual(hero.skills.map(s=>s.desc),hero.desc.slice(1));
assert.match(hero.desc[1],/130%.*200%.*260%/);
assert.match(hero.desc[2],/120%.*220%/);
assert.match(hero.desc[3],/370\/451\.4\/532\.8%.*105\/128\.1\/151\.2%/);

function combo(eRank = 0) {
    const ctx = duel('zuole', 4, 'exusiai');
    const {m,p,v,learn,cast} = ctx;
    const hits = [], heals = [], ad = p.ad;
    const {damage,heal} = m;
    m.damage = function (a,b,n) {
        if (a === p && b === v) hits.push(n);
        return damage.apply(this,arguments);
    };
    m.heal = function (a,n) {
        if (a === p && n > 0) heals.push(n);
        return heal.apply(this,arguments);
    };
    if (eRank) {
        learn(1,eRank);
        cast(1);
        tick(8);
        near(p.ad, ad*2.2, 'E buff');
        near(p.hp, p.maxHp/2, 'E current HP cost');
        near(p.shield, p.maxHp*(.3+.0375*(eRank-1)), 'E shield');
    }
    return {...ctx,hits,heals,ad};
}

// Hit the exact boundaries as well as the two sides. Damage is the total per attack.
for (const [hp,ratio] of [[.9,1.3],[.8,1.3],[.7999,2],[.5,2],[.4999,2.6]]) {
    for (const rank of [0,1,2,3,4,5]) {
        const {m,p,v,learn,cast,hits,heals} = combo(rank);
        learn(0,5);
        cast(0);
        assert.equal(p.zlQCharges,1);
        near(p.skillCd[0],6.4,'Q recharge');
        assert.equal(game.ashOrder({type:'skill',i:0,p:{x:v.x,z:v.z}}),'rejected');
        assert.equal(p.zlQCharges,1);
        p.hp = hp*p.maxHp;
        assert(m.intent(p.id,{type:'attack',target:v.id,p:{x:v.x,z:v.z}}));
        tick(9);
        assert.equal(hits.length,1);
        near(hits[0],p.ad*ratio,'Q '+hp);
        assert.equal(heals.length,1);
        near(heals[0],p.ad*.6,'Q one heal');
    }
}
for (const rank of [1,2,3]) for (const buff of [0,5]) {
    const {p,learn,cast,hits,ad} = combo(buff);
    learn(2,rank);
    cast(2);
    tick(22);
    const base = p.ad*(1+.22*(rank-1));
    assert.equal(hits.length,14);
    for (let j=0;j<7;j++) {
        const part = base*(j===6?2:1)/8;
        near(hits[2*j],part*3.7,'R cone '+j);
        near(hits[2*j+1],part*1.05,'R visible '+j);
    }
    near(hits.reduce((a,b)=>a+b,0),4.75*base,'R total');
    if (rank===3) near(hits.reduce((a,b)=>a+b,0)/ad,buff?15.048:6.84,'E + R');
}

const roles = {
    costSpsbr:[1.25,1.3], costSpsbrR:[1.1,1.45], costUrchin:[2.5,1],
    costBig:[2.8,1.5], costLamb:[1.9,1.15], costVagrant:[1.7,1.25],
    costStar:[3.2,1.6], costStone:[6,1.45], costCleaner:[4.5,2.8]
};
const layer = JSON.parse(zlib.gunzipSync(resource('Sanctuary92/Map.bytes')));
const round = Math.round;
for (const kind of ['duel','5v5','duke']) {
    const five = kind==='5v5', duke = kind==='duke';
    const opts = {...normal,hero:'skadi',trial:duke,dukeTrial:duke};
    if (five) game.ashBeginStandardSolo92({options:{...opts,map:'sanctuary-forest-185',grandSanctuary:true},layer});
    else if (duke) game.ashBeginContract35({...opts,trialCode35:'CC35-D-000000000000'});
    else game.ashBeginSolo87(opts);
    const m = battle();
    const towers = m.units.filter(u=>u.kind==='tower');
    assert.equal(towers.length,five?22:2);
    for (const tower of towers) {
        assert.equal(tower.maxHp,five?5625:9000);
        assert.equal(tower.hp,tower.maxHp);
        assert.equal(tower.range,five?21:18);
    }
    for (const team of ['A','E']) {
        const shown=m.snapshot(team).units.filter(u=>u.kind==='tower');
        assert.equal(shown.length,towers.length);
        for (const u of shown) {
            const t=towers.find(t=>t.id===u.id);
            assert(t && u.range===t.range && u.hp===t.hp && u.maxHp===t.maxHp,'public tower radius and health');
        }
    }
    const crystal = m.units.filter(u=>u.kind==='base');
    assert.equal(crystal.length,2);
    for (const b of crystal) assert.equal(b.maxHp,6800);

    // Original 2.5.9 steps, including integer rounding where it existed.
    for (const t of [0,89.999,...Array.from({length:20},(_,i)=>(i+1)*90),3600]) {
        m.t=t;
        const n=Math.min(20,Math.floor(t/90)), h=1+.14*n, a=1+.09*n;
        const old=m.units.length;
        m.spawnWave();
        const units=m.units.slice(old).filter(u=>u.kind==='minion');
        assert.equal(units.length,five?24:8);
        for (const u of units) {
            const siege=u.role==='siege', special=duke && u.team==='E';
            const hp=siege?2.1:1, attack=siege?1.5:1;
            assert.equal(!!u.dukeWave234,special);
            near(u.hp,u.maxHp,'spawn HP');
            near(u.maxHp,special ? round(320*h*hp*1.1) + round(288*hp*1.1)-round(320*hp*1.1)
                : (288+44.8*n)*hp,'ordinary HP '+t);
            near(u.ad,special ? round(32*a*attack*1.08) + round(28*attack*1.08)-round(32*attack*1.08)
                : (28+2.88*n)*attack,'ordinary AD '+t);
            near(u.armor,10+2.5*n+(siege?18:0),'armor');
            near(u.mr,10+2.5*n,'resistance');
        }
        for (const [role,[hp,ad]] of Object.entries(roles)) {
            const u=m.costStats147(role);
            near(u.maxHp,round(288*hp)+round(320*h*hp)-round(320*hp),role+' HP '+t);
            near(u.ad,round(28*ad)+round(round(32*ad)*a)-round(32*ad),role+' AD '+t);
        }
        const harvester=m.harvesterStats171();
        near(harvester.maxHp,2340+round(2600*h)-2600,'harvester HP');
        near(harvester.ad,158+round(180*a)-180,'harvester AD');
    }
}
// Exercise actual fire and the cooldown, not just the configured radius.
{
    const {m,p}=duel('zuole');
    const tower=m.units.find(u=>u.kind==='tower' && u.team!==p.team);
    for (const offset of [.001,-.1,0]) {
        p.x=tower.x+tower.range+offset; p.z=tower.z; m.tickNo++;
        tower.cd=0;
        assert.equal(m.structureTargetValid154(tower,p),offset<=0);
        m.attack(tower,p);
        assert.equal(tower.cd>0,offset<=0);
    }
}
console.log('UNITY 2.5.10 PASS: Zuo Le Q/E/R, towers, all 21 wave tiers, paid units, harvester and Blood Court.');
