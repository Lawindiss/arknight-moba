'use strict';
// node docs/balance/scrim-summary.cjs                    汇总随附样本，完全离线
// node docs/balance/scrim-summary.cjs --list             打印每个样本的复跑命令与对应文件名
// node docs/balance/scrim-summary.cjs --compare folder   对照自行复跑的一个或多个文件
// node docs/balance/scrim-summary.cjs --collect folder   校验全部复跑文件后向 stdout 输出 NDJSON
const fs=require('node:fs');
const path=require('node:path');
const assert=require('node:assert/strict');
const pinned={core:'b39a65e92001',draft:'a3f0270c24d5',studio:'4bb216aec5e3',bridge:'33a6ccc9decc',spring:'25d52c7653bf',config:'05204828929e'};
const layout=[
  ...Array.from({length:24},(_,id)=>['base',id,id<2?1800:600]),
  ...Array.from({length:6},(_,id)=>['j2',id,300]),
  ['gate+guard',0,1800],['gate+guard',1,1800],
  ...[0,1,8,9].map(id=>['march',id,600]),
  ...['purse','ward','aid'].flatMap(tag=>[0,1].map(id=>[tag,id,300])),
  ...['gate','guard'].flatMap(tag=>[0,1].map(id=>[tag,id,1800])),
  ...[0,1,2,3,8,9].map(id=>['pressure',id,600])
];
const roles=['top','jungle','mid','bot','support'];
const read=file=>fs.readFileSync(file,'utf8').replace(/^\uFEFF/,'').trim();
const key=g=>[g.variant||'base',g.id,g.limit].join('-');
function load(dir){
  if(!dir)return read(path.join(__dirname,'scrim-samples.ndjson')).split(/\r?\n/).map(s=>JSON.parse(s));
  return layout.map(row=>JSON.parse(read(path.join(dir,row.join('-')+'.json'))));
}
function validate(games) {
  assert.deepEqual(games.map(key),layout.map(a=>a.join('-')));
  for(const [i,g] of games.entries()){
    assert.deepEqual(g.digests,pinned);
    assert.equal(g.solo,[6,7,10,11,12,13,14,15,20,21,22,23].includes(g.id));
    assert.equal(g.dt,g.solo ? .05 : .025);
    assert.equal(g.map,[8,9,14,15,16,17,18,19,20,21,22,23].includes(g.id)?'summoners-rift-14-1':'sanctuary-forest-185');
    assert.equal(g.mirrored,!!(g.id%2));
    assert.equal(g.seed,42205+g.lineup);
    assert.equal(new Set(g.heroes).size,10);
    if(g.id%2)assert.deepEqual(games[i-1].heroes.slice(5).concat(games[i-1].heroes.slice(0,5)),g.heroes);
    if(g.variant)assert.deepEqual(g.heroes,games[g.id].heroes);
    if(['ward','aid','purse'].includes(g.variant)){
      assert.deepEqual(g.aid.map(p=>p.hero),[g.heroes[4],g.heroes[9]]);
      for(const p of g.aid)assert.ok(Number.isFinite(p.quest)&&p.quest>=0&&Array.isArray(p.items));
    }
    assert.ok(g.winner==null||['A','E'].includes(g.winner));
    if(g.variant==='pressure'){
      // 倍率恒为 1 的复跑，仅增添时间标签。全部共有结果必须和原测前十分钟一致。
      const base=games[g.id];
      for(const field of ['towers','orders','epics'])assert.deepEqual(g[field],before(base[field],600));
      assert.deepEqual(g.frames,base.frames.slice(0,10));
      assert.deepEqual(g.firstKill,base.firstKill);
      assert.deepEqual(g.stacks,base.stacks.map(s=>s.filter(t=>t<=600)));
      assert.deepEqual(g.levels,base.levels.map(a=>Object.fromEntries(Object.entries(a).filter(e=>e[1]<=600))));
      let prev=0;
      for(const [t,tower,n,k] of g.pressure){
        assert.ok(t>=prev&&t<=600&&Number.isFinite(n)&&n!==0);
        assert.match(tower,/^(tower[AE](10|[0-9])|base[AE])$/);
        assert.ok(k===.2||k>=.65&&k<=1);
        prev=t;
      }
      for(const [t,id] of g.towers){
        const entries=g.pressure.filter(e=>e[1]===id);
        assert.equal(entries.at(-1)[0],t);
        assert.ok(Math.abs(sum(entries.map(a=>a[2]))-3750)<.1);
      }
    }
    assert.ok(g.frames.at(-1).t<=g.limit);
    assert.ok(g.frames.every((f,n)=>n===0||f.t>g.frames[n-1].t));
    assert.equal(g.levels.length,10);assert.equal(g.stacks.length,10);
    g.frames.forEach((f,n)=>{
      assert.ok(f.t===(n+1)*60 || (g.winner && f===g.frames.at(-1)));
      assert.equal(f.rows.length,10);
      for(const row of f.rows)assert.ok(row.length===9 && row.every(Number.isFinite));
    });
    if(!g.winner)assert.equal(g.frames.at(-1).t,g.limit);
    assert.equal(new Set(g.towers.map(e=>e[1])).size,g.towers.length);
    assert.ok(g.orders.every(e=>[50,100,200,500].includes(e[2])));
  }
}
const sum=x=>x.reduce((a,b)=>a+b,0);
function med(values) {
  const a=values.filter(Number.isFinite).sort((x,y)=>x-y),n=a.length;
  if(!n)return null;
  return (a[(n-1)>>1]+a[n>>1])/2;
}
const frame=(g,t)=>g.frames.find(f=>f.t===t);
const before=(events,t)=>events.filter(e=>e[0]<=t);
const count=(arr,cond)=>arr.filter(cond).length;
function group(set) {
  const n=set.length;
  const events=(a,t)=>({reached:count(a,v=>Number.isFinite(v)&&v<=t),medianReached:med(a.filter(v=>v<=t))});
  const stats={n,firstTower:events(set.map(g=>g.towers[0]?.[0]),600),
    firstHeroKill:events(set.map(g=>g.firstKill),600),towersAt600:med(set.map(g=>before(g.towers,600).length)),
    firstDragon:events(set.map(g=>g.epics.find(e=>e[1]==='dragon'&&e[2]==='kill')?.[0]),600)};
  const byRole=(f)=>Object.fromEntries(roles.map((r,i)=>[r,f(set.flatMap(g=>[i,i+5].map(k=>({g,k}))))]));
  for(const lv of [2,3,6])stats['lv'+lv]=byRole(a=>events(a.map(({g,k})=>g.levels[k][lv]),600));
  for(const t of [300,600]){
    const samples=set.filter(g=>frame(g,t));
    assert.equal(samples.length,n,'有对局在公共截点前结束，需单列');
    const teams=samples.flatMap(g=>[0,5].map(i=>frame(g,t).rows.slice(i,i+5)));
    const cost=samples.flatMap(g=>before(g.orders,t).map(e=>e[2]));
    const tier=Object.fromEntries([50,100,200,500].map(amount=>[amount,count(cost,v=>v===amount)]));
    const teamWaves=2*sum(samples.map(g=>frame(g,t).wave));
    const teamGap=samples.map(g=>{
      const money=frame(g,t).rows.map(p=>p[2]),a=sum(money.slice(0,5)),b=sum(money.slice(5));
      return 100*Math.abs(a-b)/Math.max(a,b);
    });
    // 费用兵替代普通波。同一路每侧逐波发出，不代表当时拿到的金钱与经验。
    const extra=(base,rewards)=>sum(cost.map(c=>rewards[c]-base))/teamWaves;
    stats[t]={teams:n*2,tier,paid:cost.length,teamWaves,nominalGold:128+extra(128,{50:136,100:214,200:160,500:330}),
      nominalXp:215+extra(215,{50:265,100:360,200:240,500:480}),teamGapPct:med(teamGap),
      metrics:byRole(a=>{
        const players=a.map(({g,k})=>frame(g,t).rows[k]);
        return ['level','xp','worth','cs','kills','deaths','assists','stacks','missed'].map((_,i)=>med(players.map(p=>p[i])));
      })};
    for(const [i,name] of [[1,'jungle'],[4,'support']]){
      const ratio=teams.map(rows=>200*rows[i][2]/(rows[0][2]+rows[2][2]));
      stats[t][name]={ratioPct:med(ratio),min:Math.min(...ratio),max:Math.max(...ratio),below90:count(ratio,x=>x<90),above105:count(ratio,x=>x>105)};
    }
  }
  return stats;
}
function paired(games) {
  const ids=games.filter(g=>g.variant==='j2');
  const seat=(g,k)=>{
    const p=frame(g,300).rows[k];
    return [g.levels[k][2],g.levels[k][3],frame(g,120).rows[k][7],p[7],p[1],p[0],p[2],g.stacks[k][1]];
  };
  const rows=ids.flatMap(g=>[1,6].map(k=>({id:g.id,team:k===1?'A':'E',hero:g.heroes[k],base:seat(games[g.id],k),j2:seat(g,k)})));
  const metrics=['lv2','lv3','stacks120','stacks300','xp300','level300','worth300','secondStackAt'];
  const result=Object.fromEntries(metrics.map((metric,i)=>{
    const a=rows.map(r=>r.base[i]),b=rows.map(r=>r.j2[i]);
    assert.ok([...a,...b].every(Number.isFinite));
    const d=b.map((v,k)=>v-a[k]);
    return [metric,{A:med(a),B:med(b),pairedDelta:med(d),down:count(d,x=>x<0),same:count(d,x=>x===0),up:count(d,x=>x>0)}];
  }));
  result.atSecondStack=['base','j2'].map(key=>count(rows,r=>r[key][0]<=r[key][7]+1e-6));
  return {metrics,result,rows};
}
function pressureSummary(games){
  // 统计实际血条下降，单帧多次命中合并。仅按候选时钟分类，绝不推算局长。
  const probes=games.filter(g=>g.variant==='pressure');
  const tally=(rows)=>{
    const loss=rows.filter(r=>r[2]>0);
    const total=p=>sum(loss.filter(p).map(r=>r[2]));
    const all=total(()=>true),none=total(r=>r[3]===.2),early=total(r=>r[3]>.2&&r[3]<1);
    return {lossFrames:loss.length,heals:rows.length-loss.length,all,none,early,normal:all-none-early,
      nonePct:all?100*none/all:null,earlyPct:all?100*early/all:null,
      weightedReductionPct:all?100*sum(loss.map(r=>r[2]*(1-r[3])))/all:null};
  };
  const report=set=>{
    const rows=set.flatMap(g=>g.pressure);
    return {firstDamage:set.map(g=>g.pressure.find(r=>r[2]>0)?.[0]),t120:tally(before(rows,120)),t240:tally(before(rows,240)),
            t600:tally(rows),outer:tally(rows.filter(v=>/^tower[AE](2|5|10)$/.test(v[1])))};
  };
  return {total:report(probes),each:Object.fromEntries(probes.map(g=>[g.id,report([g])])),forestRoom:report(probes.filter(g=>g.id<6)),arenaRoom:report(probes.filter(g=>g.id>=8))};
}
function supportComparison(games){
  const tags=['base','purse','ward','aid'];
  const comparison=Object.fromEntries(tags.map(tag=>{
    const subset=games.filter(g=>g.id<2&&(g.variant||'base')===tag);
    assert.equal(subset.length,2);
    const sides=subset.flatMap(g=>[0,5].map((offset,i)=>{
      const rows=frame(g,300).rows.slice(offset,offset+5);
      const p=rows[4],details=g.aid?.[i];
      return {id:g.id,hero:g.heroes[offset+4],side:i?'E':'A',worth:p[2],ratio:200*p[2]/(rows[0][2]+rows[2][2]),
              lv:p[0],xp:p[1],cs:p[3],allyWorth:rows[3][2],teamWorth:sum(rows.map(row=>row[2])),
              quest:details?.quest,items:details?.items};
    }));
    const medians=Object.fromEntries(['worth','ratio','lv','xp','cs','allyWorth','teamWorth','quest'].map(k=>[k,med(sides.map(s=>s[k]))]));
    return [tag,{sides,medians}];
  }));
  const contrasts=[['base','purse'],['base','ward'],['ward','aid'],['base','aid']].map(([a,b])=>{
    const delta=comparison[b].sides.map((p,i)=>p.worth-comparison[a].sides[i].worth);
    return {a,b,delta,pairedMedian:med(delta)};
  });
  return {comparison,contrasts};
}
function unlock(g,team){
  const elapsed=g.frames.at(-1).t;
  const fall=i=>g.towers.find(e=>e[1]==='tower'+team+i)?.[0]??Infinity;
  const complete=path=>Math.max(...path.map(fall));
  const through=Math.min(...[[2,1,0],[5,4,3],[10,9,8]].map(complete));
  // 只在本次两张图上成立。旧条件已在 policy-check.cjs 对 8192 种状态逐个确认。
  const old=complete([2,5,10,g.map==='summoners-rift-14-1'&&team==='A'?7:6]);
  const proposed=Math.max(through,fall(6),fall(7));
  const val=t=>Number.isFinite(t)?t:null;
  const duration=Math.min(elapsed,proposed)-Math.min(elapsed,old);
  return {team,through:val(through),old:val(old),proposed:val(proposed),observed:val(g.variant?.includes('gate')?proposed:old),
    early:Math.max(0,duration),late:Math.max(0,-duration)};
}
function mapPairs(games,left,right){
  // 同阵容、同模式、同阵营，差值一律为竞技场减圣堂。
  const rows=left.map((id,i)=>{
    const a=games[id],b=games[right[i]];
    assert.equal(a.solo,b.solo);assert.deepEqual(a.heroes,b.heroes);
    assert.equal(a.seed,b.seed);assert.notEqual(a.map,b.map);
    const measures=g=>{
      const t=frame(g,600);
      const worth=t.rows.map(p=>p[2]);
      const sides=[sum(worth.slice(0,5)),sum(worth.slice(5))];
      return [g.firstKill,g.towers[0]?.[0],before(g.towers,600).length,100*Math.abs(sides[0]-sides[1])/Math.max(...sides),
        med([0,2,3,5,7,8].map(k=>g.levels[k][2])),sum(worth),before(g.orders,600).length];
    };
    const A=measures(a),B=measures(b);
    return {pair:[a.id,b.id],delta:A.map((x,k)=>Number.isFinite(x)&&Number.isFinite(B[k])?B[k]-x:null)};
  });
  const keys=['firstKill','firstTower','towers600','gapPct600','lanersLv2','worth600','paid600'];
  const result=Object.fromEntries(keys.map((key,i)=>{
    const v=rows.map(r=>r.delta[i]).filter(Number.isFinite);
    return [key,{n:v.length,medianDelta:med(v),negative:count(v,x=>x<0),zero:count(v,x=>x===0),positive:count(v,x=>x>0)}];
  }));
  return {keys,result,rows};
}
function summarize(games) {
  const groups={forestRoom:[0,1,2,3,4,5],forestSolo:[6,7,10,11,12,13],arenaRoom:[8,9,16,17,18,19],arenaSolo:[14,15,20,21,22,23]};
  return {
    groups:Object.fromEntries(Object.entries(groups).map(([k,ids])=>[k,group(ids.map(i=>games[i]))])),
    mapComparison:{room:mapPairs(games,groups.forestRoom,groups.arenaRoom),solo:mapPairs(games,groups.forestSolo,groups.arenaSolo)},
    j2:paired(games),
    supports:supportComparison(games),
    pressure:pressureSummary(games),
    movement:games.filter(g=>g.variant==='march').map(g=>{
      const a=games[g.id],firstTower=x=>x.towers[0]?.[0]??null;
      const early=(x,k)=>med([0,2,3,5,7,8].map(p=>x.levels[p][k]));
      const deficit=x=>{const worth=frame(x,600).rows.map(row=>row[2]),left=sum(worth.slice(0,5)),right=sum(worth.slice(5));
        return 100*Math.abs(left-right)/Math.max(left,right);};
      return {id:g.id,interventions:g.march,firstTower:[a,g].map(firstTower),towers600:[a,g].map(x=>before(x.towers,600).length),
        lv2lanes:[a,g].map(x=>early(x,2)),lv3lanes:[a,g].map(x=>early(x,3)),teamGap600:[a,g].map(deficit)};
    }),
    long:games.filter(g=>g.limit===1800).map(g=>({
      id:g.id,variant:g.variant||'base',first:g.towers[0],towers:[300,600,900,1200,1500,1800].map(t=>frame(g,t)?before(g.towers,t).length:null),
      unlock:['A','E'].map(team=>unlock(g,team)),
      epics:g.epics.filter(e=>e[2]==='kill'),winner:g.winner,elapsed:g.frames.at(-1).t
    }))
  };
}
function main(){
  const [mode,dir]=process.argv.slice(2);
  if(mode==='--list'){
    for(const [tag,id,limit] of layout)console.log([tag,id,limit].join('-')+'.json\tnode docs/balance/scrim-audit.cjs '+[id,limit,tag].join(' '));
    return;
  }
  assert.ok([undefined,'--collect','--compare','--summary'].includes(mode));
  if(mode)assert.ok(dir,'需要指定含复跑样本的目录');
  const data=load(mode==='--collect'||mode==='--summary'?dir:null);
  validate(data);
  if(mode==='--collect')for(const g of data)console.log(JSON.stringify(g));
  else if(mode==='--compare'){
    let n=0;
    for(const g of data){
      const file=path.join(dir,key(g)+'.json');
      if(!fs.existsSync(file))continue;
      assert.deepEqual(JSON.parse(read(file)),g,key(g));n++;
    }
    assert.ok(n,'未找到同名样本');
    console.log(n+' 条逐字段一致');
  }else console.log(JSON.stringify(summarize(data),(_key,x)=>Number.isFinite(x)?+x.toFixed(4):x,2));
}
if(require.main===module)main();
module.exports={load,validate,group,paired,summarize,layout,pressureSummary,supportComparison,unlock,mapPairs};
