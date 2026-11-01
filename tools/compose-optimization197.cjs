'use strict';
const fs=require('node:fs'),path=require('node:path'),crypto=require('node:crypto'),assert=require('node:assert/strict'),vm=require('node:vm');
const root=path.resolve(__dirname,'..'),source='D:/CodexBuild/ark-moba-art196/game',target='D:/CodexBuild/ark-moba-art197/game';
const reportPath=path.join(root,'reports/optimization197/composition.json');
const sha=x=>crypto.createHash('sha256').update(x).digest('hex'),hash=p=>sha(fs.readFileSync(p));
const read=p=>JSON.parse(fs.readFileSync(p,'utf8').replace(/^\uFEFF/,''));
const OLD='ark-moba-release-196',NEW='ark-moba-release-197';
function compose(){
 const before=read(path.join(root,'reports/viviana196/composition.json'));
 assert(before.passed&&before.build===OLD);
 const html=fs.readFileSync(path.join(source,'moba_single.html'),'utf8'),m=read(path.join(source,'assets-manifest.json'));
 const runtime=html.match(/assets\/(runtime-05-[a-f0-9]+\.js)/)[1],loader=html.match(/src="assets\/(bootstrap196-[a-f0-9]+\.js)"/)[1];
 assert.equal(hash(path.join(source,'assets',runtime)),before.runtimeSHA256);
 assert.equal(hash(path.join(source,'lan-core.cjs')),before.coreSHA256);
 assert.equal(hash(path.join(source,'moba_single.html')),before.htmlSHA256);
 const original=fs.readFileSync(path.join(source,'assets',runtime),'utf8');
 const modules=['pc-load','render','dom','fx-budget','logos-idle'].map(name=>{const p=path.join(root,'art-source/optimization197',name+'.cjs');return{name,path:p,hash:hash(p),api:require(p)};});
 let text=original;for(const mod of modules){const prior=text;text=mod.api.patchRuntime(prior);assert.equal(mod.api.stripRuntime(text),prior,mod.name+' inverse');assert.equal(mod.api.patchRuntime(text),text,mod.name+' idempotency');}
 let restored=text;for(const mod of [...modules].reverse())restored=mod.api.stripRuntime(restored);assert.equal(restored,original);
 text=text.replaceAll(OLD,NEW).replace("c.version='1.9.6';c.build='"+NEW+"'","c.version='1.9.7';c.build='"+NEW+"'");new vm.Script(text);
 const runtimeSHA256=sha(text),newRuntime='runtime-05-'+runtimeSHA256.slice(0,20)+'.js';
 const loaderText=fs.readFileSync(path.join(source,'assets',loader),'utf8').replaceAll(runtime,newRuntime);new vm.Script(loaderText);
 const newLoader='bootstrap197-'+sha(loaderText).slice(0,20)+'.js';
 const groups=JSON.parse(loaderText.match(/const groups=(\[[\s\S]*?\]),pending=new Map/)[1]);
 assert.equal(groups.reduce((n,g)=>n+g.objects.length,0),46);
 const config=read(path.join(source,'lan-config.json'));assert(config.heroes.viviana);assert.equal(Object.keys(config.heroes).length,34);
 const nextConfig={...config,version:'1.9.7',build:NEW};
 const manifest={...m};delete manifest[runtime];delete manifest[loader];manifest[newRuntime]={...m[runtime],bytes:Buffer.byteLength(text)};manifest[newLoader]={...m[loader],bytes:Buffer.byteLength(loaderText)};
 fs.mkdirSync(path.join(target,'assets'),{recursive:true});
 let preserved=0;for(const[name,entry]of Object.entries(manifest)){
  if([newRuntime,newLoader].includes(name))continue;assert.equal(path.basename(name),name);
  const src=path.join(source,'assets',name),dest=path.join(target,'assets',name);assert.equal(fs.statSync(src).size,entry.bytes);
  if(fs.existsSync(dest))assert.equal(hash(dest),hash(src),'Existing immutable asset '+name);else fs.copyFileSync(src,dest,fs.constants.COPYFILE_EXCL);
  preserved++;
 }
 for(const entry of fs.readdirSync(source,{withFileTypes:true}).filter(e=>e.isFile())){
  if(['moba_single.html','assets-manifest.json','lan-config.json','lan-server.cjs'].includes(entry.name))continue;
  const a=path.join(source,entry.name),b=path.join(target,entry.name);if(fs.existsSync(b))assert.equal(hash(a),hash(b),entry.name);else fs.copyFileSync(a,b,fs.constants.COPYFILE_EXCL);
 }
 const write=(name,bytes)=>fs.writeFileSync(path.join(target,name),bytes);
 write('assets/'+newRuntime,text);write('assets/'+newLoader,loaderText);
 write('moba_single.html',html.replaceAll(runtime,newRuntime).replaceAll(loader,newLoader).replaceAll(OLD,NEW));
 write('lan-config.json',JSON.stringify(nextConfig)+'\n');
 const oldServer=fs.readFileSync(path.join(source,'lan-server.cjs'),'utf8');write('lan-server.cjs',oldServer.replaceAll(OLD,NEW));
 write('assets-manifest.json',JSON.stringify(manifest)+'\n');
 for(const[name,entry]of Object.entries(manifest))assert.equal(fs.statSync(path.join(target,'assets',name)).size,entry.bytes,name);
 assert.deepEqual(read(path.join(target,'lan-config.json')).heroes,config.heroes);
 assert.equal(hash(path.join(target,'lan-core.cjs')),before.coreSHA256);
 assert.equal(fs.readFileSync(path.join(target,'lan-server.cjs'),'utf8').replaceAll(NEW,OLD),oldServer);
 const proof={passed:true,createdAt:new Date().toISOString(),source,target,build:NEW,version:'1.9.7',runtime:newRuntime,runtimeSHA256,loader:newLoader,loaderSHA256:sha(loaderText),sourceRuntimeSHA256:before.runtimeSHA256,htmlSHA256:hash(path.join(target,'moba_single.html')),coreSHA256:hash(path.join(target,'lan-core.cjs')),configSHA256:hash(path.join(target,'lan-config.json')),manifestSHA256:hash(path.join(target,'assets-manifest.json')),assets:Object.keys(manifest).length,preservedAssets:preserved,externalDataObjects:46,heroes:34,gameplayCoreUnchanged:true,heroConfigUnchanged:true,existingAssetsUnchanged:true,inverseExact:true,modules:Object.fromEntries(modules.map(mod=>[mod.name,mod.hash])),toolSHA256:hash(__filename)};
 for(const mod of modules)assert.equal(hash(mod.path),mod.hash,'Author changed during composition');
 fs.mkdirSync(path.dirname(reportPath),{recursive:true});fs.writeFileSync(reportPath,JSON.stringify(proof,null,2)+'\n');return proof;
}
if(require.main===module)console.log(JSON.stringify(compose()));module.exports={compose};
