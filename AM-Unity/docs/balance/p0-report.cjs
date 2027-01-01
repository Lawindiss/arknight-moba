'use strict';
// Offline check: node docs/balance/p0-report.cjs [--live]
// Collect: node docs/balance/p0-report.cjs --collect oldDir newDir oldProbes.json newProbes.json [integratedDir] [--corners interim final integrated] [--reversals interim final integrated] [--rooms oldExtra newExtra] [--watch beforeAgain] [--solo oldSolo newSolo] [--full integratedFull] [--routes ...files]
// --collect writes the checked samples and per-match CSV only when every gate below passes.
const assert=require('node:assert/strict'),fs=require('node:fs'),path=require('node:path');
const read=file=>fs.readFileSync(file,'utf8').replace(/^\uFEFF/,'').trim();
const file=s=>path.join(__dirname,'p0-'+s);
const sample=(dir,id)=>JSON.parse(read(path.join(dir,id+'.json')));
const f='sanctuary-forest-185',a='summoners-rift-14-1';
const beforeCore='47627afe9b78';
const long=[0,1,8,9];
const moreRooms=[2,3,4,5,16,17,18,19];
const singles=Array.from({length:24},(_,i)=>i).filter(i=>!long.includes(i)&&!moreRooms.includes(i));
const sum=arr=>arr.reduce((n,v)=>n+v,0);
const r=n=>+n.toFixed(4);
function median(values){
  const v=values.filter(Number.isFinite).sort((a,b)=>a-b);
  return v.length?r((v[(v.length-1)>>1]+v[v.length>>1])/2):null;
}
function checkDetector(){
  const {observer,crowdTrace}=require('./p0-scrim.cjs');
  let n=0;
  // Exercise cross-window carry at t=600. A fight, waypoint change or
  // successful escape must interrupt an otherwise identical oscillation.
  for(const hz of [20,40])for(const kind of ['idle','loop','move','fight','waypoint','escape']){
    const m={c:{balanceP0:true},map:{id:'fixture'},players:Array.from({length:10},()=>({items:[]})),
      units:['A','E'].flatMap(t=>Array.from({length:12},(_,j)=>({
        id:j===11?'base'+t:'tower'+t+j,alive:true,hp:100})))};
    const collected=[],trace=crowdTrace(()=>{},h=>collected.push(h));
    const record=observer(()=>{}),traced=observer(()=>{},trace);
    record.begin(m);traced.begin(m);
    const p={id:kind,team:'A',kind:'minion',lane:'top',route:[{},{},{}],alive:true,x:0,z:0,hp:100,routeIndex:1};
    m.units.push(p);
    for(let i=594*hz;i<=605*hz;i++){
      m.t=i/hz;m.tickNo=i;
      p.x=kind==='idle'?0:kind==='move'?m.t*4:kind==='escape'&&m.t>599?(m.t-599)*4:Math.sin(m.t*Math.PI*2)*.6;
      p.target=kind==='fight'&&i===600*hz?'x':null;
      if(kind==='waypoint'&&i===600*hz)p.routeIndex++;
      record.frame(m,i,1/hz);traced.frame(m,i,1/hz);
    }
    const data=record.finish(m);
    assert.deepEqual(traced.finish(m),data,'diagnostics changed sample');
    assert.equal(collected.length,+(kind==='idle'||kind==='loop'));
    if(kind==='idle'){
      const h=collected[0];
      assert.equal(h.tick,602*hz+1);
      assert.equal(h.rows[0][0],594*hz+hz/4);
      assert.equal(h.rows.at(-1)[0],605*hz);
      assert.equal(h.rows.length,h.rows.at(-1)[0]-h.rows[0][0]+1);
    }
    if(kind==='loop'){
      assert.equal(collected[0].tick,collected[0].rows[0][0]);
      assert.ok(collected[0].tick>602*hz&&collected[0].rows.length>1);
    }
    assert.equal(data.stalls.length,0);
    assert.equal(data.lateStalls.length,+(kind==='idle'));
    assert.equal(data.loops.length,+(kind==='loop'));
    n++;
  }
  return n;
}
function validateGames(games,digests,patched,extendedIds=[],shortOnly=false){
  assert.equal(games.length,24);
  if(!patched)assert.equal(digests.core,beforeCore);
  const pairs=new Set(),lineups=[];
  for(const [i,g] of games.entries()){
    assert.equal(g.id,i);
    assert.deepEqual(g.digests,digests);
    assert.equal(g.p0.enabled,patched);
    assert.equal(g.limit,!shortOnly&&(long.includes(i)||extendedIds.includes(i))?1800:600);
    assert.equal(!g.solo,long.includes(i)||moreRooms.includes(i));
    assert.equal(g.dt,g.solo ? .05 : .025);
    assert.ok([f,a].includes(g.map));
    assert.equal(g.mirrored,!!(i%2));
    assert.ok([0,1,2].includes(g.lineup));
    assert.equal(g.seed,42205+g.lineup);
    assert.equal(g.heroes.length,10);assert.equal(new Set(g.heroes).size,10);
    if(g.mirrored)assert.deepEqual(g.heroes,games[i-1].heroes.slice(5).concat(games[i-1].heroes.slice(0,5)));
    if(!g.mirrored){
      lineups[g.lineup]??=g.heroes;
      assert.deepEqual(g.heroes,lineups[g.lineup]);
    }
    pairs.add([g.map,g.solo,g.lineup,g.mirrored].join('/'));
    assert.ok(!g.variant);
    assert.ok([null,'A','E'].includes(g.winner));
    assert.equal(g.levels.length,10);assert.equal(g.stacks.length,10);
    assert.ok(g.frames.length>0&&g.frames.at(-1).t<=g.limit);
    if(!g.winner)assert.equal(g.frames.at(-1).t,g.limit);
    for(const [j,u] of g.frames.entries()){
      assert.ok(u.t===(j+1)*60||u===g.frames.at(-1)&&g.winner);
      assert.equal(u.rows.length,10);
      assert.ok(u.rows.every(row=>row.length===9&&row.every(Number.isFinite)));
    }
    assert.equal(new Set(g.towers.map(v=>v[1])).size,g.towers.length);
    for(const [at,id]of g.towers){
      assert.ok(at>0&&at<=g.frames.at(-1).t);assert.match(id,/^tower[AE](10|[0-9])$/);
    }
    assert.ok(g.p0.waveUnits>0&&g.p0.stalls.length<=g.p0.waveUnits);
    assert.equal(g.p0.firstBuys.length,4);
    for(const k of [1,4,6,9]){
      const buy=g.p0.firstBuys.find(row=>row[0]===k);
      assert.ok(buy?.[2].length);
      if(patched)assert.equal(buy[2][0],k%5===1?'arena_1103':'arena_3865');
    }
    for(const k of ['blockedHp','earlyHp','wardUses','wardHits'])assert.ok(Number.isFinite(g.p0[k])&&g.p0[k]>=0);
    if(patched){
      assert.equal(g.p0.blockedHp,0,'locked structure lost HP in '+g.id);
      assert.deepEqual(g.p0.stalls,[],'idle lane minions in '+g.id);
      assert.deepEqual(g.p0.loops,[],'repeated motion without lane progress in '+g.id);
      if(g.frames.at(-1).t>600){
        assert.ok(g.p0.lateWaveUnits>0,'missing extended lane checks in '+g.id);
        // Even a confirmed physical queue counts against the release.
        assert.deepEqual(g.p0.lateStalls,[],'late idle lane minions in '+g.id);
      }
    }
  }
  assert.equal(pairs.size,24);
}
function validate(games,probes,patched,extendedIds=[]){
  validateGames(games,probes.digests,patched,extendedIds);
  assert.deepEqual(probes.ledger.digests,probes.digests);
  assert.equal(probes.ledger.auto.length,12);
  assert.equal(probes.wolf.length,24);
  assert.equal(probes.buildings.length,2);
  assert.equal(sum(probes.buildings.map(x=>x.checks)),53248);
  assert.equal(sum(probes.buildings.map(x=>x.states)),8192);
  assert.equal(probes.march.length,4);
  assert.equal(new Set(probes.march.map(v=>v.map+v.hz)).size,4);
  for(const x of probes.march){
    assert.deepEqual(x.digests,probes.digests);
    assert.equal(x.mode,'live');assert.equal(x.firstTen,240);
    // tower-audit uses a regular opening. Solo ticks .001 s before the 310 s observation.
    assert.ok([20,40].includes(x.hz));assert.equal(x.end,x.hz===20?310.001:310);
    if(patched){
      assert.equal(x.stalls,0);
      assert.equal(x.unpassedUnengaged.length,0);
      for(const key of ['invalidPoint','invalidSegment','insideCollision','routeBack','overWalkBudget'])
        assert.equal(x.gauges[key],0);
    }
  }
  if(!patched)return;
  assert.ok(probes.ledger.auto.every(v=>v[3]&&v[1].split('+')[0]==='arena_1103'));
  for(const x of probes.buildings)assert.equal(x.falseOpen+x.falseClosed,0);
  for(const x of probes.sight)assert.ok(!x.invalid.length&&!x.cast&&!x.cooldown);
  for(const x of probes.ward)assert.deepEqual([x.visibleOnTop,x.bystander,x.finisher],[false,0,10]);
  for(const x of probes.support)assert.deepEqual([x.normal,x.withSupport,x.at500],[192,228,252]);
  for(const x of probes.tribute)assert.deepEqual(x.marks,[414,864]);
  for(const x of probes.combat){
    assert.equal(x.afterBarrier,400);
    assert.ok(Math.abs(x.stun-.7)<=1/x.hz+1e-6);
  }
}
function side(g,at){
  const rows=g.frames.find(x=>x.t===at)?.rows;
  if(!rows)return {};
  const teams=[rows.slice(0,5),rows.slice(5)];
  const wealth=teams.map(t=>sum(t.map(v=>v[2])));
  const ratios=k=>teams.map(t=>200*t[k][2]/(t[0][2]+t[2][2]));
  return {gap:100*Math.abs(wealth[0]-wealth[1])/Math.max(...wealth),wealth,
    support:teams.map(t=>t[4][2]),jungle:teams.map(t=>t[1][2]),junglePct:ratios(1),supportPct:ratios(4),
    jungleStacks:teams.map(t=>t[1][7]),kills:sum(rows.map(v=>v[4])),cs:sum(rows.map(v=>v[3]))};
}
const at600=t=>Number.isFinite(t)&&t<=600?t:null;
function row(g){
  const towers=g.towers.filter(([t])=>t<=600);
  return {id:g.id,map:g.map===f?'forest':'arena',hz:1/g.dt,
    firstTower:towers[0]?.[0]??null,firstId:towers[0]?.[1]??null,
    firstKill:at600(g.firstKill),firstLoss:at600(g.p0.firstLoss),
    dragon:at600(g.epics.find(x=>x[1]==='dragon'&&x[2]==='kill')?.[0]),
    towers:towers.length,deploy:g.orders.filter(x=>x[0]<=600).length,
    t5:side(g,300),t10:side(g,600),level2:[1,6].map(k=>at600(g.levels[k][2])),
    stalls:g.p0.stalls.length,units:g.p0.waveUnits,wardUses:g.p0.wardUses,hits:g.p0.wardHits,
    earlyHp:g.p0.earlyHp,blockedHp:g.p0.blockedHp,seconds:g.frames.at(-1).t,winner:g.winner,
    starterJ:g.p0.firstBuys.filter(([k,t,it])=>k%5===1&&it[0]==='arena_1103').length,
    starterS:g.p0.firstBuys.filter(([k,t,it])=>k%5===4&&it[0]==='arena_3865').length};
}
function compare(A,B){
  const delta=(x,y)=>Number.isFinite(x)&&Number.isFinite(y)?r(y-x):null;
  function distribution(v){
    const values=v.filter(Number.isFinite).sort((x,y)=>x-y);
    const q=p=>{
      if(!values.length)return null;
      const t=(values.length-1)*p,j=Math.floor(t),s=t-j;
      return r((1-s)*values[j]+s*values[Math.ceil(t)]);
    };
    return {n:values.length,median:median(values),q1:q(.25),q3:q(.75)};
  }
  function paired(left,right){
    assert.equal(left.length,right.length);
    const ds=left.map((a,i)=>delta(a,right[i])).filter(Number.isFinite);
    return {old:distribution(left),new:distribution(right),changes:distribution(ds),
      fell:ds.filter(d=>d<0).length,same:ds.filter(d=>d===0).length,rose:ds.filter(d=>d>0).length};
  }
  const report={};
  const mode=[['all',()=>true],['forest40',x=>x.map==='forest'&&x.hz===40],
    ['forest20',x=>x.map==='forest'&&x.hz===20],['arena40',x=>x.map==='arena'&&x.hz===40],
    ['arena20',x=>x.map==='arena'&&x.hz===20]];
  for(const [key,filter]of mode){
    const old=A.filter(filter),next=B.filter(filter);
    assert.deepEqual(old.map(v=>v.id),next.map(v=>v.id));
    const read=selector=>paired(old.flatMap(selector),next.flatMap(selector));
    const group=report[key]={n:old.length,totals:{}};
    for(const k of ['stalls','units','blockedHp','earlyHp','starterJ','starterS','wardUses','hits'])
      group.totals[k]=[old,next].map(s=>r(sum(s.map(x=>x[k]))));
    for(const k of ['firstTower','firstKill','firstLoss','towers','level2','deploy','dragon'])group[k]=read(x=>x[k]);
    for(const t of ['t5','t10']){
      const frame=group[t]={};
      // Missing checkpoints stay null on that side. Never carry end-state
      // assets forward, and never drop the corresponding row from its pair.
      for(const k of ['gap','kills','cs','support','jungle','junglePct','supportPct','jungleStacks']){
        const pair=!['gap','kills','cs'].includes(k);
        frame[k]=read(x=>x[t][k]??(pair?[null,null]:null));
      }
    }
  }
  const changed=long.map(i=>[A[i],B[i]].map(v=>({id:v.id,t:v.seconds,winner:v.winner})));
  return {groups:report,long:changed};
}
function csv(old,next){
  const header=['id','map','hz','lineup','mirrored','seed','limit_s'];
  const fields=['firstTower','firstId','firstKill','firstLoss','dragon','towers','kills','gapPct','supportA','supportE',
    'jungleA','jungleE','stalls','units','wardUses','hits','earlyHp','blockedHp','seconds','winner'];
  const flatten=x=>[x.firstTower,x.firstId,x.firstKill,x.firstLoss,x.dragon,x.towers,x.t10.kills,x.t10.gap,
    ...(x.t10.support??[null,null]),...(x.t10.jungle??[null,null]),x.stalls,x.units,x.wardUses,x.hits,x.earlyHp,x.blockedHp,x.seconds,x.winner];
  const columns=header.concat(['old','new'].flatMap(v=>fields.map(k=>v+'_'+k)));
  const rows=old.map((g,i)=>{
    const h=next[i],p=row(g),q=row(h);
    const v=[g.id,p.map,p.hz,g.lineup,g.mirrored,g.seed,g.limit,...flatten(p),...flatten(q)];
    assert.equal(v.length,columns.length);
    return v.map(x=>Number.isFinite(x)?r(x):x??'').join(',');
  });
  return [columns.join(','),...rows].join('\n')+'\n';
}
function firstTenDifferences(g,x){
    assert.equal(x.limit,600);
    assert.ok(x.frames.at(-1).t===600||x.winner);
    for(const k of ['id','seed','map','lineup','solo','mirrored','dt','heroes'])assert.deepEqual(x[k],g[k]);
    const fields={
      frames:g.frames.filter(t=>t.t<=600),
      firstKill:at600(g.firstKill),
      towers:g.towers.filter(t=>t[0]<=600),
      orders:g.orders.filter(t=>t[0]<=600),
      epics:g.epics.filter(t=>t[0]<=600),
      stacks:g.stacks.map(s=>s.filter(t=>t<=600)),
      levels:g.levels.map(l=>Object.fromEntries(Object.entries(l).filter(([,v])=>v<=600))),
      winner:g.frames.at(-1).t<=600?g.winner:null
    };
    const diff=[];
    for(const [k,v]of Object.entries(fields))if(!require('node:util').isDeepStrictEqual(v,x[k]))diff.push(k);
    for(const k of ['waveUnits','stalls','earlyHp','firstBuys','wardUses','wardHits'])
      if(!require('node:util').isDeepStrictEqual(g.p0[k],x.p0[k]))diff.push(k);
    if(at600(g.p0.firstLoss)!==at600(x.p0.firstLoss))diff.push('firstLoss');
    return diff;
}
function checkIntegrated(pure,merged){
  // The integrated tree has independent attack timing changes. Compare actual
  // ten-minute histories, without borrowing the outcome of a longer game.
  const changes=[];
  validateGames(merged,merged[0].digests,true,[],true);
  for(const [i,x]of merged.entries()){
    const diff=firstTenDifferences(pure[i],x);
    if(diff.length)changes.push({id:i,diff});
  }
  return {digests:merged[0].digests,matches:merged.length,changes,
    groups:compare(pure.map(row),merged.map(row)).groups};
}
function integrationCsv(pure,merged){
  // row() already bounds each event to 600 s. Its end-time and winner
  // must also be clipped when the pure counterpart continued to 1800 s.
  const openers=pure.map(g=>{
    assert.equal(g.p0.blockedHp,0);
    return {...g,limit:600,frames:g.frames.filter(v=>v.t<=600),
      winner:g.frames.at(-1).t<=600?g.winner:null};
  });
  return csv(openers,merged).replaceAll('old_','pure_').replaceAll('new_','integrated_');
}
function checkWatch(reference,repeat){
  assert.equal(repeat.id,reference.id);
  assert.equal(repeat.limit,1800);
  assert.equal(repeat.solo,false);
  assert.equal(repeat.p0.enabled,false);
  const {loops,lateStalls,lateWaveUnits,...oldFields}=repeat.p0;
  // Match the whole replay and every original field, including winner and
  // events. Only the three new movement observations may differ.
  assert.deepEqual({...repeat,p0:oldFields},reference,'baseline replay changed game '+repeat.id);
  checkMovement(repeat);
  return true;
}
function checkMovement(repeat){
  const {loops,lateStalls,lateWaveUnits}=repeat.p0;
  assert.ok(Number.isSafeInteger(lateWaveUnits)&&lateWaveUnits>0);
  assert.ok(Array.isArray(loops)&&Array.isArray(lateStalls)&&lateStalls.length<=lateWaveUnits);
  const t=repeat.frames.at(-1).t;
  for(const s of lateStalls)assert.ok(s[6]>8&&s[3]+s[6]>600&&s[3]+s[6]<=t+.001);
  for(const s of loops)assert.ok(s[5]>8&&s[5]<=t&&s[8]>=2&&s[9]<=1);
}
function describeGame(g){
  return {seconds:g.frames.at(-1).t,winner:g.winner,
    // A mirrored game swaps the two groups of five heroes.
    winningFive:g.winner===null?null:(g.winner==='A')!==g.mirrored?1:2,
    towers:g.towers.length,blockedHp:g.p0.blockedHp,
    lateUnits:g.p0.lateWaveUnits??null,lateStops:g.p0.lateStalls?.length??null,
    loops:g.p0.loops?.length??null,lateLoops:g.p0.loops?.filter(q=>q[5]>600).length??null};
}
function checkIntegratedFull(games,openers,rooms,solo){
  // Integrations can have their own AI and timing changes. Match each long
  // replay to its own opener, never to a truncated baseline or pure P0 run.
  assert.equal(openers.length,24);
  const digests=openers[0].digests;
  validateGames(openers,digests,true,[],true);
  validateGames(games,digests,true,[...moreRooms,...singles]);
  const inputs=new Map();
  for(const [group,hz] of [[rooms,40],[solo,20]]){
    assert.equal(group?.hz,hz);
    assert.equal(group.pairs.length,12);
    for(const p of group.pairs){
      assert.ok(!inputs.has(p.id),'duplicate long game '+p.id);
      inputs.set(p.id,{p,hz});
    }
  }
  const pairs=games.map((g,id)=>{
    assert.deepEqual(firstTenDifferences(g,openers[id]),[],'integrated prefix '+id);
    const {p,hz}=inputs.get(id)||{};
    assert.ok(p,'missing baseline/P0 pair '+id);
    assert.deepEqual([hz,p.map,p.lineup,p.mirrored],[1/g.dt,g.map===f?'forest':'arena',g.lineup,g.mirrored]);
    const seconds=g.frames.at(-1).t,{p0}=g;
    if(seconds>600)checkMovement(g);
    else{
      assert.deepEqual(p0.lateStalls??[],[]);
      assert.equal(p0.lateWaveUnits??0,0);
    }
    const integrated=describeGame(g);
    return {id,mode:g.solo?'solo':'room',map:p.map,hz,lineup:g.lineup,mirrored:g.mirrored,
      seed:g.seed,limit:g.limit,old:p.old,pure:p.new,integrated};
  });
  return {digests,matches:pairs.length,pairs};
}

