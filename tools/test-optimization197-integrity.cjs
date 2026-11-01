'use strict';
const fs=require('node:fs'),path=require('node:path'),crypto=require('node:crypto'),vm=require('node:vm'),assert=require('node:assert/strict');
const root=path.resolve(__dirname,'..'),read=p=>JSON.parse(fs.readFileSync(p,'utf8').replace(/^\uFEFF/,'')),sha=b=>crypto.createHash('sha256').update(b).digest('hex');
const p=read(path.join(root,'reports/optimization197/composition.json')),U=require('./jian186-patch-utils.cjs'),A=require('./add-theresis.cjs');
const src=n=>fs.readFileSync(path.join(p.source,n)),dst=n=>fs.readFileSync(path.join(p.target,n));
const html=dst('moba_single.html').toString(),runtime=U.linkedRuntime(html),s=dst('assets/'+runtime).toString(),oldName=U.linkedRuntime(src('moba_single.html').toString()),old=src('assets/'+oldName).toString();
assert.equal(sha(s),p.runtimeSHA256);assert.equal(runtime,p.runtime);new vm.Script(s);
const modules=['pc-load','render','dom','fx-budget','logos-idle'].map(n=>({name:n,mod:require('../art-source/optimization197/'+n+'.cjs')}));
let plain=s.replaceAll('ark-moba-release-197','ark-moba-release-196').replace("c.version='1.9.7';c.build='ark-moba-release-196'","c.version='1.9.6';c.build='ark-moba-release-196'");
for(const {mod}of [...modules].reverse())plain=mod.stripRuntime(plain);assert.equal(plain,old,'Exact baseline recovered from installed candidate');
for(const{name}of modules)assert.equal(sha(fs.readFileSync(path.join(root,'art-source/optimization197',name+'.cjs'))),p.modules[name]);
assert(src('lan-core.cjs').equals(dst('lan-core.cjs')),'Authority core byte-identical');
const ar=A.browserCoreRange(s),br=A.browserCoreRange(old);assert.equal(s.slice(ar.bodyStart,ar.bodyEnd),old.slice(br.bodyStart,br.bodyEnd),'CORE23 byte-identical');
const c=JSON.parse(dst('lan-config.json')),b=JSON.parse(src('lan-config.json'));assert.deepEqual({...c,version:b.version,build:b.build},b,'Only configuration identity changes');
assert.equal(c.version,'1.9.7');assert.equal(c.build,'ark-moba-release-197');assert.equal(Object.keys(c.heroes).length,34);assert(c.heroes.viviana.implemented);
assert(s.includes("c.version='1.9.7';c.build='ark-moba-release-197'"),'Browser match config identity updated');
const manifest=JSON.parse(dst('assets-manifest.json')),sourceManifest=JSON.parse(src('assets-manifest.json'));let assets=0,bytes=0;
for(const[n,v]of Object.entries(manifest)){
 const data=dst('assets/'+n);assert.equal(data.length,v.bytes,n);if([p.runtime,p.loader].includes(n))continue;assert.deepEqual(v,sourceManifest[n],n);assert(data.equals(src('assets/'+n)),n);assets++;bytes+=data.length;
}
const loader=dst('assets/'+p.loader).toString(),groups=JSON.parse(loader.match(/const groups=(\[[\s\S]*?\]),pending=new Map/)[1]);assert.equal(groups.reduce((n,g)=>n+g.objects.length,0),46);assert.equal(groups.at(-1).runtime,'assets/'+runtime);
for(const group of groups)for(const obj of group.objects){assert.equal(dst(obj.url).length,obj.bytes);JSON.parse(dst(obj.url));}
// Preserve prior behavior-test evidence by proving the executed engine and
// transport input spans are identical, even after the replay/UI release fix.
const priorName='runtime-05-97c0557e651b1343a791.js',prior=dst('assets/'+priorName).toString(),pr=A.browserCoreRange(prior);
assert.equal(s.slice(ar.bodyStart,ar.bodyEnd),prior.slice(pr.bodyStart,pr.bodyEnd));
const transport=x=>x.slice(U.uniqueIndex(x,'function lanDiff41('),U.uniqueIndex(x,'function lanSyncNet41('));assert.equal(transport(s),transport(prior));
for(const name of ['viviana-server.json','viviana-transport.json','compat-r1/summary.json','host-r2/report.json'])assert(read(path.join(root,'reports/optimization197',name)).passed,'Prior unchanged-engine tests '+name);
const report={passed:true,runtime,runtimeSHA256:p.runtimeSHA256,build:p.build,sourceRuntimeSHA256:p.sourceRuntimeSHA256,exactInstalledInverse:true,authorityCoreUnchanged:true,CORE23Unchanged:true,transportMergeUnchanged:true,configurationOnlyVersionBuild:true,preservedAssets:assets,preservedBytes:bytes,externalDataObjects:46,previousBehaviorTestsApplyToIdenticalEngineBytes:true,createdAt:new Date().toISOString()};
fs.writeFileSync(path.join(root,'reports/optimization197/integrity-final.json'),JSON.stringify(report,null,2));console.log(JSON.stringify(report));
