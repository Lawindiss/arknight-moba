'use strict';
// 只读实验入口。按 EmbeddedMatch.Initialize 的顺序读取随包资源，游戏不引用本目录。
const fs = require('node:fs');
const path = require('node:path');
const assert = require('node:assert/strict');
const {createHash} = require('node:crypto');
const root = path.resolve(process.env.ASH_BALANCE_ROOT || path.join(__dirname, '../..'));
// 长局按提交固定资源，防止多人同时编辑时一组样本混入不同规则。短测默认读工作树。
const pinned = process.env.ASH_BALANCE_BASELINE === '1';
const read = file => pinned
  ? require('node:child_process').execFileSync('git',['show','9a6a7e3:'+file],{cwd:root,encoding:'utf8',maxBuffer:32*1024*1024,windowsHide:true})
  : fs.readFileSync(path.join(root, file), 'utf8');
const asset = name => read('unity/Assets/Resources/' + name);
const source = ['Match/Core.bytes','Match/Draft.bytes','Match/Studio.bytes','LocalMatch.js.txt'].map(asset);
// 当前工作树只读新路径。外部快照还可能使用改名前的 Skills 目录或早期扁平目录。
const battleDir = 'unity/Assets/Scripts/Battle/';
const legacySpring = battleDir + 'SpringRules125.cs';
let springFile = pinned ? legacySpring : battleDir + 'Skills/SpringRules.cs';
if (!pinned && process.env.ASH_BALANCE_ROOT && !fs.existsSync(path.join(root, springFile))) {
  const previous = battleDir + 'Skills/SpringRules125.cs';
  springFile = fs.existsSync(path.join(root, previous)) ? previous : legacySpring;
}
const spring = read(springFile).match(/Source=@"([\s\S]*?)"; } }/);
assert.ok(spring, '检查 EmbeddedMatch 的实际加载顺序及 ' + springFile);
source.push(spring[1].replaceAll('""','"'));
assert.equal(source[0] === read('game/lan-core.cjs'), true, '源文件与 Unity 内核不同，请先核对资源版本');
const raw = asset('Match/Config.bytes');
const digest = str => createHash('sha256').update(str).digest('hex').slice(0,12);
const digests = Object.fromEntries(['core','draft','studio','bridge','spring','config'].map((k,i)=>[k,digest([...source,raw][i])]));
const forest = 'sanctuary-forest-185', arena = 'summoners-rift-14-1';
const scrim = ['chen','gladiia','eyja','exusiai','saria','ulpian','texas2','logos','schwarz','haruka'];
const roles = ['top','jungle','mid','bot','support'];
const flip = heroes => heroes.slice(5).concat(heroes.slice(0,5));
const totalXp = p => p.xp + (p.level-1)*(280+50*(p.level-2));
function runtime(seed=42205,experiment=null) {
  // 局域内的随机源。与 tools/tests/unity-hex-long.cjs 使用相同的 LCG，不改 Node 全局对象。
  let state = seed >>> 0;
  const math = Object.create(Math);
  math.random = () => ((state = (Math.imul(state,1664525)+1013904223)>>>0)/4294967296);
  const scripts = source.slice();
  if(experiment) scripts[0] = experiment.transform(scripts[0]);
  const api = new Function('module','Math','labPolicy',scripts.join('\n;\n')+
    '\n;return {ashCatalog,ashBeginSolo87,ashBeginRoom,ashLocalTick,ashOrder,ashDisconnect,ashUnitySeatView,live:()=>({m:battle,grid:walkGrid,dt:tickSeconds}),core:module.exports};'
  )({exports:{}},math,experiment);
  const config = JSON.parse(raw);
  api.ashCatalog(config);
  function begin({map=forest,solo=false,heroes=scrim,bots=true,local=0,allHuman=false}={}) {
    state = seed >>> 0;
    const seats = heroes.map((hero,i)=>({id:i===local?'local':'seat'+i,hero,team:i<5?'A':'E',
      bot:!allHuman && (bots || i!==local),summons:['flash',i%5===1?'smite':'heal']}));
    const selected = seats[local];
    const opts = {map,grandSanctuary:true,team:selected.team,hero:selected.hero,scrim:heroes,seats};
    (solo?api.ashBeginSolo87:api.ashBeginRoom)(opts);
    const {m,grid,dt} = api.live();
    assert.equal(m.players.length,10);
    assert.equal(!!m.c.pcOffline256,solo);
    assert.ok(m.c.unitySkills256 && grid?.current(), '规则或寻路图未加载');
    if(map === forest) assert.equal(m.map.unityJungle,10);
    assert.deepEqual(m.players.map(p=>p.draftRole163),roles.concat(roles));
    return {m,grid,dt,step:()=>api.ashLocalTick(),api,local:m.players[local]};
  }
  return {begin,config};
}
module.exports = {runtime,digests,forest,arena,scrim,flip,roles,totalXp,read,springSource:spring[1]};