function integratedFullCsv(report){
  const keys=['seconds','winner','winningFive','towers','blockedHp','lateUnits','lateStops','loops','lateLoops'];
  const versions=['old','pure','integrated'];
  const delta=['seconds','towers','blockedHp','lateStops','loops','lateLoops'];
  const header=['id','mode','map','hz','lineup','mirrored','seed','limit_s',
    ...versions.flatMap(v=>keys.map(k=>v+'_'+k)),...delta.map(k=>'integrated_minus_pure_'+k)];
  const rows=report.pairs.map(p=>{
    const values=[p.id,p.mode,p.map,p.hz,p.lineup,p.mirrored,p.seed,p.limit,
      ...versions.flatMap(v=>keys.map(k=>p[v][k]??'')),
      ...delta.map(k=>{
        // A capped observation is not a completed match. Unknown late
        // movement history also stays blank instead of becoming zero.
        if(k==='seconds'&&(!p.pure.winner||!p.integrated.winner))return '';
        const a=p.pure[k],b=p.integrated[k];
        return Number.isFinite(a)&&Number.isFinite(b)?r(b-a):'';
      })];
    assert.equal(values.length,header.length);
    return values.join(',');
  });
  return [header.join(','),...rows].join('\n')+'\n';
}
function checkRooms(extra,old,next,pre,post,watch=[],solo=false){
  // Each long run replaces its own opener for end-of-game metrics only.
  const ids=solo?singles:moreRooms;
  assert.equal(extra.length,2*ids.length);
  if(solo)assert.equal(watch.length,0);
  const full=[old,next].map((main,i)=>{
    const inputs=i?post:pre;
    const add=extra.filter(g=>g.digests.core===inputs.digests.core);
    assert.deepEqual(add.map(g=>g.id).sort((a,b)=>a-b),ids);
    const games=main.slice();
    for(const g of add){
      assert.deepEqual(firstTenDifferences(g,main[g.id]),[],'diverging prefix of '+g.id);
      if(g.frames.at(-1).t>600&&(i||solo))checkMovement(g);
      games[g.id]=g;
    }
    validate(games,inputs,!!i,ids);
    return games.filter(g=>g.solo===solo);
  });
  if(watch.length){
    assert.equal(watch.length,full[0].length);
    for(const [i,g]of watch.entries())checkWatch(full[0][i],g);
    full[0]=watch;
  }
  const pairs=full[0].map((g,i)=>({id:g.id,map:g.map===f?'forest':'arena',lineup:g.lineup,
    mirrored:g.mirrored,old:describeGame(g),new:describeGame(full[1][i])}));
  assert.equal(pairs.length,12);
  const interim=solo?{}:checkEarlierRooms(full[1]);
  const summary={};
  for(const map of ['all','forest','arena']){
    const selected=pairs.filter(g=>map==='all'||g.map===map);
    summary[map]=['old','new'].map(k=>({
      n:selected.length,finished:selected.filter(g=>g[k].winner).length,
      cappedMedian:median(selected.map(g=>g[k].seconds)),
      ...Object.fromEntries(['lateUnits','lateStops','loops','lateLoops'].map(field=>
        [field,selected.every(g=>Number.isFinite(g[k][field]))?sum(selected.map(g=>g[k][field])):null])),
      blockedHp:r(sum(selected.map(g=>g[k].blockedHp)))
    }));
  }
  assert.equal(summary.all[1].lateStops,0);
  const lateIdleWithinLimit=summary.all[1].lateStops===0;
  return {hz:solo?20:40,pairs,summary,lateUnits:sum(full[1].map(g=>g.p0.lateWaveUnits||0)),...interim,
    lateIdleWithinLimit};
}
function checkEarlierRooms(rooms){
  const earlier=JSON.parse(read(file('late-interim.json')));
  assert.equal(earlier.length,rooms.length);
  const queue=JSON.parse(read(file('queue-case.json')));
  assert.equal(queue.id,2);
  assert.equal(queue.digests.core,'02fcd9aa17d8');
  for(const [i,log] of earlier.entries()){
    const g=rooms[i];
    for(const k of ['id','limit','map','seed','lineup','mirrored'])assert.equal(log[k],g[k]);
    assert.equal(log.core,queue.digests.core);
    assert.ok(log.end>600&&log.end<=1800&&log.lateWaveUnits>0);
    if(log.id===queue.id)assert.deepEqual(log.lateStalls,queue.p0.lateStalls);
    for(const sample of log.lateStalls)assert.ok(sample[6]>8&&sample[3]+sample[6]<=log.end+.001);
  }
  const interimUnits=sum(earlier.map(g=>g.lateWaveUnits)),interimStops=sum(earlier.map(g=>g.lateStalls.length));
  assert.equal(interimUnits,9853);assert.equal(interimStops,8);
  return {interimUnits,interimStops};
}
function roomCsv(rooms){
  const head=['id','map','hz','lineup','mirrored','seed','limit_s'];
  const metrics=['seconds','winner','winningFive','towers','blockedHp','lateUnits','lateStops','loops','lateLoops'];
  const header=[...head,...['old','new'].flatMap(k=>metrics.map(m=>k+'_'+m))];
  const rows=rooms.pairs.map(g=>[g.id,g.map,rooms.hz,g.lineup,g.mirrored,42205+g.lineup,1800,
    ...['old','new'].flatMap(k=>metrics.map(m=>g[k][m]??''))]);
  return [header,...rows].map(row=>row.join(',')).join('\n')+'\n';
}
function checkRoutes(rows,pre,post){
  // Cross the two sides with two route orders, each with the automatic
  // opening purchase. Do not mix in the earlier forced-item experiments.
  assert.equal(rows.length,96);
  const summary=[];
  for(const side of ['A','E'])for(const mode of ['active','active-frog'])for(const probes of [pre,post]){
    const games=rows.filter(g=>g.side===side&&g.mode===mode&&g.digests.core===probes.digests.core);
    const automatic=new Map(probes.ledger.auto.map(row=>[row[0],row[1]]));
    assert.equal(games.length,12);assert.equal(new Set(games.map(g=>g.hero)).size,12);
    const order=mode==='active'?['wolf','blue','gromp']:['wolf','gromp','blue'];
    order.push('raptor','red','golem');
    // A smite command can kill immediately, before the next step() records
    // levels. Check the XP ledger at the kill, then the observed level within
    // one tick. Passive XP gained only after the kill must not count.
    const atSecond=games.filter(g=>g.camps[1]?.xp>=280);
    for(const g of atSecond)assert.ok(g.levels[2]<=g.camps[1].at+.025+1e-7,g.hero+' did not level on time');
    for(const g of games){
      assert.deepEqual(g.digests,probes.digests);
      assert.equal(g.starter,false);
      assert.equal(g.start.join('+'),automatic.get(g.hero));
      assert.deepEqual(g.camps.map(c=>c.key),order.slice(0,g.camps.length));
      assert.ok(g.camps.every((c,j)=>c.start<c.at&&c.at<=300&&(!j||c.at>g.camps[j-1].at)));
      if(g.camps.length===6)assert.equal(g.stop,undefined);
      else {
        assert.ok(['death','timeout'].includes(g.stop?.reason));
        assert.equal(g.stop.key,order[g.camps.length]);
      }
    }
    summary.push({side,mode,core:probes.digests.core,n:games.length,atLeastTwo:games.filter(g=>g.camps.length>=2).length,
      reachedLevel2:games.filter(g=>g.levels[2]).length,
      byCamp2:atSecond.length,levelLogNextTick:atSecond.filter(g=>g.levels[2]>g.camps[1].at).length,
      six:games.filter(g=>g.camps.length===6).length,
      deaths:games.filter(g=>g.stop?.reason==='death').length,
      timeouts:games.filter(g=>g.stop?.reason==='timeout').length});
  }
  return summary;
}
function checkReversals(sets,post,integrated){
  assert.equal(sets.length,3);
  const rows=sets.map(({digests,id,seed,heroes,runs,seconds,wall},i)=>{
    assert.equal(id,17);assert.equal(seed,42206);
    assert.deepEqual(heroes,['hellagur','ascln','dusk','wisdel','lee','mudrock','bagpipe','gdglow','typhon','silence2']);
    if(!i)assert.equal(digests.core,'614b527540de');
    else assert.deepEqual(digests,(i===1?post:integrated).digests);
    assert.equal(wall,'sr-wall-058');assert.equal(seconds,17);
    assert.deepEqual(runs.map(v=>v.hz),[20,40]);
    return runs.map(({hz,points,blocked,series})=>{
      assert.equal(points,415);
      assert.deepEqual(blocked,[[94.6,-32],[94.65,-32],[94.7,-32]]);
      assert.deepEqual(series.map(v=>v.role),['costLamb','costBig','costVagrant','costSpsbr','melee','ranged','siege']);
      for(const row of series){
        assert.equal(row.count,points);assert.ok(row.speed>0);
        for(const key of ['arrived','stopped','oscillated'])assert.ok(Number.isInteger(row[key])&&row[key]>=0&&row[key]<=points);
        assert.ok(row.maxIdle>=0&&row.maxIdle<=row.maxDuration&&row.maxDuration<=seconds);
        if(i){
          assert.equal(row.arrived,points);assert.equal(row.stopped,0);
          assert.equal(row.oscillated,0);assert.ok(row.maxIdle<=8);assert.deepEqual(row.examples,[]);
        }else if(row.role==='costLamb')assert.ok(row.oscillated>0&&row.examples.length>0);
      }
      return {hz,count:points*series.length,arrived:sum(series.map(t=>t.arrived)),
        stopped:sum(series.map(t=>t.stopped)),loops:sum(series.map(t=>t.oscillated)),
        longest:Math.max(...series.map(t=>t.maxDuration)),idle:Math.max(...series.map(t=>t.maxIdle))};
    });
  });
  assert.deepEqual(sets[1].runs,sets[2].runs);
  return rows;
}
function checkCorners(sets,post,integrated){
  assert.equal(sets.length,3);
  const points=JSON.parse(read(file('corners.json')));
  assert.equal(points.length,46);
  assert.equal(new Set(points.map(p=>p.wall)).size,30);
  const revisions=[JSON.parse(read(file('wall-late.json'))).digests,post.digests,integrated.digests];
  return sets.map(({digests,runs},i)=>{
    assert.deepEqual(digests,revisions[i]);
    assert.deepEqual(runs.map(g=>g.hz),[20,40]);
    return runs.map(g=>{
      assert.equal(g.walkers,points.length*2*5);
      assert.equal(g.passed+g.combat+g.issues.length,g.walkers);
      assert.ok(Number.isFinite(g.maxIdle));
      for(const failure of g.issues)assert.equal(failure.wall,points[failure.site].wall);
      if(i){assert.ok(g.maxIdle<=8);assert.deepEqual(g.issues,[]);}
      else assert.equal(g.issues.length,g.hz===20?18:5);
      return {...g,issues:g.issues.length};
    });
  });
}
function checkQueueCases(){
  const x=JSON.parse(read(file('traffic-cases.json')));
  assert.deepEqual(x.alarms.map(v=>v.id),[0,19]);
  assert.deepEqual(x.alarms.map(v=>v.lateStalls[0][6]),[14.1,17.375]);
  assert.deepEqual(x.alarms.map(v=>v.loops.length),[0,1]);
  assert.equal(x.digests['after-6'].core,'05ad4a02699d');
  assert.equal(x.digests['after-7'].core,'ffe5a631f802');
  assert.equal(x.digests['after-8'].core,'614b527540de');
  assert.equal(x.repeat.core,x.digests['after-7'].core);
  assert.equal(x.repeat.tick,x.alarms[0].tick);
  assert.equal(x.repeat.unit,x.alarms[0].unit.id);
  assert.deepEqual(x.repeat.ignored,['seat5']);
  assert.equal(x.repeat.alignedSamples,x.repeat.trace.length);
  assert.ok(x.repeat.trace.every(q=>Math.hypot(q.x-x.alarms[0].unit.x,q.z-x.alarms[0].unit.z)<.25));
  for(const k of ['after-6','after-7','after-8'])
    assert.deepEqual(x.versions[k],{localTrials:48,errors:0});
  assert.equal(x.comparison.length,6);
  for(const a of x.alarms){
    assert.deepEqual(a.digests,x.digests['after-6']);
    assert.equal(a.unit.id,a.lateStalls[0][0]);
    assert.equal(a.tick,Math.round(a.t*40));
    assert.ok(a.neighbors.filter(u=>u.kind==='minion'&&u.team===a.unit.team).length>=2);
    const seen=new Set();
    for(const q of x.comparison.filter(v=>v.unit===a.unit.id)){
      seen.add(q.hz+'-'+q.alert);
      assert.equal(q['after-6'].peak,16);
      for(const run of [q['after-8'],q.allMinionsActive]){
        assert.ok(run.peak<8&&run.atGoal&&run.end===run.index+1);
        assert.ok(run.clear>=-1e-4&&run.back<=1.0001);
      }
    }
    assert.deepEqual([...seen].sort(),a.id?['20-loop','20-stall','40-loop','40-stall']:['20-stall','40-stall']);
  }
  return x.versions['after-8'];
}
function checkRejoin(game){
  const trace=JSON.parse(read(file('wall-rejoin.json')));
  assert.equal(trace.digests.core,'ecc1b63f8b4b');
  for(const k of ['id','map','seed','heroes'])assert.deepEqual(trace[k],game[k]);
  assert.equal(trace.id,22);assert.equal(trace.limit,1800);assert.equal(trace.hz,1/game.dt);
  assert.deepEqual(trace.alert,['m4229','A','mid','melee',1,1641.75,-45.587,-100.264,46.509,.707]);
  const pts=trace.positions;
  assert.equal(pts.length,161);
  const d=(a,b)=>Math.hypot(a[1]-b[1],a[2]-b[2]);
  let turns=0,peak=0,walked=0;
  for(const [i,q]of pts.entries()){
    assert.equal(q[0],1633.75+i/20);
    if(i)walked+=d(pts[i-1],q);
    turns=i>=2&&d(pts[i-2],q)<1e-5&&d(pts[i-1],q)>.01?turns+1:0;
    peak=Math.max(peak,turns);
  }
  assert.equal(peak,77);
  const net=d(pts[0],pts.at(-1));
  assert.equal(+walked.toFixed(3),trace.alert[8]);assert.equal(+net.toFixed(3),trace.alert[9]);
  const [[x,z],[u,v]]=trace.route;
  const [,a,b]=pts.find(q=>q[0]===1637.25);
  const lateral=Math.abs((a-x)*(v-z)-(b-z)*(u-x))/Math.hypot(u-x,v-z);
  assert.equal(trace.sense,18);assert.ok(lateral>trace.sense);
  return {walked:r(walked),net:r(net),peak,lateral:r(lateral)};
}
function checkWallCase(candidate,updated,late=false){
  // This failed intermediate run is retained for diagnosis only.
  const record=late?['c4158','E','bot',1620.275,-61.246,95.195,111.025]:
    ['c1242','A','top',512.075,9.825,-96.928,29.075];
  assert.equal(candidate.digests.core,late?'02fcd9aa17d8':'ca5bdaa61c9b');
  assert.equal(candidate.id,late?19:18);
  assert.deepEqual(late?candidate.p0.lateStalls:candidate.p0.stalls,[record]);
  for(const k of ['id','seed','map','lineup','solo','mirrored','dt','heroes','limit'])
    assert.deepEqual(candidate[k],updated[k]);
  assert.deepEqual(updated.p0.stalls,[]);
  if(late&&updated.frames.at(-1).t>600)assert.deepEqual(updated.p0.lateStalls,[]);
  const firstChanged=candidate.frames.find((v,i)=>!require('node:util').isDeepStrictEqual(v,updated.frames[i]));
  return {id:updated.id,intermediateCore:candidate.digests.core,idleSeconds:record[6],
    firstChangedCheckpoint:firstChanged?.t??null,finalStalls:updated.p0.stalls.length+(updated.p0.lateStalls?.length||0)};
}
function main(){
  const detectorCases=checkDetector();
  const queueCases=checkQueueCases();
  const args=process.argv.slice(2),collect=args[0]==='--collect';
  const strict=args.includes('--strict-stops');
  if(strict){assert.ok(!collect,'strict checks are read only');args.splice(args.indexOf('--strict-stops'),1);}
  const routeAt=args.indexOf('--routes');
  const routeFiles=routeAt<0?[]:args.splice(routeAt).slice(1);
  if(routeAt>=0)assert.ok(collect&&routeFiles.length>0);
  const fullAt=args.indexOf('--full');
  const fullDirs=fullAt<0?[]:args.splice(fullAt).slice(1);
  if(fullAt>=0)assert.ok(collect&&fullDirs.length===1);
  const soloAt=args.indexOf('--solo');
  const soloDirs=soloAt<0?[]:args.splice(soloAt).slice(1);
  if(soloAt>=0)assert.ok(collect&&soloDirs.length===2);
  const auditAt=args.indexOf('--watch');
  const auditDirs=auditAt<0?[]:args.splice(auditAt).slice(1);
  if(auditAt>=0)assert.ok(collect&&auditDirs.length===1);
  const roomAt=args.indexOf('--rooms');
  const roomDirs=roomAt<0?[]:args.splice(roomAt).slice(1);
  if(roomAt>=0)assert.ok(collect&&roomDirs.length===2);
  const turnAt=args.indexOf('--reversals');
  const turnFiles=turnAt<0?[]:args.splice(turnAt).slice(1);
  if(turnAt>=0)assert.ok(collect&&turnFiles.length===3);
  const cornerAt=args.indexOf('--corners');
  const cornerFiles=cornerAt<0?[]:args.splice(cornerAt).slice(1);
  if(cornerAt>=0)assert.ok(collect&&cornerFiles.length===3);
  if(collect)assert.ok([5,6].includes(args.length),'--collect beforeDir afterDir beforeProbes.json afterProbes.json [integratedDir]');
  else assert.ok(!args.length||args.length===1&&args[0]==='--live');
  const [old,next]=[0,1].map(i=>collect?
    Array.from({length:24},(_,id)=>sample(args[i+1],id)):
    read(file((i?'after':'before')+'.ndjson')).split(/\r?\n/).map(s=>JSON.parse(s)));
  const [pre,post]=collect?[3,4].map(i=>JSON.parse(read(args[i]))):JSON.parse(read(file('probes.json')));
  validate(old,pre,false);validate(next,post,true);
  const rejoin=checkRejoin(next[22]);
  const wallCase=checkWallCase(JSON.parse(read(file('wall-case.json'))),next[18]);
  const third=file('integrated.ndjson');
  const merged=collect?(args[5]?Array.from({length:24},(_,id)=>sample(args[5],id)):null):
    fs.existsSync(third)?read(third).split(/\r?\n/).map(s=>JSON.parse(s)):null;
  const integrated=merged?checkIntegrated(next,merged):null;
  const integration=merged?integrationCsv(next,merged):null;
  const cornerPath=file('corner-runs.json');
  const samples=collect?cornerFiles.map(f=>JSON.parse(read(f))):
    fs.existsSync(cornerPath)?JSON.parse(read(cornerPath)):[];
  const corners=samples.length?checkCorners(samples,post,integrated):null;
  const turnPath=file('reversal-runs.json');
  const turnSets=collect?turnFiles.map(f=>JSON.parse(read(f))):
    fs.existsSync(turnPath)?JSON.parse(read(turnPath)):[];
  const reversals=turnSets.length?checkReversals(turnSets,post,integrated):null;
  const extension=file('extra-rooms.ndjson');
  const extra=collect?roomDirs.flatMap(d=>moreRooms.map(i=>sample(d,i))):
    fs.existsSync(extension)?read(extension).split(/\r?\n/).map(s=>JSON.parse(s)):[];
  const auditFile=file('before-watch.ndjson');
  const watch=collect?(auditDirs.length?[...long,...moreRooms].sort((a,b)=>a-b).map(id=>sample(auditDirs[0],id)):[]):
    fs.existsSync(auditFile)?read(auditFile).split(/\r?\n/).map(s=>JSON.parse(s)):[];
  if(watch.length)assert.ok(extra.length,'need complete room replays when using --watch');
  const rooms=extra.length?checkRooms(extra,old,next,pre,post,watch):null;
  const soloFile=file('extra-solo.ndjson');
  const singleGames=collect?soloDirs.flatMap(d=>singles.map(id=>sample(d,id))):
    fs.existsSync(soloFile)?read(soloFile).split(/\r?\n/).map(s=>JSON.parse(s)):[];
  const solo=singleGames.length?checkRooms(singleGames,old,next,pre,post,[],true):null;
  const fullPath=file('integrated-full.ndjson');
  const fullGames=collect?(fullDirs.length?Array.from({length:24},(_,id)=>sample(fullDirs[0],id)):null):
    fs.existsSync(fullPath)?read(fullPath).split(/\r?\n/).map(s=>JSON.parse(s)):null;
  if(fullGames)assert.ok(merged&&rooms&&solo&&watch.length===12,'full integration needs all paired runs');
  const integratedFull=fullGames?checkIntegratedFull(fullGames,merged,rooms,solo):null;
  // Historical traces explain an earlier failed build. They cannot waive
  // a current alert. Link them to the exact same match inputs on replay.
  const history=require('./p0-congestion.cjs');
  const records=JSON.parse(read(file('congestion.json')));
  const historicalCases=history.verify(records);
  const localFormations=history.checkFormations(JSON.parse(read(file('formations.json'))),records);
  if(rooms&&solo)for(const failed of history.cases){
    const fixed=(failed.solo?singleGames:extra).find(g=>g.id===failed.id&&g.digests.core===post.digests.core);
    assert.ok(fixed,'missing full replay '+failed.id);
    for(const k of ['id','seed','lineup','limit','map','heroes','mirrored','solo','dt'])
      assert.deepEqual(fixed[k],failed[k],k+' replay '+failed.id);
    assert.notEqual(fixed.digests.core,failed.digests.core);
  }
  if(strict){
    assert.ok(rooms&&solo,'complete rooms and single-player matches required');
    assert.ok(integratedFull,'complete integrated matches required');
    assert.equal(rooms.summary.all[1].lateStops+solo.summary.all[1].lateStops,0,'raw idle >8s after 600s, including physical queues');
  }
  const lateWall=rooms?checkWallCase(JSON.parse(read(file('wall-late.json'))),
    extra.find(g=>g.id===19&&g.digests.core===post.digests.core),true):null;
  const routes=file('routes.ndjson');
  const routeData=(collect?routeFiles:fs.existsSync(routes)?[routes]:[])
    .flatMap(f=>read(f).split(/\r?\n/).map(s=>JSON.parse(s)));
  const jungle=routeData.length?checkRoutes(routeData,pre,post):null;
  for(const name of ['config','studio'])assert.equal(pre.digests[name],post.digests[name]);
  for(const k of ['plainSix','gearSix','pairSix'])assert.deepEqual(pre.ledger[k],post.ledger[k]);
  for(const [i,g] of old.entries())for(const k of ['id','map','dt','lineup','solo','mirrored','seed','limit','heroes'])
    assert.deepEqual(g[k],next[i][k],k+' game '+i);
  if(collect||args.includes('--live')){
    process.env.ASH_BALANCE_BASELINE='0';
    process.env.ASH_BALANCE_ROOT=path.resolve(__dirname,'../..');
    assert.deepEqual(require('./match-lab.cjs').digests,integrated?.digests||post.digests,'working rules changed after the sample');
  }
  const analysis=compare(old.map(row),next.map(row)),pairs=csv(old,next);
  if(collect){
    if(!jungle)assert.ok(!fs.existsSync(routes),'include --routes to avoid mixing runs');
    if(!merged)assert.ok(!fs.existsSync(third),'include the integrated samples to avoid mixing runs');
    if(!watch.length)assert.ok(!fs.existsSync(auditFile),'include --watch to refresh movement data');
    if(!rooms)assert.ok(!fs.existsSync(extension),'include --rooms to avoid mixing runs');
    if(!solo)assert.ok(!fs.existsSync(soloFile),'include --solo to avoid mixing runs');
    if(!integratedFull)assert.ok(!fs.existsSync(fullPath),'include --full to avoid mixing runs');
    if(!corners)assert.ok(!fs.existsSync(cornerPath),'include --corners to avoid mixing runs');
    if(!reversals)assert.ok(!fs.existsSync(turnPath),'include --reversals to avoid mixing runs');
    if(reversals)fs.writeFileSync(turnPath,JSON.stringify(turnSets,null,2)+'\n');
    if(corners)fs.writeFileSync(cornerPath,JSON.stringify(samples,null,2)+'\n');
    if(solo){
      fs.writeFileSync(soloFile,singleGames.map(g=>JSON.stringify(g)).join('\n')+'\n');
      fs.writeFileSync(file('solo.csv'),roomCsv(solo));
    }
    if(rooms){
      if(watch.length)fs.writeFileSync(auditFile,watch.map(g=>JSON.stringify(g)).join('\n')+'\n');
      fs.writeFileSync(extension,extra.map(g=>JSON.stringify(g)).join('\n')+'\n');
      fs.writeFileSync(file('rooms.csv'),roomCsv(rooms));
    }
    if(jungle)fs.writeFileSync(routes,routeData.map(g=>JSON.stringify(g)).join('\n')+'\n');
    if(merged){
      fs.writeFileSync(third,merged.map(g=>JSON.stringify(g)).join('\n')+'\n');
      fs.writeFileSync(file('integration.csv'),integration);
    }
    if(integratedFull){
      fs.writeFileSync(fullPath,fullGames.map(g=>JSON.stringify(g)).join('\n')+'\n');
      fs.writeFileSync(file('endings.csv'),integratedFullCsv(integratedFull));
    }
    for(const [label,games] of [['before',old],['after',next]])
      fs.writeFileSync(file(label+'.ndjson'),games.map(g=>JSON.stringify(g)).join('\n')+'\n');
    fs.writeFileSync(file('probes.json'),JSON.stringify([pre,post],null,2)+'\n');
    fs.writeFileSync(file('pairs.csv'),pairs);
  }else {
    assert.equal(read(file('pairs.csv')).replace(/\r/g,''),pairs.trim());
    if(merged)assert.equal(read(file('integration.csv')).replace(/\r/g,''),integration.trim());
    if(integratedFull)assert.equal(read(file('endings.csv')).replace(/\r/g,''),integratedFullCsv(integratedFull).trim());
    if(rooms)assert.equal(read(file('rooms.csv')).replace(/\r/g,''),roomCsv(rooms).trim());
    if(solo)assert.equal(read(file('solo.csv')).replace(/\r/g,''),roomCsv(solo).trim());
  }
  console.log(JSON.stringify({old:pre.digests,new:post.digests,detectorCases,queueCases,historicalCases,localFormations,wallCase,lateWall,rejoin,corners,reversals,integrated,integratedFull,jungle,rooms,solo,...analysis},null,2));
}
if(require.main===module)main();
module.exports={validate,row,compare,csv,checkIntegrated,checkIntegratedFull,integratedFullCsv,checkRoutes,checkRooms,checkWatch,firstTenDifferences,checkDetector,checkQueueCases,checkReversals};
