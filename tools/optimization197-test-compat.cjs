'use strict';
// Test-only adapter for older exact-installer round trips. No file reads or
// Match/CORE23 execution inputs are intercepted: gameplay uses actual product.
const assert=require('node:assert/strict');
const file=require.resolve('./viviana196-test-compat.cjs'),T=require(file);
const modules=['pc-load','render','dom','fx-budget','logos-idle'].map(n=>require('../art-source/optimization197/'+n+'.cjs'));
function runtime(source,operation){
 if(!source.includes('/* RESOURCE_ON_DEMAND197 */'))return T.runtime(source,operation);
 let plain=source.replaceAll('ark-moba-release-197','ark-moba-release-196').replace("c.version='1.9.7';c.build='ark-moba-release-196'","c.version='1.9.6';c.build='ark-moba-release-196'");
 const normalized=plain;for(const m of [...modules].reverse())plain=m.stripRuntime(plain);
 let restored=plain;for(const m of modules)restored=m.patchRuntime(restored);assert.equal(restored,normalized,'Exact 197 source transforms required');
 let out=T.runtime(plain,operation);for(const m of modules)out=m.patchRuntime(out);
 out=out.replaceAll('ark-moba-release-196','ark-moba-release-197');
 if(source.includes("c.version='1.9.7';c.build='ark-moba-release-197'"))out=out.replace("c.version='1.9.6';c.build='ark-moba-release-197'","c.version='1.9.7';c.build='ark-moba-release-197'");
 return out;
}
require.cache[file].exports={...T,runtime,install(options){const restore=T.install(options),BPath=require.resolve('./bounty1953-test-compat.cjs'),B=require(BPath),PPath=require.resolve('../art-source/bounty1953/patch.js'),P=require(PPath);
 require.cache[BPath].exports={...B,runtime:(s,fn)=>runtime(s,x=>B.runtime(x,fn))};
 require.cache[PPath].exports={...P,patchRuntime:s=>runtime(s,P.patchRuntime)};
 return()=>{require.cache[BPath].exports=B;require.cache[PPath].exports=P;restore();};
}};
