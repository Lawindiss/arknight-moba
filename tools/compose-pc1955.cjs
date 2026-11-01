'use strict';
// Compose the verified data-separated game for PC; retain exact inverse proofs.
const fs=require('node:fs'),path=require('node:path'),crypto=require('node:crypto'),assert=require('node:assert/strict'),vm=require('node:vm');
const patch=require('../art-source/resource1955/client-patch.cjs');
const source='D:/CodexBuild/ark-moba-art1954/game',target='D:/CodexBuild/ark-moba-art1955/game',out='D:/CodexBuild/ark-moba-art1955/verification/composition1955.json';
const OLD='ark-moba-release-1953',NEW='ark-moba-release-1955',read=p=>JSON.parse(fs.readFileSync(p,'utf8').replace(/^\uFEFF/,'')),sha=b=>crypto.createHash('sha256').update(b).digest('hex'),hash=p=>sha(fs.readFileSync(p));
const src=n=>path.join(source,n),dst=n=>{const p=path.resolve(target,n);assert(p.startsWith(path.resolve(target)+path.sep));return p;};
function base(){const m=read(src('assets-manifest.json')),r=Object.keys(m).filter(n=>/^runtime-05-.*\.js$/.test(n)),l=Object.keys(m).filter(n=>/^android-bootstrap1954-.*\.js$/.test(n));assert.equal(r.length,1);assert.equal(l.length,1);return{m,r:r[0],l:l[0]};}
function verify(p){const b=base(),m=read(dst('assets-manifest.json'));assert.equal(p.source,source);assert.equal(p.target,target);assert.equal(hash(src('assets/'+b.r)),p.sourceRuntimeSHA256);assert.equal(hash(dst('assets/'+p.runtime)),p.runtimeSHA256);
 const normal=s=>s.replaceAll(NEW,OLD);let runtime=fs.readFileSync(dst('assets/'+p.runtime),'utf8');if(p.campRingCleanup)runtime=patch.stripRuntime(runtime);assert.equal(normal(runtime),fs.readFileSync(src('assets/'+b.r),'utf8'),'Exact inverse runtime');
 assert.equal(fs.readFileSync(dst('assets/'+p.loader),'utf8').replaceAll(p.runtime,b.r),fs.readFileSync(src('assets/'+b.l),'utf8'),'Exact inverse loader');
 assert.equal(normal(fs.readFileSync(dst('moba_single.html'),'utf8').replaceAll(p.runtime,b.r).replaceAll(p.loader,b.l)),fs.readFileSync(src('moba_single.html'),'utf8'),'Exact inverse HTML');
 for(const n of ['lan-server.cjs','lan-config.json'])assert.equal(normal(fs.readFileSync(dst(n),'utf8')),fs.readFileSync(src(n),'utf8'),'Metadata only '+n);
 for(const n of ['lan-core.cjs','editor-map.js','PRTS地图编辑器.html','地图工作室说明.txt'])assert.equal(hash(dst(n)),hash(src(n)),'Game file '+n);
 const normalized={...m};delete normalized[p.runtime];delete normalized[p.loader];normalized[b.r]=b.m[b.r];normalized[b.l]=b.m[b.l];assert.deepEqual(normalized,b.m,'Only runtime and loader entries changed');
 let preserved=0;for(const[n,v]of Object.entries(m)){assert.equal(fs.statSync(dst('assets/'+n)).size,v.bytes,n);if(n===p.runtime||n===p.loader)continue;assert.equal(hash(dst('assets/'+n)),hash(src('assets/'+n)),n);preserved++;}
 assert.equal(read(dst('lan-config.json')).build,NEW);assert.equal(hash(dst('moba_single.html')),p.htmlSHA256);assert.equal(hash(dst('assets/'+p.loader)),p.loaderSHA256);return{passed:true,inverseExact:true,metadataOnlyOutsideCampCleanup:true,gameplayCoreUnchanged:true,preservedAssets:preserved,assets:Object.keys(m).length};
}
function compose(){assert(!fs.existsSync(out),'Never overwrite composition evidence');assert(fs.existsSync(target));const b=base();assert.deepEqual(read(dst('assets-manifest.json')),b.m,'Fresh copied target required');
 const camp=process.argv.includes('--camp-ring-cleanup'),input=fs.readFileSync(src('assets/'+b.r),'utf8'),runtime=(camp?patch.patchRuntime(input):input).replaceAll(OLD,NEW);assert.notEqual(runtime,input);new vm.Script(runtime);
 const runtimeSHA256=sha(runtime),name='runtime-05-'+runtimeSHA256.slice(0,20)+'.js',loader=fs.readFileSync(src('assets/'+b.l),'utf8').replaceAll(b.r,name);assert.notEqual(loader,fs.readFileSync(src('assets/'+b.l),'utf8'));new vm.Script(loader);
 const loaderSHA256=sha(loader),loaderName='pc-bootstrap1955-'+loaderSHA256.slice(0,20)+'.js',html=fs.readFileSync(src('moba_single.html'),'utf8').replaceAll(b.r,name).replaceAll(b.l,loaderName).replaceAll(OLD,NEW),m={...b.m};delete m[b.r];delete m[b.l];m[name]={...b.m[b.r],bytes:Buffer.byteLength(runtime)};m[loaderName]={...b.m[b.l],bytes:Buffer.byteLength(loader)};
 for(const[n,v]of [['assets/'+name,runtime],['assets/'+loaderName,loader],['moba_single.html',html],['assets-manifest.json',JSON.stringify(m)+'\n'],...['lan-server.cjs','lan-config.json'].map(n=>[n,fs.readFileSync(src(n),'utf8').replaceAll(OLD,NEW)])])fs.writeFileSync(dst(n),v);
 for(const n of [b.r,b.l]){const p=dst('assets/'+n);assert.equal(hash(p),hash(src('assets/'+n)));fs.unlinkSync(p);}
 const report={passed:true,kind:'pc1955-resource-composition',createdAt:new Date().toISOString(),source,target,baseBuild:OLD,build:NEW,campRingCleanup:camp,sourceRuntime:b.r,sourceRuntimeSHA256:hash(src('assets/'+b.r)),runtime:name,runtimeSHA256,loader:loaderName,loaderSHA256,htmlSHA256:sha(html),toolSHA256:hash(__filename),patchAuthorSHA256:hash(path.join(__dirname,'../art-source/resource1955/client-patch.cjs'))};report.verify=verify(report);fs.mkdirSync(path.dirname(out),{recursive:true});fs.writeFileSync(out,JSON.stringify(report,null,2)+'\n',{flag:'wx'});return report;
}
if(require.main===module){const p=process.argv.includes('--verify')?read(out):compose();if(process.argv.includes('--verify'))p.verify=verify(p);console.log(JSON.stringify(p));}
module.exports={verify};
