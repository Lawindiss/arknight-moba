'use strict';
// Read-only replay of one measured late stop. Does not change the game,
// replace any of its functions, advance its RNG, or send diagnostic packets.
// node docs/balance/p0-lane-trace.cjs <snapshot> <match.json> <minion-id> [--group | --loop] > trace.json
const fs=require('node:fs'),path=require('node:path'),assert=require('node:assert/strict');
const fields=['id','kind','team','role','lane','bodyRadius189','speed','range','x','z','hp','alive',
  'routeIndex','target','laneTarget170','attackMoveUntil153','stun','root23','cd','harvester171',
  'attackUntil','slow','walkTick24','walkUsed24'];
const groupFields=fields.concat('helpTarget170','helpUntil170','helpX','helpZ','ignoredIds',
  'pursuit','revealedE','revealedA','brushId');
const read=file=>JSON.parse(fs.readFileSync(path.resolve(file),'utf8').replace(/^\uFEFF/,''));
const digest=game=>require('node:crypto').createHash('sha256').update(JSON.stringify(game)).digest('hex');
const pick=(u,f)=>{
  const v=u[f];
  return v!=null&&typeof v==='object'?v.id??null:v??null;
};
function expand(trace){
  const states=new Map();
  assert.deepEqual(trace.fields,trace.group?groupFields:fields);
  return trace.changes.map(([tick,clear,departed,moved],i)=>{
    assert.equal(tick,trace.first+i);
    for(const id of departed)assert.ok(states.delete(id));
    for(const [id,...delta]of moved){
      const u={...states.get(id),id};
      assert.equal(delta.length%2,0);
      for(let j=0;j<delta.length;j+=2){
        const k=delta[j],v=delta[j+1];
        assert.ok(Number.isInteger(k)&&k>0&&k<trace.fields.length);
        u[trace.fields[k]]=v;
      }
      states.set(id,u);
    }
    const units=[...states.values()];
    const open=units.filter(u=>u.kind==='tower'&&!u.alive).map(u=>u.id);
    return {tick,t:tick/trace.hz,clear,units,open};
  });
}
function collect(root,reference,unit,group=false,loop=false){
  process.env.ASH_BALANCE_BASELINE='0';
  process.env.ASH_BALANCE_ROOT=path.resolve(root);
  const {run}=require('./scrim-audit.cjs'),{observer}=require('./p0-scrim.cjs');
  const {id,digests,dt,limit,heroes,seed}=reference,hz=1/dt;
  assert.deepEqual(require('./match-lab.cjs').digests,digests);
  assert.equal(hz,reference.solo?20:40);
  const alert=(loop?reference.p0.loops:reference.p0.lateStalls).find(s=>s[0]===unit);
  assert.ok(alert,'expected a recorded movement warning');
  if(loop)group=true;
  const set=group&&!loop?reference.p0.lateStalls.filter(q=>q[1]===alert[1]&&q[2]===alert[2]&&
    q[3]<=alert[3]+alert[6]&&q[3]+q[6]>=alert[3]):[alert];
  const first=loop?Math.round((alert[5]-8.25)*hz):Math.round(Math.min(...set.map(s=>s[3]))*hz)-(group?1:0);
  const stop=loop?alert[5]+5:Math.max(...set.map(s=>s[3]+s[6]));
  const last=Math.round((group?Math.min(stop+(loop?0:30),reference.frames.at(-1).t):stop)*hz);
  const brush=group?require(path.resolve(root,'game/lan-core.cjs')).BRUSH9:null;
  const trace={id,unit,digests,heroes,seed,hz,limit,first,last,alert,reference:digest(reference),
    radius:group?36:30,fields:group?groupFields:fields,changes:[]};
  if(group)Object.assign(trace,{map:reference.map,group:set});
  if(loop)trace.loop=true;
  let previous=new Map();
  const o=observer(),observe=o.frame;
  o.frame=(m,n,delta)=>{
    observe(m,n,delta);
    if(n<first||n>last)return;
    assert.equal(n,m.tickNo);assert.ok(Math.abs(m.t-n*dt)<1e-6);
    const p=m.units.find(u=>u.id===unit);
    assert.ok(p?.alive&&p.kind==='minion');
    if(n===first){
      trace.route=p.route.map(q=>[q.x,q.z]);
      trace.ignored=Object.keys(p.ignoreHeroes170||{});
      trace.sense=m.c.aggro170?.minionSense??18;
      trace.walls=(m.map.walls23||[]).filter(w=>w.collision!==false&&w.points?.some(q=>Math.hypot(p.x-q.x,p.z-q.z)<trace.radius))
        .map(w=>({id:w.id,points:w.points.map(q=>[q.x,q.z])}));
    }
    const next=new Map(),moved=[];
    for(const u of m.units){
      if(u.kind!=='tower'&&u.kind!=='base'&&(!u.alive||Math.hypot(p.x-u.x,p.z-u.z)>trace.radius))continue;
      assert.ok(u.id&&!next.has(u.id));
      const row=fields.map(key=>pick(u,key)),old=previous.get(u.id),changes=[u.id];
      if(group)row.push(u.helpTarget170??null,u.helpUntil170??null,
        u.helpOrigin170?.x??null,u.helpOrigin170?.z??null,Object.keys(u.ignoreHeroes170||{}).sort().join(','),
        u.heroPursuit170?.id??null,u.revealed?.E??null,u.revealed?.A??null,brush.at(m.map,u)?.id??null);
      for(let k=1;k<row.length;k++){
        assert.ok(row[k]===null||typeof row[k]!=='object');
        if(!old||old[k]!==row[k])changes.push(k,row[k]);
      }
      if(changes.length>1)moved.push(changes);
      next.set(u.id,row);
    }
    const departed=[...previous.keys()].filter(k=>!next.has(k));
    trace.changes.push([n,m.nav.walkLine24(p,p.route[p.routeIndex]),departed,moved]);
    previous=next;
  };
  const result=run(id,limit,'base',false,o);
  assert.deepEqual(JSON.parse(JSON.stringify(result)),reference,'full replay changed');
  assert.equal(trace.changes.length,last-first+1);
  assert.equal(expand(trace).length,last-first+1);
  return trace;
}
if(require.main===module){
  const [root,file,id]=process.argv.slice(2);
  const loop=process.argv.includes('--loop');
  const records=file.endsWith('.ndjson')?fs.readFileSync(file,'utf8').trim().split(/\r?\n/).map(JSON.parse):[read(file)];
  const matches=records.filter(g=>(loop?g.p0.loops:g.p0.lateStalls)?.some(x=>x[0]===id));
  assert.equal(matches.length,1,'expected one matching recording');
  console.log(JSON.stringify(collect(root,matches[0],id,process.argv.includes('--group'),loop)));
}
module.exports={collect,expand,digest};
