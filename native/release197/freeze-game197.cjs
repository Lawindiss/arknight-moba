'use strict';
const fs=require('fs'),path=require('path'),crypto=require('crypto'),assert=require('assert/strict');
const root=__dirname,game=path.join(root,'game'),out=path.join(root,'verification/game-freeze197.json');
assert.equal(path.resolve(root).toLowerCase(),path.resolve('__ARK_BUILD_STAGE__').toLowerCase());
const hash=p=>crypto.createHash('sha256').update(fs.readFileSync(p)).digest('hex'),read=p=>JSON.parse(fs.readFileSync(p,'utf8').replace(/^\uFEFF/,''));
function snapshot(){
 const config=read(game+'/lan-config.json'),manifest=read(game+'/assets-manifest.json');
 assert.equal(config.build,'ark-moba-release-197');assert.equal(config.version,'1.9.7');assert(config.heroes.viviana?.implemented);
 const html=fs.readFileSync(game+'/moba_single.html','utf8');const loader=html.match(/src=["']assets\/(bootstrap197-[a-f0-9]+\.js)["']/)?.[1];assert(loader,'197 serial loader required');
 const code=fs.readFileSync(game+'/assets/'+loader,'utf8'),groupText=code.match(/const groups=(\[[\s\S]*?\]),pending=new Map\(\)/)?.[1];assert(groupText,'Serial data group proof required');const groups=JSON.parse(groupText);
 assert.equal(groups.reduce((n,g)=>n+g.objects.length,0),46,'All 46 split data objects, including Viviana, required');assert(groups.some(g=>g.objects.some(o=>o.name==='ASSETS_VIVIANA196')));
 const names=fs.readdirSync(game,{withFileTypes:true}).filter(e=>e.isFile()&&!/\.log$/i.test(e.name)).map(e=>'game/'+e.name);
 for(const[n,m]of Object.entries(manifest)){assert(!n.includes('/')&&!n.includes('\\')&&!n.includes('..'));assert.equal(fs.statSync(game+'/assets/'+n).size,m.bytes,'Manifest byte mismatch: '+n);names.push('game/assets/'+n);}
 const files=Object.fromEntries(names.sort().map(n=>[n,{bytes:fs.statSync(root+'/'+n).size,sha256:hash(root+'/'+n)}]));
 return{passed:true,version:'1.9.7',build:'ark-moba-release-197',source:game,loader,dataObjects:46,files};
}
const current=snapshot();
if(process.argv.includes('--capture')){
 assert(!fs.existsSync(out),'Frozen result cannot be overwritten');
 const ready=read(root+'/verification/final-ready197.json');assert(ready.passed&&ready.status==='approved-for-build'&&ready.build===current.build,'Final root approval proof is required before freezing');
 assert.equal(current.files['game/assets/'+ready.runtime]?.sha256,ready.runtimeSHA256);
 fs.mkdirSync(path.dirname(out),{recursive:true});fs.writeFileSync(out,JSON.stringify({...current,createdAt:new Date().toISOString()},null,2));
}else{const old=read(out);for(const k of Object.keys(current))assert.deepEqual(current[k],old[k],'Frozen game changed: '+k);}
console.log(JSON.stringify({passed:true,files:Object.keys(current.files).length,dataObjects:46,build:current.build}));
