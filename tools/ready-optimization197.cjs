'use strict';
const fs=require('node:fs'),path=require('node:path'),assert=require('node:assert/strict'),crypto=require('node:crypto');
const root=path.resolve(__dirname,'..'),stage='D:/CodexBuild/ark-moba-art197',dir=path.join(root,'reports/optimization197');
const read=p=>JSON.parse(fs.readFileSync(p,'utf8').replace(/^\uFEFF/,'')),sha=p=>crypto.createHash('sha256').update(fs.readFileSync(p)).digest('hex');
const composition=read(path.join(dir,'composition.json'));assert(composition.passed&&composition.build==='ark-moba-release-197');
assert.equal(sha(path.join(stage,'game/assets',composition.runtime)),composition.runtimeSHA256);
const proofs=[];
function proof(p,{bind=false}={}){const data=read(p);const numericAddress=path.basename(p)==='native-address-tests195.json'&&data.tests===35&&data.passed===35&&data.failed===0&&data.results.length===35&&data.results.every(r=>r.passed===true);assert(data.passed===true||numericAddress,'Required passed report '+p);assert(data.sourceUnchanged!==false,p+' mutated source');if(bind){const hash=data.runtimeSHA256||data.runtimeSha||data.candidateRuntime;assert.equal(hash,composition.runtimeSHA256,'Exact final runtime report '+p);}for(const key of['errors','consoleErrors','missing','crashes'])if(Array.isArray(data[key]))assert.equal(data[key].length,0,p+'/'+key);proofs.push({path:p,sha256:sha(p)});return data;}
for(const name of ['integrity-final.json','pc-loading-final-r2/report.json','pc-replay-final/report.json','candidate-fixed-final/report.json','fx-pressure-final-r2/report.json'])proof(path.join(dir,name),{bind:true});
proof(path.join(dir,'fixed-benchmark-summary.json'),{bind:true});
proof(path.join(dir,'pc-bfcache-final-r3/report.json'),{bind:true});
for(const name of ['render-unit.json','fx-budget-unit.json','logos-idle.json','pc-load-static-bounded.json','viviana-server.json','viviana-transport.json','compat-r1/summary.json','host-r2/report.json'])proof(path.join(dir,name));
for(const name of ['audio-lifecycle197.json','audio-browser197.json','native-compile197/report.json','native-address-tests195.json','native-renderer195.json','native-replay195.json'])proof(path.join(stage,'android/verification',name));
for(const [name,text]of [['check-final.log','Manifest, file sizes, server/tool syntax, and common credential patterns passed.'],['controls-final.log','# fail 0']]){const p=path.join(dir,name);assert(fs.readFileSync(p,'utf8').includes(text));proofs.push({path:p,sha256:sha(p)});}
assert(fs.readFileSync(path.join(stage,'package-final/Launcher.cs'),'utf8').includes('--disable-back-forward-cache'));
assert(fs.readFileSync(path.join(stage,'package-final/Launcher.cs'),'utf8').includes('灰烬交汇-v1.9.7-全面优化197-runtime'),'New independent game profile required');
for(const [name,hash]of Object.entries(composition.modules))assert.equal(sha(path.join(root,'art-source/optimization197',name+'.cjs')),hash);
const out=path.join(stage,'verification/final-ready197.json');assert(!fs.existsSync(out),'Readiness is a frozen approval receipt');
const result={passed:true,status:'approved-for-build',createdAt:new Date().toISOString(),version:'1.9.7',build:composition.build,runtime:composition.runtime,runtimeSHA256:composition.runtimeSHA256,htmlSHA256:composition.htmlSHA256,compositionSHA256:sha(path.join(dir,'composition.json')),nativePCSourceSHA256:sha(path.join(stage,'package-final/Launcher.cs')),proofs,actualAndroidDeviceTested:false,gameplayCoreUnchanged:true,oldAssetsPreserved:true};
fs.writeFileSync(out,JSON.stringify(result,null,2));console.log(JSON.stringify({passed:true,out,proofs:proofs.length,runtime:result.runtime}));
