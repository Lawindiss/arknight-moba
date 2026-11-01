'use strict';
// Legacy presentation tests parse inline object literals. Reconstitute only
// those immutable JSON right-hand sides in a separate disposable checkout.
// No code (including all 197 fixes), gameplay core or config is rolled back.
const fs=require('node:fs'),path=require('node:path'),assert=require('node:assert/strict'),U=require('./jian186-patch-utils.cjs');
const root=path.resolve(__dirname,'..');
function cloneTree(source,target,link=false){fs.mkdirSync(target,{recursive:true});for(const e of fs.readdirSync(source,{withFileTypes:true})){assert(!e.isSymbolicLink());const a=path.join(source,e.name),b=path.join(target,e.name);if(e.isDirectory())cloneTree(a,b,link);else if(link)fs.linkSync(a,b);else fs.copyFileSync(a,b,fs.constants.COPYFILE_EXCL);}}
function prepare(){
 const target=fs.mkdtempSync(path.join(root,'.local/ci-presentation197-')),game=path.join(target,'game'),sourceGame=path.join(root,'game');
 for(const name of ['tools','art-source','heroes'])cloneTree(path.join(root,name),path.join(target,name));
 fs.mkdirSync(game);for(const e of fs.readdirSync(sourceGame,{withFileTypes:true}))if(e.isFile())fs.copyFileSync(path.join(sourceGame,e.name),path.join(game,e.name));
 cloneTree(path.join(sourceGame,'assets'),path.join(game,'assets'),true);
 const html=fs.readFileSync(path.join(game,'moba_single.html'),'utf8'),loaderName=html.match(/src="assets\/(bootstrap197-[a-f0-9]+\.js)"/)[1],loader=fs.readFileSync(path.join(game,'assets',loaderName),'utf8'),groups=JSON.parse(loader.match(/const groups=(\[[\s\S]*?\]),pending=new Map/)[1]),manifest=JSON.parse(fs.readFileSync(path.join(game,'assets-manifest.json'),'utf8'));
 let nextHtml=html;const runtimes=[];
 for(const group of groups){const file=path.join(game,group.runtime),input=fs.readFileSync(file,'utf8');let code=input;const replacements=[];
  for(const obj of group.objects){if(obj.name==='ASSETS_VIVIANA196')continue;const raw=fs.readFileSync(path.join(game,obj.url),'utf8'),needle='globalThis.__ARK_DATA1954.take('+JSON.stringify(obj.id)+')';assert.equal(Buffer.byteLength(raw),obj.bytes);assert(obj.url.includes(U.sha256(raw)));assert.equal(code.split(needle).length,2,'Single data expression '+obj.id);JSON.parse(raw);code=code.replace(needle,()=>raw);replacements.push({needle,raw});}
  let inverse=code;for(const r of replacements.reverse()){assert.equal(inverse.split(r.raw).length,2,'Unique restored literal');inverse=inverse.replace(r.raw,()=>r.needle);}assert.equal(inverse,input,'Restoration changes only exact JSON expressions');
  const old=path.basename(group.runtime),name=old.replace(/-[a-f0-9]+\.js$/, '-'+U.sha256(code).slice(0,20)+'.js');fs.writeFileSync(path.join(game,'assets',name),code,{flag:'wx'});manifest[name]={...manifest[old],bytes:Buffer.byteLength(code)};delete manifest[old];nextHtml=nextHtml.replaceAll(old,name);runtimes.push({old,name,sourceSHA256:U.sha256(input),fixtureSHA256:U.sha256(code),dataObjects:replacements.length});
 }
 const tag=nextHtml.match(new RegExp('<script[^>]+src="assets/'+loaderName.replaceAll('.','\\.')+'"[^>]*><\\/script>'))?.[0];assert(tag,'Original explicit loader tag');nextHtml=nextHtml.replace(tag,runtimes.map(r=>'<script src="assets/'+r.name+'"></script>').join('\n'));
 fs.writeFileSync(path.join(game,'moba_single.html'),nextHtml);fs.writeFileSync(path.join(game,'assets-manifest.json'),JSON.stringify(manifest)+'\n');
 for(const f of ['lan-core.cjs','lan-config.json','lan-server.cjs'])assert(fs.readFileSync(path.join(game,f)).equals(fs.readFileSync(path.join(sourceGame,f))));
 const proof={kind:'explicit-inline-data-presentation-fixture',target,runtimes,codeUnchangedExceptJSONExpressions:true,productionWrites:false};fs.writeFileSync(path.join(target,'fixture197.json'),JSON.stringify(proof,null,2)+'\n');return proof;
}
if(require.main===module){fs.mkdirSync(path.join(root,'.local'),{recursive:true});console.log(JSON.stringify(prepare()));}module.exports={prepare};
