'use strict';
// node docs/balance/map-audit.cjs [--fine | --waves | --joint | --march | --gate]
// 所有实验都只改当前进程内的副本，游戏不加载此文件。
const assert = require('node:assert/strict');
const { runtime, digests, forest, arena } = require('./match-lab.cjs');
const round = n => +n.toFixed(3);
const point = p => ({x:p.x, z:p.z});
const coords = p => [round(p.x), round(p.z)];
const mirror = p => ({x:-p.x, z:-p.z});
const distance = (a,b) => Math.hypot(a.x-b.x,a.z-b.z);
const length = points => points.slice(1).reduce((s,p,i)=>s+distance(p,points[i]),0);
const polygon = [[1.9,1.5],[1.5,1.9],[-1.5,1.9],[-1.9,1.5],
  [-1.9,-1.5],[-1.5,-1.9],[1.5,-1.9],[1.9,-1.5]];

function experiment({map=forest,solo=false,hulls=false,trim=0,split=false,guard=false,inspect=false,wardFix=false,fallback=false}={}) {
  const lab = runtime(42205, guard||inspect||wardFix ? { transform(core) {
    function replace(token,updated) {
      assert.equal(core.split(token).length,2,'实验条件已变化，请重新核对 '+token);
      core=core.replace(token,updated);
    }
    // 小兵离路点 <0.15 时，也要确认能直达下一点才跳过。
    if(guard)replace('D(p,plan.path[plan.index])<.15)plan.index++;',
      'D(p,plan.path[plan.index])<.15&&this.nav.walkLine24(p,plan.path[plan.index+1]))plan.index++;');
    if(inspect)replace('Object.freeze({version,geometryCheckInterval:.5',
      'Object.freeze({inspect:state,version,geometryCheckInterval:.5');
    if(wardFix) {
      // 内存版先保存旧冷却，投影越界就撤销。正式实现建议把校验放在写冷却前。
      replace("s.cd[id]=this.t+(fx.cd||1);if(['ward',",
        "const priorWardCD=s.cd[id];s.cd[id]=this.t+(fx.cd||1);if(['ward',");
      replace('this.wards160||(this.wards160=[]);const own=this.wards160.filter',
        'if(dist(p,q)>range+1e-6||!this.nav.walkClear24(q.x,q.z)){s.cd[id]=priorWardCD;return false;}'+
        'this.wards160||(this.wards160=[]);const own=this.wards160.filter');
      replace('v=>dist(v,w)<=(normal?v.r:v.detectR||0)',
        'v=>(normal||v.detectR>0)&&dist(v,w)<=(normal?v.r:v.detectR)');
      replace('}if(w.hp<=0){w.dead=true;enemies[0]&&(enemies[0].gold+=10);}',
        'if(w.hp<=0){w.dead=true;this.credit(p,10,w);break;}}');
    }
    return core;
  }} : null);
  const {api} = lab.begin({map,allHuman:true});
  const layer = lab.config.maps17[map];
  if(hulls) {
    const xy = polygon.flat().map(x=>Math.round(x*1e5));
    for(const name in layer.unityHulls254)
      layer.unityHulls254[name] = [layer.unityHulls254[name][0], ...xy];
  }
  if(trim) {
    // 改 v4 副本，再让 ashGrandSanctuary 做原始投影、碰撞采样和补塔。
    for(const id of ['sr-wall-110','sr-wall-210']) {
      const w=layer.map.walls23.find(a=>a.id===id), axis=w.layout185.axis;
      assert.equal(w.points.length,26);
      const p=axis.at(-1), a=axis.at(-2), k=trim/1.125/distance(a,p);
      const dx=(a.x-p.x)*k, dz=(a.z-p.z)*k;
      for(const v of [p,...w.points.slice(7,14)]) {
        v.x=(Math.round(v.x*1.125e6)/1.125e6)+dx;
        v.z=(Math.round(v.z*1.125e6)/1.125e6)+dz;
      }
    }
  }
  // 与 tower-audit 的普通十席一致。双方不下指令，不进入训练，不带海克斯。
  const heroes=['chen','gladiia','ceobe','exusiai','saria','ulpian','texas2','logos','schwarz','haruka'];
  const seats=heroes.map((hero,i)=>({hero,id:i?'seat'+i:'local',team:i<5?'A':'E',bot:false}));
  (solo?api.ashBeginSolo87:api.ashBeginRoom)({map,grandSanctuary:true,hero:'chen',team:'A',seats});
  const {m,dt,grid}=api.live();
  assert.ok(m.c.unitySkills256 && m.players.every(p=>!p.bot));
  if(fallback && grid) grid.current=()=>false;
  if(split) splitBrush(m.map);
  return {m,dt,grid,api,cover:api.core.BRUSH9,step:()=>api.ashLocalTick()};
}

