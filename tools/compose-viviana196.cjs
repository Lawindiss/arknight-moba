'use strict';
// Derive a review candidate from the accepted PC1955 game. Never edit frozen inputs.
const fs=require('node:fs'),path=require('node:path'),assert=require('node:assert/strict'),vm=require('node:vm');
const U=require('./jian186-patch-utils.cjs'),A=require('./add-theresis.cjs'),R=require('./repository.cjs');
const root=path.resolve(__dirname,'..'),arg=k=>process.argv.find(a=>a.startsWith('--'+k+'='))?.slice(k.length+3);
const source=path.resolve(arg('source')||'D:/CodexBuild/ark-moba-art1955/game'),target=path.resolve(arg('game')||'D:/CodexBuild/ark-moba-art196/game');
const reportFile=path.resolve(arg('out')||path.join(root,'reports/viviana196/composition.json'));
const read=p=>JSON.parse(fs.readFileSync(p,'utf8').replace(/^\uFEFF/,'')),sha=v=>U.sha256(v),hash=p=>sha(fs.readFileSync(p));
const OLD='ark-moba-release-1955',NEW='ark-moba-release-196';
function authorSnapshot(){const folder=path.join(root,'art-source/viviana196'),files=[];function walk(p){for(const e of fs.readdirSync(p,{withFileTypes:true})){const f=path.join(p,e.name);if(e.isDirectory())walk(f);else if(e.isFile())files.push(f);}}walk(folder);files.push(path.join(root,'heroes/viviana.cjs'),__filename,path.join(__dirname,'jian186-patch-utils.cjs'));return Object.fromEntries(files.sort().map(f=>[path.relative(root,f).replaceAll('\\','/'),hash(f)]));}
function once(s,a,b){assert.equal(s.split(a).length,2,'Unique composition anchor: '+a.slice(0,100));return s.replace(a,b);}
function authorAssets(){
 const at=path.join(root,'art-source/viviana196/assets'),model=read(path.join(at,'model.json')),icons=read(path.join(at,'icons.json'));
 const out={...model,...icons};delete out.portraits;
 for(const name of ['fx','audio'])if(fs.existsSync(path.join(at,name+'.json')))out[name]=read(path.join(at,name+'.json'));
 // Keep source diagnostics in the author folder, not in the public game data.
 const clean=x=>Array.isArray(x)?x.map(clean):x&&typeof x==='object'?Object.fromEntries(Object.entries(x).filter(([k])=>!['source','sources','absoluteSource','absolutePath'].includes(k)).map(([k,v])=>[k,clean(v)])):x;
 return clean(out);
}
function prepare(){
 const authors=authorSnapshot();
 assert.notEqual(source.toLowerCase(),target.toLowerCase());assert.equal(path.basename(target),'game');
 assert.equal(path.dirname(target).toLowerCase(),'d:\\codexbuild\\ark-moba-art196');
 assert(!fs.existsSync(path.join(path.dirname(target),'freeze-game196.json')),'A frozen result cannot be reused as a candidate');
 const cfg=read(path.join(source,'lan-config.json'));assert.equal(cfg.build,OLD);assert(!cfg.heroes.viviana,'Accepted source must predate Viviana');
 const html=fs.readFileSync(path.join(source,'moba_single.html'),'utf8'),runtime=U.linkedRuntime(html),loaderMatch=html.match(/src=["']assets\/(pc-bootstrap1955-[a-f0-9]+\.js)["']/);assert(loaderMatch,'Accepted serial data loader required');
 const loader=loaderMatch[1],runtimeText=fs.readFileSync(path.join(source,'assets',runtime),'utf8'),loaderText=fs.readFileSync(path.join(source,'assets',loader),'utf8');
 assert.equal(sha(runtimeText),'b0d4506a3b2d5a4a75ca41a0565029258e3471834759c14e14992f0495370272');
 const heroes=require('../heroes/viviana.cjs'),corePatch=require('../art-source/viviana196/patch-core.cjs'),client=require('../art-source/viviana196/client-patch.js'),net=require('../art-source/viviana196/transport.cjs');
 const HERO=heroes.HERO,assets=authorAssets(),meta=client.normalizeAssets(assets);assert.equal(HERO.key,'viviana');assert.equal(HERO.implemented,true);
 const beforeCore=fs.readFileSync(path.join(source,'lan-core.cjs'),'utf8'),core=corePatch.patchCore(beforeCore);assert.equal(corePatch.stripCore(core),beforeCore);assert.equal(corePatch.patchCore(core),core);new vm.Script(core);
 const patchedCoreRuntime=corePatch.patchRuntime(runtimeText),runtimeWithClient=client.patchRuntime(patchedCoreRuntime,{hero:HERO,assets:meta,externalAssets:true});
 assert.equal(client.stripRuntime(runtimeWithClient),patchedCoreRuntime,'Client transformation must invert exactly');assert.equal(corePatch.stripRuntime(patchedCoreRuntime),runtimeText,'Core transformation must invert exactly');
 assert.equal(client.patchRuntime(runtimeWithClient,{hero:HERO,assets:meta,externalAssets:true}),runtimeWithClient,'Client transformation must be idempotent');
 const transported=net.patchRuntime(runtimeWithClient);assert.equal(net.stripRuntime(transported),runtimeWithClient);
 const text=transported.replaceAll(OLD,NEW),coreRange=A.browserCoreRange(text),browserCore=text.slice(coreRange.bodyStart,coreRange.bodyEnd),moduleText=corePatch.blockCore();
 // The accepted game already has a few engine-specific legacy adapters. Preserve
 // both baselines exactly; require the newly authored installer to be identical.
 assert(core.includes(moduleText)&&browserCore.includes(moduleText),'The new authoritative hero installer must be identical in both engines');
 const baseRange=A.browserCoreRange(runtimeText);assert(corePatch.stripCore(browserCore)===runtimeText.slice(baseRange.bodyStart,baseRange.bodyEnd),'Existing browser engine remains exact');new vm.Script(text);
 const file='runtime-05-'+sha(text).slice(0,20)+'.js',manifest=read(path.join(source,'assets-manifest.json')),assetWrites=new Map();
 const add=(name,data,mime)=>{assert(/^[A-Za-z0-9][A-Za-z0-9._-]*$/.test(name));assert(!name.includes('..'));const value=Buffer.isBuffer(data)?data:Buffer.from(data);if(assetWrites.has(name))assert(assetWrites.get(name).equals(value));assetWrites.set(name,value);manifest[name]={mime,bytes:value.length};};
 const mime={'.json':'application/json','.js':'text/javascript','.png':'image/png','.webp':'image/webp','.jpg':'image/jpeg','.atlas':'text/plain','.skel':'application/octet-stream','.wav':'audio/wav','.ogg':'audio/ogg','.mp3':'audio/mpeg'};
 const required=new Set();function urls(x){if(typeof x==='string'&&/^assets\/[A-Za-z0-9][A-Za-z0-9._-]*$/.test(x))required.add(x.slice(7));else if(x&&typeof x==='object')for(const v of Object.values(x))urls(v);}urls(meta);
 const resources=[];function collect(x){if(!x||typeof x!=='object')return;if(x.path&&x.sha256&&x.file){const ext=path.extname(x.file).toLowerCase(),name=x.sha256+ext;if(required.has(name)&&!assetWrites.has(name)){const p=path.resolve(root,x.path);assert(p.toLowerCase().startsWith(path.join(root,'art-source/viviana196/assets').toLowerCase()+path.sep),'Only authored Viviana resources are shipped');const data=fs.readFileSync(p);assert.equal(sha(data),x.sha256);if(x.bytes!==undefined)assert.equal(data.length,x.bytes);assert(mime[ext],'Unsupported authored resource '+ext);add(name,data,mime[ext]);resources.push({source:x.path,name,sha256:x.sha256,bytes:data.length});}}for(const v of Object.values(x))if(v&&typeof v==='object')collect(v);}
 collect(assets);
 for(const name of required)assert(manifest[name],'Required native resource was not collected: '+name);
 // The 45 accepted data objects remain byte-identical; the new hero gets one more data object.
 const dataText=JSON.stringify(meta),dataName='viviana196-assets-'+sha(dataText).slice(0,20)+'.json';add(dataName,dataText,mime['.json']);
 assert(text.includes('globalThis.__ARK_DATA1954.take("05:ASSETS_VIVIANA196")')||text.includes("globalThis.__ARK_DATA1954.take('05:ASSETS_VIVIANA196')"),'New native asset tables must be external JSON, not a large JavaScript literal');
 const match=loaderText.match(/const groups=(\[[\s\S]*?\]),pending=new Map\(\)/);assert(match,'Recognized serial JSON loader');const groups=JSON.parse(match[1]),last=groups.find(g=>g.slot==='05');assert.equal(last.runtime,'assets/'+runtime);last.objects.push({id:'05:ASSETS_VIVIANA196',name:'ASSETS_VIVIANA196',url:'assets/'+dataName,bytes:Buffer.byteLength(dataText)});last.runtime='assets/'+file;
 let newLoader=once(loaderText,match[1],JSON.stringify(groups));new vm.Script(newLoader);const loaderName='bootstrap196-'+sha(newLoader).slice(0,20)+'.js';
 delete manifest[runtime];delete manifest[loader];add(file,text,mime['.js']);add(loaderName,newLoader,mime['.js']);
 const newHtml=html.replaceAll(runtime,file).replaceAll(loader,loaderName).replaceAll(OLD,NEW);
 const config={...cfg,version:'1.9.6',build:NEW,heroes:{...cfg.heroes,viviana:HERO}};
 for(const[k,h]of Object.entries(cfg.heroes))assert.deepEqual(config.heroes[k],h,'Existing hero configuration preserved '+k);
 const rawServer=fs.readFileSync(path.join(source,'lan-server.cjs'),'utf8'),server=net.patchServer(rawServer).replaceAll(OLD,NEW);assert.equal(net.stripServer(server).replaceAll(NEW,OLD),rawServer);new vm.Script(server);
 assert.deepEqual(authorSnapshot(),authors,'Author source changed during candidate preparation');
 return{source,target,config,assets,resources,manifest,assetWrites,runtime:file,loader:loaderName,text,core,server,html:newHtml,baseRuntime:runtime,baseLoader:loader,dataName,dataObjects:groups.reduce((n,g)=>n+g.objects.length,0),inverseExact:true,authorHashes:authors};
}
function main(){
 const p=prepare();let previous=null;if(fs.existsSync(reportFile)){previous=read(reportFile);assert.equal(previous.target,target);assert.equal(previous.source,source);}
 assert.deepEqual(authorSnapshot(),p.authorHashes,'Author source changed before candidate write');
 if(!fs.existsSync(target)){fs.mkdirSync(path.dirname(target),{recursive:true});fs.cpSync(source,target,{recursive:true,errorOnExist:true,force:false});}else assert(previous||process.argv.includes('--fresh-copy'),'An existing candidate needs its own prior composition receipt');
 for(const[name,data]of p.assetWrites){const dest=path.join(target,'assets',name);if(fs.existsSync(dest))assert(fs.readFileSync(dest).equals(data),'Content-addressed asset changed '+name);else fs.writeFileSync(dest,data,{flag:'wx'});}
 for(const[name,value]of [['moba_single.html',p.html],['lan-core.cjs',p.core],['lan-server.cjs',p.server],['lan-config.json',JSON.stringify(p.config)+'\n'],['assets-manifest.json',JSON.stringify(p.manifest)+'\n']])fs.writeFileSync(path.join(target,name),value);
 // Remove only obsolete, hash-verified generated assets in this explicit candidate.
 const retired=[p.baseRuntime,p.baseLoader,...(previous?.generatedAssets||[])].filter(n=>!p.manifest[n]);
 for(const n of new Set(retired)){const dest=path.join(target,'assets',n);assert(path.dirname(dest)===path.join(target,'assets'));if(!fs.existsSync(dest))continue;const old=path.join(source,'assets',n),expected=fs.existsSync(old)?hash(old):previous.generatedHashes[n];assert.equal(hash(dest),expected,'Refusing removal of an altered candidate asset '+n);fs.unlinkSync(dest);}
 const m=R.inspectGame(target).manifest;assert.deepEqual(m,p.manifest);for(const n of ['editor-map.js','PRTS地图编辑器.html','地图工作室说明.txt'])assert.equal(hash(path.join(target,n)),hash(path.join(source,n)));
 const sourceManifest=read(path.join(source,'assets-manifest.json'));for(const[n,v]of Object.entries(sourceManifest)){if([p.baseRuntime,p.baseLoader].includes(n))continue;assert.deepEqual(m[n],v);assert.equal(hash(path.join(target,'assets',n)),hash(path.join(source,'assets',n)));}
 const generatedAssets=[...p.assetWrites.keys()],proof={kind:'viviana196-candidate-composition',passed:true,previewOnly:true,source,target,createdAt:new Date().toISOString(),build:NEW,version:'1.9.6',runtime:p.runtime,runtimeSHA256:sha(p.text),loader:p.loader,loaderSHA256:hash(path.join(target,'assets',p.loader)),coreSHA256:sha(p.core),configSHA256:hash(path.join(target,'lan-config.json')),htmlSHA256:sha(p.html),inverseExact:true,serverBrowserHeroModuleIdentical:true,existingEngineAdaptersPreserved:true,previousHeroesUnchanged:true,previousMapsUnchanged:true,acceptedDataObjectsPreserved:45,dataObjects:p.dataObjects,assets:Object.keys(m).length,resources:p.resources,generatedAssets,generatedHashes:Object.fromEntries(generatedAssets.map(n=>[n,hash(path.join(target,'assets',n))])),authorHashes:p.authorHashes,authorSourceStable:JSON.stringify(authorSnapshot())===JSON.stringify(p.authorHashes),toolSHA256:hash(__filename)};
 assert(proof.authorSourceStable,'Author source changed while the candidate was being written');
 fs.mkdirSync(path.dirname(reportFile),{recursive:true});fs.writeFileSync(reportFile,JSON.stringify(proof,null,2)+'\n');console.log(JSON.stringify({...proof,resources:undefined,generatedAssets:undefined,generatedHashes:undefined,authorHashes:undefined}));return proof;
}
if(require.main===module)main();module.exports={prepare,main,authorAssets};
