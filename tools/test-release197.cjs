'use strict';
const fs=require('node:fs'),path=require('node:path'),assert=require('node:assert/strict'),vm=require('node:vm'),U=require('./jian186-patch-utils.cjs'),R=require('./release197-source.cjs');
const root=path.resolve(__dirname,'..'),receipt=require('../docs/releases/1.9.7.json'),{game,html,runtime,source}=R.read();
for(const row of receipt.files){assert(!path.isAbsolute(row.path)&&row.path.startsWith('game/')&&!row.path.split('/').includes('..'));const bytes=fs.readFileSync(path.join(root,row.path));assert.equal(bytes.length,row.bytes,row.path);assert.equal(U.sha256(bytes),row.sha256,row.path);}
assert.equal(U.sha256(source),receipt.runtimeSHA256);new vm.Script(source);R.baseline196();
const config=JSON.parse(fs.readFileSync(path.join(game,'lan-config.json'),'utf8'));assert.equal(config.version,'1.9.7');assert.equal(config.build,receipt.build);assert.equal(Object.keys(config.heroes).length,34);assert(config.heroes.viviana.implemented);
const loaderName=html.match(/src="assets\/(bootstrap197-[a-f0-9]+\.js)"/)[1],loader=fs.readFileSync(path.join(game,'assets',loaderName),'utf8');new vm.Script(loader);
const groups=JSON.parse(loader.match(/const groups=(\[[\s\S]*?\]),pending=new Map/)[1]);assert.equal(groups.reduce((n,g)=>n+g.objects.length,0),46);assert.equal(groups.at(-1).runtime,'assets/'+runtime);
for(const g of groups)for(const obj of g.objects){const bytes=fs.readFileSync(path.join(game,obj.url));assert.equal(bytes.length,obj.bytes);JSON.parse(bytes);}
console.log(JSON.stringify({passed:true,deliveredFiles:receipt.files.length,installedRuntimeSHA256:U.sha256(source),externalDataObjects:46,exactOptimizationInverse:true,version:config.version}));