// 沿原长轴对胶囊草做两次半平面裁切。中间六单位明区，两端各自拥有独立 ID。
function splitBrush(map) {
  map.brushes=map.brushes.flatMap(b=>{
    if(!['sr-grass-000','sr-grass-001'].includes(b.id))return [b];
    return [-1,1].map(side=>{
      const along=p=>side*((p.x-b.x)+(p.z-b.z))*Math.SQRT1_2-3;
      const points28=[];
      let a=b.points28.at(-1);
      for(const v of b.points28) {
        if((along(v)>=0)!==(along(a)>=0)) {
          const k=along(a)/(along(a)-along(v));
          points28.push({x:a.x+k*(v.x-a.x),z:a.z+k*(v.z-a.z)});
        }
        if(along(v)>=0)points28.push(v);
        a=v;
      }
      const delta=side*(b.rx+3)*.5*Math.SQRT1_2;
      return {...b,id:b.id+(side>0?'-hi':'-lo'),points28,x:b.x+delta,z:b.z+delta,rx:(b.rx-3)/2};
    });
  });
}

function edges(ps,fn) {
  let a=ps.at(-1);
  for(const b of ps) {if(fn(a,b))return true; a=b;}
  return false;
}
function area(ps) {
  let sum=0;
  edges(ps,(a,b)=>{sum+=a.x*b.z-a.z*b.x;});
  return Math.abs(sum)/2;
}
const cross=(a,b,p)=>(b.x-a.x)*(p.z-a.z)-(b.z-a.z)*(p.x-a.x);
const crosses=(a,b,c,d)=>cross(a,b,c)*cross(a,b,d)<0 && cross(c,d,a)*cross(c,d,b)<0;
function toPolygon(p,ps) {
  let min=Infinity;
  edges(ps,(a,b)=>{
    const dx=b.x-a.x, dz=b.z-a.z;
    const t=Math.max(0,Math.min(1,((p.x-a.x)*dx+(p.z-a.z)*dz)/(dx*dx+dz*dz||1)));
    min=Math.min(min,Math.hypot(p.x-a.x-t*dx,p.z-a.z-t*dz));
  });
  return min;
}
function gap(ps,qs) {
  if(edges(ps,(a,b)=>edges(qs,(c,d)=>crosses(a,b,c,d))))return 0;
  return Math.min(...ps.map(p=>toPolygon(p,qs)),...qs.map(p=>toPolygon(p,ps)));
}
function bounds(ps) {
  const x=ps.map(p=>p.x),z=ps.map(p=>p.z);
  return [Math.min(...x),Math.min(...z),Math.max(...x),Math.max(...z)];
}
function walkComponent(nav) {
  const seen=nav.block.slice(), todo=[nav.cell(nav.resolve(0,0))];
  assert.equal(seen[todo[0]],0);
  seen[todo[0]]=1;
  for(let k=0;k<todo.length;k++) {
    const i=todo[k],p=nav.point(i);
    for(const j of [i-1,i+1,i-nav.n,i+nav.n]) {
      if(seen[j]===0 && nav.walkLine24(p,nav.point(j))) {seen[j]=1;todo.push(j);}
    }
  }
  return {reachable:todo.length,disconnected:seen.filter(t=>!t).length};
}
function survey({m,grid,cover},step) {
  const {map,nav}=m, walls=nav.arenaWalls160;
  const towers=m.units.filter(t=>t.kind==='tower');
  const hulls=towers.map(t=>m.constructor.towerHull255(nav,t));
  assert.equal(new Set(hulls.map(h=>h.id)).size,22);
  const permanent=walls.filter(w=>!hulls.includes(w));
  const jungle=permanent.filter(w=>w.layout185?.kind==='jungle');
  const gaps=(wall,other)=>other.filter(w=>w!==wall).map(w=>({
    id:w.id,d:gap(wall.points,w.points)
  })).sort((a,b)=>a.d-b.d);
  const clearances=hulls.map((h,i)=>{
    const t=towers[i], [x,z,X,Z]=bounds(h.points);
    const closest=gaps(h,permanent)[0];
    const brush=Math.min(...map.brushes.map(b=>toPolygon(t,b.points28)));
    return {id:t.id,wall:closest.id,gap:round(closest.d),brush:round(brush),
      boxOffset:round(distance(t,{x:(x+X)/2,z:(z+Z)/2}))};
  }).sort((a,b)=>a.gap-b.gap);
  const grass={step,sites:map.brushes.length,samples:0,blocked:0,inWall:0,
    sitesBlocked:0,sitesInWall:0,centresBlocked:[],overlap:0};
  for(const bed of map.brushes) {
    const [x0,z0,x1,z1]=bounds(bed.points28);
    const near=walls.filter(w=>w.minX<=x1+5&&w.maxX>=x0-5&&w.minZ<=z1+5&&w.maxZ>=z0-5);
    const needsAnchor=!nav.walkClear24(bed.x,bed.z);
    let best;
    let solid=0,blocked=0;
    for(let x=Math.ceil(x0/step)*step;x<=x1;x+=step)
      for(let z=Math.ceil(z0/step)*step;z<=z1;z+=step) {
        const p={x,z};
        if(!cover.contains(bed,p))continue;
        grass.samples++;
        if(cover.at(map,p)!==bed)grass.overlap++;
        if(nav.walkClear24(x,z)) {
          if(needsAnchor) {
            const clearance=Math.min(toPolygon(p,bed.points28),...near.map(w=>toPolygon(p,w.points)-.65));
            const offset=distance(p,bed);
            if(!best||clearance>best.clearance||(clearance===best.clearance&&offset<best.offset))
              best={p,clearance,offset};
          }
          continue;
        }
        blocked++;
        if(near.some(w=>cover.contains({points28:w.points},p)))solid++;
      }
    if(solid)grass.sitesInWall++;
    if(blocked)grass.sitesBlocked++;
    grass.blocked+=blocked;grass.inWall+=solid;
    if(needsAnchor) {
      const q=nav.resolve(bed.x,bed.z);
      grass.centresBlocked.push({id:bed.id,at:coords(bed),resolved:coords(q),
        sameBrush:cover.at(map,q)===bed,anchor:best&&coords(best.p),clearance:best&&round(best.clearance)});
    }
  }
  const obstacles=[...map.camps,...map.objectives,...map.crabs,...map.fountains28]
    .filter(p=>!nav.walkClear24(p.x,p.z)).map(p=>p.id);
  const jungleGap=jungle.length?round(Math.min(...jungle.map(w=>gaps(w,permanent)[0].d))):null;
  return {id:map.id,revision:map.unityJungle,signature:nav.laneMapSignature176,
    fastGrid:!!grid?.current(),width:2*map.halfX,permanent:permanent.length,jungle:jungle.length,jungleGap,
    lanes:map.lanes.map(l=>[l.id,round(length(l.points))]),camps:map.camps.length,
    objectives:map.objectives.length,crabs:map.crabs.length,obstacles,
    ...walkComponent(nav),grass,towers:towers.length,
    meanHullArea:round(hulls.reduce((s,h)=>s+area(h.points),0)/hulls.length),
    maxOffset:Math.max(...clearances.map(c=>c.boxOffset)),nearestBrush:Math.min(...clearances.map(c=>c.brush)),
    narrowest:clearances.slice(0,6)};
}

