'use strict';
// node tools/tests/unity-tower-hulls254.cjs [2.5.4/game] [new-report.json]
// The combat suite attacks one real tower per board. This test isolates the
// retirement callback, covering every tower including protected nexus towers.
const fs=require('node:fs'),assert=require('node:assert/strict'),vm=require('node:vm'),crypto=require('node:crypto'),path=require('node:path');
const root=path.resolve(__dirname,'../../unity/Assets/Resources');
const src=path.resolve(process.argv[2]||process.env.ASH254_GAME||'D:/CodexBuild/ark-moba-sync197/.local/rel254/b3/game');
const read=(d,f)=>fs.readFileSync(path.join(d,f),'utf8'),sha=b=>crypto.createHash('sha256').update(b).digest('hex');
const sources=['Match/Core.bytes','Match/Draft.bytes','Match/Studio.bytes','LocalMatch.js.txt','Match/Config.bytes'];
const g=vm.createContext({module:{exports:{}}}),original=vm.createContext({module:{exports:{}}});
const suite={id:'UNITY-MIG-03-R4',mode:'Node VM, sequential openTower255 callback with explicit death fixtures. No native rendering.',sha256:{runner:sha(fs.readFileSync(__filename))},boards:[]};
for(const file of sources){
  const raw=read(root,file);suite.sha256[file]=sha(raw);
  if(file==='Match/Config.bytes')g.ashCatalog(JSON.parse(raw));
  else vm.runInContext(raw,g,{filename:file});
}
const server=read(src,'lan-core.cjs'),config=read(src,'lan-config.json');
assert.equal(sha(server),'8df4dafc4f560401eb86c93f00dc6a09f78182625954fca68fe7046508f24061');
assert.equal(sha(config),'94b37f22537b58b773b64142cb0fe664efae3667481c0db4436c11f32a8f9b74');
suite.sha256.server=sha(server);suite.sha256.config=sha(config);
vm.runInContext(server,original,{filename:'2.5.4.cjs'});
const arena='summoners-rift-14-1',forest='sanctuary-forest-185';
const clone=x=>JSON.parse(JSON.stringify(x));
for(const [map,grand] of [[arena,false],[forest,false],[forest,true]]){
  const c=JSON.parse(config),baseline=new original.module.exports.Match({...c,...c.maps17[map]},[{id:'local',hero:'wisdel',team:'A'}],{fillAI:true});
  const source=JSON.parse(read(root,'Match/Config.bytes')).maps17[map];
  if(grand)g.ashGrandSanctuary(source);
  const board=JSON.parse(g.ashBegin({map,hero:'wisdel',team:'A',grandSanctuary:grand})).map;
  const preserved=source.map.walls23.length;
  assert.deepEqual(board.walls23.slice(0,preserved),clone(source.map.walls23));
  for(const k of ['lanes','towersA','towersE','brushes','surfaces28'])
    assert.deepEqual(board[k],clone(source.map[k]),map+' changed '+k);
  const m=vm.runInContext('battle',g),grid=vm.runInContext('walkGrid',g);
  assert(grid&&grid.current());
  const towers=m.units.filter(u=>u.kind==='tower'),hulls=new Set();
  for(const tower of towers){
    const hull=m.constructor.towerHull255(m.nav,tower),from=baseline.units.find(v=>v.id===tower.id);
    const reference=baseline.constructor.towerHull255(baseline.nav,from);
    assert(hull && reference && hull.points.length===reference.points.length);
    for(const [i,p] of hull.points.entries()){
      for(const axis of ['x','z'])assert(Math.abs(p[axis]-tower[axis]-reference.points[i][axis]+from[axis])<.000006,tower.id+' local coordinate');
    }
    assert(!grid.point(tower.x,tower.z),tower.id+' starts open');hulls.add(hull);
  }
  assert.equal(hulls.size,22);
  const keep=m.nav.arenaWalls160.filter(w=>!hulls.has(w));
  const report={map,grand,preserved,staticAfter:keep.length,towers:[],samples:0};
  for(const [i,t] of towers.entries()){
    t.hp=0;t.alive=false;m.openTower255(t);
    assert(grid.current() && grid.point(t.x,t.z),t.id+' retained collision');
    for(let x=-5;x<=5;x+=.5)for(let z=-5;z<=5;z+=.5){
      assert.equal(grid.point(t.x+x,t.z+z),m.nav.walkClear24(t.x+x,t.z+z),t.id+' stale cell');
      report.samples++;
    }
    assert(!towers.slice(i+1).some(live=>grid.point(live.x,live.z)),t.id+' exposed another tower');
    report.towers.push(t.id);
  }
  assert.equal(keep.length,m.nav.arenaWalls160.length);
  assert(keep.every((w,i)=>w===m.nav.arenaWalls160[i]));
  suite.boards.push(report);
  console.log('PASS',map,grand?'grand':'base',report.towers.length,'towers',report.samples,'samples');
}
suite.passed=true;
if(process.argv[3])fs.writeFileSync(process.argv[3],JSON.stringify(suite,null,2)+'\n',{flag:'wx'});
