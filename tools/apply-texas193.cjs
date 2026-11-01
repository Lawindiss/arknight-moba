'use strict';
/* 把德克萨斯（texas2）并入 pr190-ci 基线：config / core / server / runtime 四处补丁，
 * 然后按内容哈希重命名 runtime 并同步 manifest 与 html。幂等（patch.js 内部有 marker）。 */
const fs = require('node:fs'), path = require('node:path'), crypto = require('node:crypto'), assert = require('node:assert/strict');
const ROOT = path.resolve(__dirname, '..');
const GAME = path.join(ROOT, 'game');
const T = path.join(ROOT, 'art-source', 'texas193');
const P = require(path.join(T, 'patch.js'));

const rd = f => fs.readFileSync(path.join(GAME, f), 'utf8');
const wr = (f, s) => fs.writeFileSync(path.join(GAME, f), s);
const sha = s => crypto.createHash('sha256').update(s).digest('hex');

let cfg = rd('lan-config.json');
let core = rd('lan-core.cjs');
let server = rd('lan-server.cjs');
const html0 = rd('moba_single.html');
const rtName0 = html0.match(/assets\/(runtime-05-[^"']+\.js)/)[1].replace('assets/', '');
let runtime = fs.readFileSync(path.join(GAME, 'assets', rtName0), 'utf8');

const before = { cfg: sha(cfg), core: sha(core), server: sha(server), rt: sha(runtime) };

cfg = P.patchConfig(cfg);
core = P.patchCore(core);
server = P.patchServer(server);
runtime = P.patchRuntime(runtime);

// 三处必须真的变化；重复执行时应保持幂等
const changed = { cfg: sha(cfg) !== before.cfg, core: sha(core) !== before.core, rt: sha(runtime) !== before.rt };
console.log('changed:', JSON.stringify(changed));

wr('lan-config.json', cfg);
wr('lan-core.cjs', core);
wr('lan-server.cjs', server);

// runtime：内容哈希重命名 + 清单/引用同步
const rtSha = sha(runtime);
const rtName = 'runtime-05-' + rtSha.slice(0, 20) + '.js';
fs.writeFileSync(path.join(GAME, 'assets', rtName), runtime);

const mp = path.join(GAME, 'assets-manifest.json');
const m = JSON.parse(fs.readFileSync(mp, 'utf8'));
delete m[rtName0];
m[rtName] = { mime: 'text/javascript', bytes: fs.statSync(path.join(GAME, 'assets', rtName)).size };
fs.writeFileSync(mp, JSON.stringify(m) + '\n');

const html = html0.split(rtName0).join(rtName);
wr('moba_single.html', html);
if (rtName !== rtName0) fs.unlinkSync(path.join(GAME, 'assets', rtName0));

// 校验：配置里 texas2 存在、core 与 runtime 均有 marker
const cfg2 = JSON.parse(cfg);
assert(cfg2.heroes.texas2, 'texas2 missing in config');
assert(core.includes('/* TEXAS193_LOGIC_BEGIN */'), 'core marker missing');
assert(runtime.includes('/* TEXAS193_CLIENT_BEGIN */'), 'runtime client marker missing');
assert(runtime.includes('/* TEXAS193_MODELS_BEGIN */'), 'runtime models marker missing');

console.log(JSON.stringify({
  runtime: rtName, bytes: runtime.length, sha: rtSha,
  texas: { previewOnly: cfg2.heroes.texas2.previewOnly, name: cfg2.heroes.texas2.name, heroes: Object.keys(cfg2.heroes).length }
}, null, 1));