function travel({m,dt},reduced=false) {
  const {map,nav}=m, h=m.players[0], home=map.fountains28.find(f=>f.team==='A');
  const zero={x:0,z:0}, lane=map.lanes.find(l=>l.id==='bot'), side=lane.points[(lane.points.length-1)/2];
  const {blue,red,raptor,golem,gromp}=Object.fromEntries(map.camps.filter(c=>c.team==='A').map(c=>[c.kind,c]));
  const pit=map.objectives.find(o=>o.epic163==='baron');
  const tests=[
    ['wall110',{x:-80,z:-9},{x:-80,z:3}],['raptor-red',raptor,red],
    ['red-mid',red,zero],['red-golem',red,golem]
  ];
  if(!reduced)tests.push(['spawn-mid',home,zero],['spawn-side',home,side],
    ['spawn-blue',home,blue],['spawn-red',home,red],['mid-side',zero,side],
    ['mid-dragon',zero,mirror(pit)],['blue-baron',blue,pit],['gromp-baron',gromp,pit]);
  // 测走路本身，不跑野怪、塔、小兵或 AI。每个起点都已解除五秒出生锁。
  function route(start,to) {
    assert.ok(nav.walkClear24(start.x,start.z)&&nav.walkClear24(to.x,to.z));
    Object.assign(h,{...point(start),path:null,pathGoal:null,pathTime:-1,speed:11.5});
    let walked=0,ticks=0;
    while(distance(h,to)>.25 && ticks<60/dt) {
      const p=point(h);
      ticks++;m.tickNo++;m.t+=dt;
      m.navigate(h,to,dt);
      assert.ok(nav.walkClear24(h.x,h.z)&&distance(p,h)<=h.speed*dt+1e-6);
      walked+=distance(p,h);
    }
    assert.ok(distance(h,to)<=.25);
    return {sec:round(ticks*dt),length:round(walked)};
  }
  m.t=10;
  return tests.map(([label,a,b])=>({label,direct:round(distance(a,b)),
    A:route(a,b),rotated:route(mirror(a),mirror(b))}));
}

