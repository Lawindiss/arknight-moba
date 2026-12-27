'use strict';
// UNITY-MIG-09-R1. PC-only bake, output to review staging. No Unity writes.
// node bake-actors-hd254.cjs --out=... [--root=...] [--spec=<verified six-actor spec>] [id ...]
const fs=require('node:fs'), path=require('node:path'), crypto=require('node:crypto'), vm=require('node:vm'), assert=require('node:assert/strict');
const sha=b=>crypto.createHash('sha256').update(b).digest('hex');
const file=path.join(__dirname,'bake-actors254.cjs'),bytes=fs.readFileSync(file);
assert.equal(sha(bytes),'d2c4bd061f9a6db371de556e8223c41e0e18ae43803e6245d11d95b30fc4dced');
const out=process.argv.find(a=>a.startsWith('--out='))?.slice(6);
assert(out && !path.resolve(out).startsWith(path.resolve(__dirname,'../unity')),'Pass a separate output directory');
const original=path.resolve(__dirname,'../unity/Assets/Resources/Actors');
// Keep the 400px original Spine camera and per-clip trim pass exactly as in the
// verified operator baker. Re-rasterize from that WebGL buffer at 256px, never
// from the existing 160px sheet. Reject changes to pivots, scale and timing.
const script=bytes.toString().replace('cell=160,N=24','cell=256,N=24')
  .replace('readUInt32BE(16),3840','readUInt32BE(16),6144')
  .replace('actor.names.length*160:1280','actor.names.length*256:2048')
  .replace("save('Actors','png',png)", "assert.deepEqual(JSON.parse(meta),JSON.parse(fs.readFileSync(path.join(original,actor.id+'.json'))),actor.id+' metadata changed');save('Actors','png',png)");
vm.compileFunction(script,['require','__dirname','original'],{filename:file})(require,__dirname,original);
