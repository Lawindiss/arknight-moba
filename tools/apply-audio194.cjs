'use strict';
/* 安装 1.9.4 音效补丁：锏（jian194）+ 德克萨斯（texas194）。
 * 同时把两者的原始 PCM 资产按内容哈希放进 game/assets 并登记清单，
 * runtime 按内容哈希重命名并同步 html。幂等：补丁内部有 marker。 */
const fs = require('node:fs'), path = require('node:path'), crypto = require('node:crypto'), assert = require('node:assert/strict');
const ROOT = path.resolve(__dirname, '..');
const GAME = path.join(ROOT, 'game');
const U = require(path.join(ROOT, 'tools', 'jian186-patch-utils.cjs'));
const J = require(path.join(ROOT, 'art-source', 'jian194', 'audio.js'));
const T = require(path.join(ROOT, 'art-source', 'texas194', 'audio.js'));

const sha = b => crypto.createHash('sha256').update(b).digest('hex');
const html0 = fs.readFileSync(path.join(GAME, 'moba_single.html'), 'utf8');
const rtName0 = U.linkedRuntime(html0);
const rtPath0 = path.join(GAME, 'assets', rtName0);
let runtime = fs.readFileSync(rtPath0, 'utf8');

/* 1) 资产：原始 PCM 入库 */
const mp = path.join(GAME, 'assets-manifest.json');
const manifest = JSON.parse(fs.readFileSync(mp, 'utf8'));
let added = 0;
for (const mod of [J, T]) {
  for (const a of mod.assets()) {
    const dstName = path.basename(a.url);
    const dst = path.join(GAME, 'assets', dstName);
    const bytes = fs.readFileSync(a.source);
    assert.equal(bytes.length, a.bytes, 'asset bytes ' + a.key);
    assert.equal(sha(bytes), a.sha256, 'asset sha ' + a.key);
    if (!fs.existsSync(dst) || sha(fs.readFileSync(dst)) !== a.sha256) fs.writeFileSync(dst, bytes);
    const entry = { mime: a.mime, bytes: bytes.length };
    if (!manifest[dstName] || manifest[dstName].bytes !== bytes.length) { manifest[dstName] = entry; added++; }
  }
}
console.log('assets registered:', added, '| manifest entries:', Object.keys(manifest).length);

/* 2) runtime：两段音效补丁 */
const before = { jian: runtime.includes('JIAN_AUDIO194_BEGIN'), texas: runtime.includes('TEXAS_AUDIO194_BEGIN') };
runtime = J.patchRuntime(runtime);
runtime = T.patchRuntime(runtime);
assert(runtime.includes('JIAN_AUDIO194_BEGIN'), 'jian audio not installed');
assert(runtime.includes('TEXAS_AUDIO194_BEGIN'), 'texas audio not installed');

const rtSha = sha(runtime);
const rtName = 'runtime-05-' + rtSha.slice(0, 20) + '.js';
const rtPath = path.join(GAME, 'assets', rtName);
fs.writeFileSync(rtPath, runtime);
delete manifest[rtName0];
manifest[rtName] = { mime: 'text/javascript', bytes: fs.statSync(rtPath).size };
fs.writeFileSync(mp, JSON.stringify(manifest) + '\n');

const html = html0.split(rtName0).join(rtName);
fs.writeFileSync(path.join(GAME, 'moba_single.html'), html);
if (rtName !== rtName0) fs.unlinkSync(rtPath0);

console.log(JSON.stringify({ previouslyInstalled: before, runtime: rtName, bytes: runtime.length, sha256: rtSha }, null, 1));