function visibility({m,cover,api}) {
  m.t=10;
  const h=m.players[0],e=m.players[5];
  const view=p=>JSON.parse(api.ashUnitySeatView({team:p.team,player:p.id}));
  function compare() {
    const seen=m.visible(e.team,h);
    assert.equal(seen,view(e).units.some(u=>u.id===h.id));
    return {seen,brush34:view(h).brush34};
  }
  Object.assign(h,{x:-80,z:-9});Object.assign(e,{x:-80,z:3});
  const wall={...compare(),distance:distance(h,e),walk:m.nav.walkLine24(h,e),skillLine:m.clearLine23(h,e)};
  const centre={x:-15.8976,z:15.8976};
  const at=s=>({x:centre.x+s*Math.SQRT1_2,z:centre.z+s*Math.SQRT1_2});
  Object.assign(h,at(-5.5));
  Object.assign(e,{x:h.x+4,z:h.z-4});
  const outside=compare();
  e.items=['arena_3179'];m.stats(e);
  const detector=compare();
  e.items=[];m.stats(e);
  Object.assign(e,at(5.5));
  const oppositeEnds=compare();
  const wardCanSee=m.visible(e.team,h,[{...centre,r:12,detectR:0}]);
  Object.assign(e,at(-6.5));
  const sameBrush=compare();
  m.damage(h,e,20);
  const active=compare(), duration=round(h.brushRevealedUntil-m.t);
  m.t+=1.51;
  const expired=compare();
  return {wall,centreCovered:!!cover.at(m.map,centre),outside,detector,
    oppositeEnds,wardCanSee,sameBrush,active,duration,expired};
}

function wardReceipt(shooter,wardFix=false,simultaneous=false) {
  const {m,dt,api,step}=experiment({wardFix});
  m.t=10;
  const a=m.players[0],enemies=m.players.slice(5,7);
  assert.equal(m.purchase(a,'arena_3865'),true);
  const eyes=p=>JSON.parse(api.ashUnitySeatView({team:p.team,player:p.id})).wards160;
  Object.assign(a,{x:0,z:0});
  Object.assign(enemies[shooter],{x:1,z:12});
  Object.assign(enemies[1-shooter],{x:0,z:14});
  const at={x:0,z:12};
  assert.ok(m.intent(a.id,{type:'item160',slot:0,p:at}));
  const [w]=eyes(a);
  assert.ok(w);
  const hidden=eyes(enemies[shooter]).length;
  const p=enemies[shooter];
  p.x=at.x;
  const coincident=eyes(p).length;
  p.x=at.x+.001;
  const oneMillistep=eyes(p).length;
  p.x=1;
  p.items=['arena_3179'];m.stats(p);
  const detected=eyes(p).length;
  const before=enemies.map(e=>e.gold);
  assert.ok(m.intent(p.id,{type:'attack',p:at}));
  if(simultaneous)assert.ok(m.intent(enemies[1-shooter].id,{type:'attack',p:at}));
  for(let i=0;i<.5/dt;i++)step();
  const hits=m.events.filter(e=>e.kind==='wardHit').map(e=>e.from);
  const gold=enemies.map((e,i)=>[e.id,round(e.gold-before[i])]);
  if(wardFix) {
    assert.equal(coincident,0);
    assert.deepEqual(hits,[p.id]);
    assert.equal(gold[shooter][1],10);
    assert.equal(gold[1-shooter][1],0);
    if(simultaneous)assert.ok(enemies[1-shooter].cd<=0);
  }
  return {wardFix,simultaneous,radius:w.r,hp:w.hp,duration:w.end-10,cd:a.shop160.cd.arena_3865-10,
    hidden,coincident,oneMillistep,detected,after:eyes(a).length,shooter:p.id,
    hits,gold,attackCd:enemies.map(e=>round(e.cd))};
}

