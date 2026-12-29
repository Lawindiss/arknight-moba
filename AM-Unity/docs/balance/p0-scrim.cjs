'use strict';
// Measure unmodified live rules. Same runner for both immutable resource trees.
// node docs/balance/p0-scrim.cjs <AM-Unity or resource copy> <id> [seconds]
const path = require('node:path');
const assert = require('node:assert/strict');
const round = v => +v.toFixed(3);
function observer(warn=console.error,capture=null,watch=false){
  const units = new Map(), later=new Map(), towers=[], wards=new Set(), disabled=[], open=[];
  const motion=new WeakMap();
  let battle;
  const result = {enabled:false, waveUnits:0, stalls:[], blockedHp:0, earlyHp:0,
    firstLoss:null, firstBuys:[], wardUses:0, wardHits:0, exposedSeconds:[0,0]};
  const group = [[2,1,0],[5,4,3],[10,9,8]];
  // The 0.25 stop radius alone misses repeated two-step reversals. Sample
  // every quarter second across an uninterrupted, target-free route leg.
  // Two consecutive 8s windows with <1 unit net movement and >=2 travelled
  // count once. The weak map never alters pathfinding or simulation state.
  function checkMotion(p,t,tick,dt,engaged){
    let w=motion.get(p);
    if(w?.reported)return;
    if(engaged){if(w)motion.delete(p);return;}
    if(!w||w.i!==p.routeIndex||w.last!==tick-1){
      motion.set(p,{i:p.routeIndex,last:tick,x:p.x,z:p.z,d:0,samples:[],previous:false});
      return;
    }
    w.last=tick;
    w.d+=Math.hypot(p.x-w.x,p.z-w.z);
    w.x=p.x;w.z=p.z;
    if(tick%Math.round(.25/dt)!==0)return;
    const rows=w.samples;
    const sample={t,x:p.x,z:p.z,d:w.d,hp:p.hp,cd:p.cd};
    // Keep a quarter-second collision history for low-displacement motion,
    // including oscillations that leave the stricter 0.25 idle circle.
    const previous=rows.at(-4);
    if(capture?.around&&previous&&Math.hypot(p.x-previous.x,p.z-previous.z)<1)
      sample.around=capture.around(battle,p);
    rows.push(sample);
    if(rows.length<=32)return;
    const q=rows.shift(),net=Math.hypot(q.x-p.x,q.z-p.z),travel=w.d-q.d;
    const repeated=net<1&&travel>=2;
    if(w.previous&&repeated){
      const sample=[p.id,p.team,p.lane,p.role,p.routeIndex,round(t),round(p.x),round(p.z),round(travel),round(net)];
      warn('loop',...sample);
      if(capture)capture('loop',battle,p,w.samples);
      result.loops.push(sample);w.reported=true;
    }
    w.previous=repeated;
  }
  // Independent prerequisite calculation, allowing same-frame unlocks.
  function allowed(team,n){
    const row=open[team];
    const clear=group.some(lane=>lane.every(k=>row[k]));
    if(n===11)return clear && row[6] && row[7];
    if(n===6 || n===7)return clear;
    const lane=group.find(a=>a.includes(n));
    return lane.slice(0,lane.indexOf(n)).every(k=>row[k]);
  }
  return {
    begin(m){
      battle=m;
      result.enabled=!!m.c.balanceP0;
      if(result.enabled||watch)result.loops=[];
      for(const [i,team] of ['A','E'].entries()){
        open[i]=Array(12).fill(false);
        for(let j=0;j<12;j++){
          const u=m.units.find(p=>p.id===(j===11?'base'+team:'tower'+team+j));
          assert.ok(u);
          towers.push({u,hp:u.hp,i,j});
        }
      }
    },
    event(m,e){
      if(m.t>600+1e-6)return;
      if(e.type==='equipment160'&&e.kind==='wardHit')result.wardHits++;
    },
    frame(m,tick,dt){
      for(const slot of [1,4,6,9]){
        const p=m.players[slot];
        if(!disabled[slot]&&p.items.length){
          disabled[slot]=true;
          result.firstBuys.push([slot,round(m.t),p.items.slice()]);
        }
      }
      for(const r of towers){
        const hp=Math.max(0,r.u.hp);
        if(hp<r.hp){
          result.firstLoss??=round(m.t);
          if(m.t<240-1e-6)result.earlyHp+=r.hp-hp;
          // Defer to post-frame state for simultaneous last hits.
          open[r.i][r.j]=!r.u.alive;
        }
      }
      for(const r of towers){
        const hp=Math.max(0,r.u.hp);
        if(hp<r.hp && !allowed(r.i,r.j))result.blockedHp+=r.hp-hp;
        r.hp=hp;
      }
      for(let i=0;i<2;i++){
        const a=open[i];
        const oldTooth=m.map.id==='summoners-rift-14-1' && i===0?7:6;
        if(!a[11]&&a[oldTooth]&&a[2]&&a[5]&&a[10]&&!allowed(i,11))result.exposedSeconds[i]+=dt;
      }
      if(tick%Math.round(1/dt)===0)for(const p of m.players){
        for(const key of ['gold','hp','x','z','level','xp','ad','as','shield'])
          if(!Number.isFinite(p[key]??0))throw Error([m.t,p.id,key,p[key]].join(' / '));
      }
      const late=m.t>600+1e-6;
      // Keep the original ten-minute metric and the post-patch long-game
      // safety check separate. Carry a stop starting before 600 across it.
      if(late&&!result.enabled&&!watch)return;
      if(!late)for(const w of m.wards160||[])wards.add(w.id);
      const tracked=late?later:units;
      for(const p of m.units){
        if(p.kind!=='minion'||!p.lane||!p.alive||!Array.isArray(p.route))continue;
        let s=tracked.get(p);
        if(!s){
          const prev=late?units.get(p):null;
          tracked.set(p,s={x:prev?.x??p.x,z:prev?.z??p.z,t:prev?.t??m.t,worst:0});
          if(!late)result.waveUnits++;
        }
        const engaged=p.target||p.laneTarget170||p.stun>0||p.root23>0;
        if(result.enabled||watch)checkMotion(p,m.t,tick,dt,engaged);
        if(engaged||(p.x-s.x)**2+(p.z-s.z)**2>.0625){
          if(result.enabled&&capture?.clear&&m.t-s.t>=.25-1e-7)capture.clear(p);
          s.t=m.t;s.x=p.x;s.z=p.z;
        }
        if(result.enabled&&capture?.sample&&!s.at&&m.t-s.t>=.25-1e-7)
          capture.sample(m,p,s.t);
        if(m.t-s.t>s.worst){
          s.worst=m.t-s.t;
          if(s.worst>8+1e-7){
            if(!s.at && result.enabled){
              warn('stall',round(m.t),p.team,p.lane,p.id,p.role,p.costElite||'-',
                p.routeIndex,round(s.x),round(s.z),p.route[p.routeIndex]);
              if(capture)capture('stall',m,p,motion.get(p)?.samples,s);
            }
            s.at=[round(s.t),round(s.x),round(s.z)];
          }
        }
      }
      capture?.flush?.(m);
    },
    finish(m){
      capture?.flush?.(m,true);
      for(const [p,s]of units)if(s.at)result.stalls.push([p.id,p.team,p.lane,...s.at,round(s.worst)]);
      if((result.enabled||watch)&&m.t>600+1e-6){
        result.lateWaveUnits=later.size;
        result.lateStalls=[];
        for(const [p,s]of later)if(s.at)result.lateStalls.push([p.id,p.team,p.lane,...s.at,round(s.worst)]);
      }
      result.earlyHp=round(result.earlyHp);result.blockedHp=round(result.blockedHp);
      result.exposedSeconds=result.exposedSeconds.map(round); // counterfactual under original rule
      result.wardUses=wards.size;
      result.finalItems=m.players.map(p=>p.items.slice());
      return result;
    }
  };
}
// Optional local-only collision evidence. This data is never put in a match,
// replay or aggregate result. Retain the lead-up only if an alert fires.
function crowdTrace(capture,save){
  const histories=new WeakMap(),following=new Map();
  function around(m,p){
    const near=[];
    const goal=p.route[p.routeIndex];
    for(const u of m.units){
      if(!u.alive||u===p)continue;
      const cutoff=u.kind==='tower'||u.kind==='base'?23:18;
      if((p.x-u.x)**2+(p.z-u.z)**2>cutoff*cutoff&&
         (!goal||(goal.x-u.x)**2+(goal.z-u.z)**2>25))continue;
      near.push([u.id,u.team,u.kind,u.x,u.z,u.hp,u.bodyRadius189??0,u.target??u.laneTarget170??null]);
    }
    return near;
  }
  function sample(m,p){
    return [m.tickNo,m.t,p.x,p.z,p.hp,p.routeIndex,p.alive,p.target??p.laneTarget170??null,around(m,p)];
  }
  const record=(kind,m,p,trail,s)=>{
    capture(kind,m,p,trail);
    if(kind==='loop'){
      if(!following.has(p))following.set(p,{unit:p.id,tick:m.tickNo,x:p.x,z:p.z,t:m.t,rows:[]});
      return;
    }
    if(kind!=='stall')return;
    if(following.has(p))save(following.get(p));
    const h=histories.get(p);
    following.set(p,{unit:p.id,tick:m.tickNo,x:s.x,z:s.z,t:s.t,rows:h?.start===s.t?h.rows:[]});
    histories.delete(p);
  };
  record.around=around;
  record.clear=p=>histories.delete(p);
  record.sample=(m,p,start)=>{
    let h=histories.get(p);
    if(h?.start!==start)histories.set(p,h={start,rows:[]});
    h.rows.push(sample(m,p));
  };
  record.flush=(m,finished=false)=>{
    for(const [p,h]of following){
      if(h.rows.at(-1)?.[0]!==m.tickNo)h.rows.push(sample(m,p));
      if(!finished&&p.alive&&Math.hypot(p.x-h.x,p.z-h.z)<1&&m.t-h.t<180)continue;
      save(h);following.delete(p);
    }
  };
  return record;
}
if(require.main===module){
  const [dir,idText,limitText]=process.argv.slice(2);
  assert.ok(dir&&idText,'Expected resource root and match id');
  process.env.ASH_BALANCE_BASELINE='0';
  process.env.ASH_BALANCE_ROOT=path.resolve(dir);
  const id=Number(idText);
  const limit=limitText==null?([0,1,8,9].includes(id)?1800:600):Number(limitText);
  const {run}=require('./scrim-audit.cjs');
  // Optional offline evidence. Only whitelisted scalar fields, no references
  // into the simulation or new fields in player-facing snapshots.
  // --watch repeats the original matches with both movement detectors running
  // for the whole game. Preserve the original mode and all gameplay outputs.
  const watch=process.argv.slice(5).includes('--watch');
  const folder=watch?null:process.env.ASH_P0_DIAGNOSTICS_DIR;
  const capture=!folder?null:(kind,m,p,trail)=>{
    const fs=require('node:fs');
    fs.mkdirSync(folder,{recursive:true});
    const props=['id','kind','role','team','x','z','hp','alive','target','lane','laneTarget170',
      'speed','range','stun','root23','routeIndex','bodyRadius189','walkUsed24','walkTick24','cd','harvester171'];
    const nearby=m.units.filter(u=>u.id===p.id||u.kind==='tower'||u.kind==='base'||
      u.alive&&Math.hypot(p.x-u.x,p.z-u.z)<28).map(u=>Object.fromEntries(props
      .filter(k=>['string','number','boolean'].includes(typeof u[k])).map(k=>[k,u[k]])));
    const data={id,kind,t:m.t,tick:m.tickNo,unit:p.id,route:p.route.map(q=>[q.x,q.z]),
      ignored:Object.keys(p.ignoreHeroes170||{}),trail,nearby};
    const name=[id,kind,String(p.id).replace(/[^\w-]/g,'_'),m.tickNo].join('-')+'.json';
    fs.writeFileSync(path.join(folder,name),JSON.stringify(data));
  };
  const tracer=capture&&crowdTrace(capture,h=>{
    const name=[id,'crowd',String(h.unit).replace(/[^\w-]/g,'_'),h.tick].join('-')+'.json';
    require('node:fs').writeFileSync(path.join(folder,name),JSON.stringify(h));
  });
  console.log(JSON.stringify(run(id,limit,'base',false,observer(watch?()=>{}:console.error,tracer,watch))));
}
module.exports={observer,crowdTrace};
