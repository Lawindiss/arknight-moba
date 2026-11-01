'use strict';
const fs=require('fs'),path=require('path'),crypto=require('crypto'),assert=require('assert/strict');
const root=__dirname,game=path.resolve(root,'../game'),dst=root+'/app/src/main/assets/game',snapshot=root+'/verification/asset-snapshot.json';
assert.equal(path.resolve(root).toLowerCase(),path.resolve('__ARK_BUILD_STAGE__/android').toLowerCase());
require('child_process').execFileSync(process.execPath,[path.resolve(root,'../freeze-game197.cjs'),'--verify'],{stdio:'inherit'});
const hash=p=>crypto.createHash('sha256').update(fs.readFileSync(p)).digest('hex'),read=p=>JSON.parse(fs.readFileSync(p,'utf8').replace(/^\uFEFF/,''));
function list(dir,base=dir){return fs.readdirSync(dir,{withFileTypes:true}).flatMap(e=>e.isDirectory()?list(dir+'/'+e.name,base):[path.relative(base,dir+'/'+e.name).replaceAll('\\','/')]).sort();}
if(process.argv.includes('--verify-cache')){const s=read(snapshot);assert.equal(s.build,'ark-moba-release-197');assert.deepEqual(list(dst),Object.keys(s.files).sort());for(const[n,m]of Object.entries(s.files)){assert.equal(fs.statSync(dst+'/'+n).size,m.bytes,n);assert.equal(hash(dst+'/'+n),m.sha256,n);}console.log(JSON.stringify({passed:true,assets:s.assets,verifiedFiles:Object.keys(s.files).length}));process.exit(0);}
const frozen=read(path.resolve(root,'../verification/game-freeze197.json')),ready=read(path.resolve(root,'../verification/final-ready197.json'));
assert(frozen.passed&&frozen.build==='ark-moba-release-197'&&ready.passed&&ready.status==='approved-for-build'&&ready.build===frozen.build);assert.equal(frozen.dataObjects,46);
assert(!fs.existsSync(snapshot)&&!fs.existsSync(dst),'Fresh Android game asset stage required');
const all=read(game+'/assets-manifest.json'),manifest={};fs.mkdirSync(dst+'/assets',{recursive:true});
for(const[n,m]of Object.entries(all)){if(/\.exe$/i.test(n))continue;const entry=frozen.files['game/assets/'+n];assert(entry);assert.equal(hash(game+'/assets/'+n),entry.sha256);fs.copyFileSync(game+'/assets/'+n,dst+'/assets/'+n);assert.equal(hash(dst+'/assets/'+n),entry.sha256);manifest[n]=m;}
fs.copyFileSync(game+'/moba_single.html',dst+'/moba_single.html');fs.writeFileSync(dst+'/editor-map.js','window.ARK_EDITOR_MAP25=null;window.ARK_EDITOR_MAPS157={};\n');fs.writeFileSync(dst+'/assets-manifest.json',JSON.stringify(manifest));
assert.equal(hash(dst+'/assets/'+ready.runtime),ready.runtimeSHA256);assert.equal(hash(dst+'/moba_single.html'),frozen.files['game/moba_single.html'].sha256);
const files=Object.fromEntries(list(dst).map(n=>[n,{bytes:fs.statSync(dst+'/'+n).size,sha256:hash(dst+'/'+n)}]));
require('child_process').execFileSync(process.execPath,[path.resolve(root,'../freeze-game197.cjs'),'--verify'],{stdio:'inherit'});
fs.writeFileSync(snapshot,JSON.stringify({version:'1.9.7',build:frozen.build,createdAt:new Date().toISOString(),source:game,dataObjects:46,assets:Object.keys(manifest).length,files,htmlSHA256:hash(game+'/moba_single.html'),excludedWindowsExecutables:Object.keys(all).filter(n=>/\.exe$/i.test(n)),editorOfflineStub:true,coreSHA256:frozen.files['game/lan-core.cjs'].sha256,configSHA256:frozen.files['game/lan-config.json'].sha256},null,2));console.log(JSON.stringify({prepared:dst,assets:Object.keys(manifest).length,files:Object.keys(files).length}));