// 两图各复现一个指向墙内、落点投影距离超过 16 的实例。检查实际视角快照和冷却。
function wardRange(map,wardFix=false) {
  const {m,api}=experiment({map,wardFix});
  const p=m.players[0];
  m.t=10;
  assert.equal(m.purchase(p,'arena_3865'),true);
  Object.assign(p,map===forest?{x:-104,z:42}:{x:76,z:-51});
  const aim={x:p.x-16,z:p.z},q=m.nav.resolve(aim.x,aim.z);
  assert.ok(m.nav.walkClear24(p.x,p.z));
  const ok=m.intent(p.id,{type:'item160',slot:0,p:aim});
  const [w]=JSON.parse(api.ashUnitySeatView({team:p.team,player:p.id})).wards160;
  const cd=Math.max(0,(p.shop160.cd.arena_3865||0)-m.t);
  if(wardFix) {
    assert.ok(!ok&&!w&&cd===0);
    assert.ok(m.intent(p.id,{type:'item160',slot:0,p:point(p)}));
  }
  return {map,wardFix,start:coords(p),aim:coords(aim),projected:coords(q),
    accepted:!!ok,landed:w?coords(w):null,actual:w?round(distance(p,w)):null,cd};
}

// 明确区分当前 visible、视线穿越墙身、可步行。只统计实验区域的整数格，不能外推为实战曝光率。
function sightSample({m}) {
  const {map,nav}=m;
  const sources=[
    ['mid',0,0,26],['mid-minion',0,0,18],['central-ward',-15.8976,15.8976,12],
    ['raptor',-80.8128,-29.1456,26],['red',-86.4432,13.5792,26],
    ['wall110',-80,-9,26],['baron',39.744,-81.8064,26]
  ];
  return sources.map(([name,x,z,r])=>{
    const s={x,z,r,detectR:0};
    const walls=nav.arenaWalls160.filter(w=>['jungle','objective'].includes(w.layout185?.kind)
      && w.minX<=x+r&&w.maxX>=x-r&&w.minZ<=z+r&&w.maxZ>=z-r);
    let open=0,visible=0,across110=0,acrossJungle=0,acrossPit=0;
    for(let i=Math.ceil(x-r);i<=x+r;i++)for(let j=Math.ceil(z-r);j<=z+r;j++) {
      const p={x:i,z:j,team:'E',kind:'hero',alive:true};
      if(distance(p,s)>r || !nav.walkClear24(i,j))continue;
      open++;
      if(!m.visible('A',p,[s]))continue;
      visible++;
      const crossed=walls.filter(w=>edges(w.points,(a,b)=>crosses(s,p,a,b)));
      if(crossed.some(w=>w.id==='sr-wall-110'))across110++;
      if(crossed.some(w=>w.layout185.kind==='jungle'))acrossJungle++;
      if(crossed.some(w=>w.layout185.kind==='objective'))acrossPit++;
    }
    return {name,open,visible,across110,acrossJungle,acrossPit};
  });
}

function checkWave(spec,seconds=65) {
  const {m,dt,grid,step}=experiment(spec);
  const positions=new Map(), samples=new Map(), seen=new Set();
  const recovery=spec.recovery && require('./tower-audit.cjs').probeRecovery(m,'stepReset8');
  const first=new Map(),firstMax=new Map();
  for(let i=0;i<seconds/dt;i++) {
    step();
    for(const p of m.units) {
      if(p.kind!=='minion'||!p.alive)continue;
      if(recovery) recovery.check(p);
      seen.add(p.id);
      // 对照 tower-audit 的首波口径，独立于下面的三波停滞筛查。
      if(p.firstWave93) {
        const anchor=first.get(p.id);
        if(!anchor||p.laneTarget170||distance(p,anchor)>.25)first.set(p.id,{...point(p),at:m.t});
        else firstMax.set(p.id,Math.max(firstMax.get(p.id)||0,m.t-anchor.at));
      }
      if(p.laneTarget170||p.target){positions.delete(p.id); continue;}
      const start=positions.get(p.id);
      if(!start||distance(p,start)>.25) positions.set(p.id,{...point(p),at:m.t});
      else if(m.t-start.at>5 && (p.team==='A'?-1:1)*(p.x+p.z)>20) {
        const prev=samples.get(p.id);
        if(!prev || prev.seconds<m.t-start.at)
          samples.set(p.id,{id:p.id,role:p.role,team:p.team,lane:p.lane,at:coords(p),
            since:round(start.at),seconds:round(m.t-start.at),index:p.routeIndex});
      }
    }
  }
  return {spec,signature:m.nav.laneMapSignature176,fastGrid:!!grid?.current(),
    seen:seen.size,stalled:[...samples.values()],firstMax:round(Math.max(0,...firstMax.values())),
    firstOver8:[...firstMax].filter(([,v])=>v>8).map(([id,v])=>[id,round(v)]),
    recovery:recovery?.triggered};
}

