'use strict';
// Consumes live, unmodified-factory QA traces. The source inventory is evidence
// for those traces, never a substitute for an actual phase or visual review.
const fs=require('node:fs'),path=require('node:path'),assert=require('node:assert/strict'),crypto=require('node:crypto');
const root=path.resolve(__dirname,'..'),arg=k=>process.argv.find(x=>x.startsWith('--'+k+'='))?.slice(k.length+3),file=path.resolve(arg('report')||path.join(root,'reports/release194-melee-final-mobile-01/report.json')),out=path.resolve(arg('out')||path.join(root,'reports/vfx194/melee-actual-factory-first-pass.json'));
const input=JSON.parse(fs.readFileSync(file,'utf8')),heroes=input.heroes.filter(h=>Array.isArray(h.factoryTrace));
const report={kind:'actual-melee-native-factory-signatures',sourceReport:file,sourceReportSHA256:crypto.createHash('sha256').update(fs.readFileSync(file)).digest('hex'),runtimeSHA256:input.runtimeSHA256,visualAcceptance:false,partial:!input.captureComplete,heroes:heroes.map(h=>({hero:h.hero,excludedDedicatedOwner:h.hero==='theresis'?{owner:'Theresis native baked flipbook renderer',reason:'Does not enter nNewSystem10; zero generic traces do not mean no effects'}:null,counts:h.factoryTrace.reduce((a,r)=>{const key=r.kind+(r.adoption?':adopted':':unadopted');a[key]=(a[key]||0)+1;return a;},{}),misses:h.factoryTrace.filter(r=>r.kind==='particle'&&!r.adoption),ordinaryMeshRetained:h.factoryTrace.filter(r=>r.kind==='ordinary-mesh'),authoredSupplementExcluded:h.factoryTrace.filter(r=>r.kind==='authored-supplement'),factory:h.factoryTrace}))};
assert(report.heroes.every(h=>h.misses.every(r=>r.effect&&r.name&&Array.isArray(r.transformChain))));
fs.mkdirSync(path.dirname(out),{recursive:true});fs.writeFileSync(out,JSON.stringify(report,null,2)+'\n');
console.log(JSON.stringify({out,partial:report.partial,heroes:report.heroes.map(h=>({hero:h.hero,counts:h.counts,misses:h.misses.length,missEffects:[...new Set(h.misses.map(r=>r.effect))]}))}));