// 仅用于圣堂固定的四个己方塔心，进入塔前四单位时将下一路点交给原寻路。
// 验证平面、阵营、路段和路径，不改坐标、地图、路点数组、速度及碰撞。
function installGate(m) {
  const advance=m.laneAdvance176,towers=m.units.filter(u=>u.kind==='tower'),crossed={};
  m.laneAdvance176=function(p,dt) {
    const i=p.routeIndex,route=p.route;
    if(i===1&&!p.target&&!p.laneTarget170&&route?.length>2) {
      const [a,b,c]=route;
      const tower=towers.find(t=>t.alive&&t.team===p.team&&distance(t,b)<.001);
      if(tower&&!m.nav.walkClear24(b.x,b.z)) {
        const dx=(b.x-a.x)/distance(a,b),dz=(b.z-a.z)/distance(a,b);
        const ahead=(p.x-b.x)*dx+(p.z-b.z)*dz;
        const side=(p.z-b.z)*dx-(p.x-b.x)*dz;
        if(ahead>=-4&&Math.abs(side)<=8&&m.nav.walkClear24(c.x,c.z)&&m.nav.path(p,c).length) {
          p.routeIndex=2;
          crossed[p.id]=[tower.id,round(m.t),...coords(p)];
        }
      }
    }
    return advance.call(this,p,dt);
  };
  return crossed;
}
function gateCheck({solo=false,gate=false,recovery=true,seconds=96}={}) {
  const {m,dt,step,api,grid}=experiment({solo,inspect:true});
  const crossings=gate?installGate(m):null;
  const probe=recovery?require('./tower-audit.cjs').probeRecovery(m,'stepReset8'):null;
  const anchors=new Map(),stalls=new Set(),atTower={},sides={},longest={},problems=[];
  const prev=new Map(),checks={invalid:0,overBudget:0,back:0,skip:0,skipFromOne:0},first={};
  const blockers=m.units.filter(q=>q.kind==='tower'&&['towerA8','towerE8','towerA0','towerE0'].includes(q.id));
  const log=[];
  for(let i=0;i<seconds/dt;i++) {
    step();
    for(const p of m.units) {
      if(p.kind!=='minion'||!p.alive)continue;
      const old=prev.get(p.id);
      const record=k=>{checks[k]++;first[k]??=[p.id,round(m.t),old?.index,p.routeIndex];};
      if(!m.nav.walkClear24(p.x,p.z)||old&&!m.nav.walkLine24(old,p))record('invalid');
      if(p.walkTick24===m.tickNo&&p.walkUsed24>p.speed*dt+1e-6)record('overBudget');
      if(old&&p.routeIndex<old.index)record('back');
      if(old&&p.routeIndex>old.index+1){record('skip');if(old.index===1)record('skipFromOne');}
      prev.set(p.id,{...point(p),index:p.routeIndex});
      const cnt=probe?.triggered[p.id]||0;
      if(probe)probe.check(p);
      const after=probe?.triggered[p.id]||0;
      const start=anchors.get(p.id);
      if(p.target||p.laneTarget170)anchors.delete(p.id);
      else if(!start||distance(p,start)>.25)anchors.set(p.id,{...point(p),at:m.t});
      else if(m.t-start.at>5&&(p.team==='A'?-1:1)*(p.x+p.z)>20)stalls.add(p.id);
      if(p.lane==='mid')continue;
      const [a,b]=p.route,tower=blockers.find(t=>t.team===p.team&&distance(t,b)<.001);
      if(!tower)continue;
      const ahead=((p.x-b.x)*(b.x-a.x)+(p.z-b.z)*(b.z-a.z))/distance(a,b);
      if(!atTower[p.id])atTower[p.id]={id:p.id,tower:tower.id,role:p.role,spawn:round(m.t)};
      const stat=atTower[p.id];
      if(ahead>=-4&&stat.in===undefined)stat.in=round(m.t);
      if(ahead>=4&&stat.out===undefined) {
        stat.out=round(m.t);stat.time=round(stat.out-stat.in);
        (sides[tower.id]??=[]).push(stat.time);
        if(!longest[tower.id]||longest[tower.id].time<stat.time)longest[tower.id]=stat;
        if(stat.time>5)problems.push(stat);
      }
      if(tower.id==='towerE8'&&p.role==='siege'&&stat.spawn>=58&&stat.spawn<61&&(after>cnt||m.t>=60&&m.t<80&&i%Math.round(1/dt)===0)) {
        const s=api.core.LaneNavigation176.inspect(p);
        log.push([round(m.t),after>cnt?after:0,coords(p),p.routeIndex,s.plan?.goal?coords(s.plan.goal):null]);
      }
    }
  }
  for(const t of Object.values(atTower))if(t.out===undefined&&t.spawn+10<m.t)problems.push(t);
  return {solo,gate,recovery,seconds,fastGrid:grid.current(),seen:prev.size,checks,first,
    stalls:[...stalls],triggered:probe?.triggered,
    crossings:crossings&&Object.keys(crossings).length, sides,longest,problems,
    siege:Object.values(atTower).filter(t=>t.role==='siege'),log};
}

// 近塔地形逐点抽样。其余友塔固定 20，外塔改变半径时独立统计可走区域和草区。
function outerRange({m,cover},step=.5) {
  const towers=m.units.filter(t=>t.kind==='tower'),outer=towers.filter(t=>!t.inner);
  assert.equal(outer.length,6);
  return outer.map(t=>{
    const rest=towers.filter(s=>s.team===t.team&&s!==t);
    const rows=[19,20,21].map(r=>({r,walk:0,brush:0,overlap:0}));
    for(let x=Math.ceil((t.x-21)/step)*step;x<=t.x+21;x+=step)
      for(let z=Math.ceil((t.z-21)/step)*step;z<=t.z+21;z+=step) {
        const p={x,z},d=distance(p,t);
        if(d>21||!m.nav.walkClear24(x,z))continue;
        const grass=!!cover.at(m.map,p),overlap=rest.some(s=>distance(p,s)<=20);
        for(const row of rows)if(d<=row.r){
          row.walk++; if(grass)row.brush++; if(overlap)row.overlap++;
        }
      }
    return {id:t.id,lane:t.lane,step,rows};
  });
}

// 参照 tools/tests/sanctuary-navigation.test.cjs 的红营残血撤退用例，逐帧测实际 AI。
function withdraw(solo,trim,team) {
  const {m,dt}=experiment({solo,trim});
  const p=m.players.find(u=>u.team===team),sign=team==='A'?1:-1;
  const start={x:-83.3*sign,z:12.05*sign},home=team==='A'?m.map.allyBase:m.map.enemyBase;
  m.t=10;
  Object.assign(p,start,{bot:true,hp:p.maxHp*.08,lastHit:m.t,aiThink:2,speed:13.8285,goal:null,target:null,path:null});
  m.ai(p,dt);m.t+=.35;
  let illegal=0,other=0;
  for(let i=0;i<6/dt;i++) {
    const at=point(p);
    m.tickNo++;m.t+=dt;p.lastHit=m.t;m.ai(p,dt);
    if(m.aiState198(p).mode!=='withdraw')other++;
    if(!m.nav.walkClear24(p.x,p.z)||distance(at,p)>dt*p.speed+1e-6)illegal++;
  }
  return {solo,trim,team,hero:p.hero,advance:round(distance(start,home)-distance(p,home)),illegal,other};
}

// 开阔地的首次可见与首帧起手。只测指定落点，走近后的攻击另记，不倒算为原地可打。
function attackWarning(){
  const game=runtime(42205), rows=[];
  const heroes=['typhon','gladiia','ceobe','exusiai','saria','ulpian','texas2','logos','schwarz','haruka'];
  for(const map of [forest,arena])for(const solo of [false,true]){
    for(const d of [26.01,26,25.31,25.30,25.29,17.51,17.50,17.49]){
      const {m,step,dt}=game.begin({map,solo,allHuman:true,heroes});
      const p=m.players[0],q=m.players[5],heavy=d>20;
      m.wave=1e5;m.t=300;
      Object.assign(p,{x:-d/Math.SQRT2,z:-d/Math.SQRT2});
      Object.assign(q,{x:0,z:0});
      for(const v of [p,q]){
        Object.assign(v,{level:6,skillLv:[2,2,1]});m.stats(v);v.hp=v.maxHp;v.mp=v.maxMp;
        assert.ok(m.nav.walkClear24(v.x,v.z));
      }
      const seen=m.visible(q.team,p,[{kind:'hero',x:0,z:0,r:26,detectR:0}]);
      assert.equal(seen,d<=26);
      assert.equal(m.visible(q.team,p),seen);assert.equal(m.visible(p.team,q),seen);
      const row={map,hz:1/dt,d,heavy,seen,speed:p.speed};
      const attack=m.attack,emit=m.emit;
      m.attack=function(a,target,...args){
        if(a===p&&target===q&&!row.range){row.range=round(p.range);row.gap=round(distance(p,q));}
        return attack.call(this,a,target,...args);
      };
      m.emit=function(e){
        if(e.from===p.id&&e.to===q.id&&['attack','hit'].includes(e.type))row[e.type]??=round(m.t-300);
        return emit.call(this,e);
      };
      const point={x:0,z:0};
      assert.ok(m.intent(p.id,heavy?{type:'skill',i:2,p:point}:{type:'attack',target:q.id,p:point}));
      step();
      row.windup=p.attack188?.phase==='windup';
      row.after=round(distance(p,q));
      assert.equal(row.windup,d<=(heavy?25.30:17.50));
      for(let i=1;i<1.25/dt;i++)step();
      if(row.windup){
        assert.equal(row.range,heavy?24.3:16.5);
        assert.ok(row.attack>0&&row.hit>=row.attack);
      }
      rows.push(row);
    }
  }
  return rows;
}
module.exports={installGate};
if(require.main===module && process.argv.includes('--warning')){
  console.log(JSON.stringify({digests,rows:attackWarning()}));
}else if(require.main===module && process.argv.includes('--gate')) {
  const os=require('node:os');
  os.setPriority(process.pid,os.constants.priority.PRIORITY_BELOW_NORMAL);
  console.log(JSON.stringify({digests,seconds:96}));
  for(const f of [{},{gate:true},{gate:true,solo:true},{gate:true,recovery:false}])
    console.log(JSON.stringify(gateCheck(f)));
} else if(require.main===module && process.argv.includes('--march')) {
  const seconds=130;
  console.log(JSON.stringify({digests,seconds}));
  for(const map of [forest,arena])for(const solo of [false,true])
    console.log(JSON.stringify(checkWave({map,solo,recovery:true},seconds)));
} else if(require.main===module && process.argv.includes('--joint')) {
  console.log(JSON.stringify({digests,seconds:65}));
  for(const map of [forest,arena])for(const solo of [false,true])for(const hulls of [false,true])
    console.log(JSON.stringify(checkWave({map,solo,hulls,recovery:true,fallback:true})));
} else if(require.main===module && process.argv.includes('--waves')) {
  console.log(JSON.stringify({digests,seconds:65}));
  for(const map of [forest,arena])for(const extra of [
    {},{fallback:true},{hulls:true,fallback:true},{guard:true},{solo:true},{solo:true,fallback:true},{solo:true,hulls:true,fallback:true}
  ]) {
    if(process.argv.includes('--solo')&&!extra.solo)continue;
    console.log(JSON.stringify(checkWave({map,...extra})));
  }
} else if(require.main===module) {
  const step=process.argv.includes('--fine')?.125:.25;
  const live=experiment(), arenaLive=experiment({map:arena}),walls=experiment({trim:4}), grass=experiment({split:true});
  const combined=experiment({hulls:true,trim:4,split:true});
  const report={
    digests,surveys:{live:survey(live,step),arena:survey(arenaLive,step),
      combined:survey(combined,step)},
    towerRange:{live:outerRange(live,step*2),arena:outerRange(arenaLive,step*2)},
    sight:{live:sightSample(live),trim:sightSample(walls),split:sightSample(grass),combined:sightSample(combined)},
    vision:{live:visibility(experiment()),split:visibility(experiment({split:true}))},
    ward:[false,true].flatMap(fix=>[wardReceipt(0,fix),wardReceipt(1,fix),wardReceipt(0,fix,true)]),
    wardRange:[forest,arena].flatMap(map=>[wardRange(map),wardRange(map,true)]),
    travel:{room:travel(live),trim:travel(walls,true),solo:travel(experiment({solo:true}),true),
      soloTrim:travel(experiment({solo:true,trim:4}),true),combined:travel(combined,true)}
  };
  if(process.argv.includes('--fine'))report.withdraw=[false,true].flatMap(solo=>
    [0,4].flatMap(trim=>['A','E'].map(team=>withdraw(solo,trim,team))));
  console.log(JSON.stringify(report,null,2));
}
