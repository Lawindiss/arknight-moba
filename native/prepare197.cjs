'use strict';
// Materialize the archived 1.9.7 native source into a fresh, disposable build
// directory. This command does not sign packages, change source, or delete data.
const fs=require('node:fs'),path=require('node:path'),crypto=require('node:crypto'),assert=require('node:assert/strict'),cp=require('node:child_process');
const root=__dirname,repo=path.resolve(root,'..');
const args=Object.fromEntries(process.argv.slice(2).map(a=>{assert(a.startsWith('--'),'Expected --name=value');const i=a.indexOf('=');return i<0?[a.slice(2),true]:[a.slice(2,i),a.slice(i+1)];}));
for(const key of Object.keys(args))assert(['out','game','pc-runtime-root','verify-only'].includes(key),'Unknown argument: '+key);
const read=p=>JSON.parse(fs.readFileSync(p,'utf8').replace(/^\uFEFF/,'')),sha=b=>crypto.createHash('sha256').update(b).digest('hex');
const snapshot=read(path.join(root,'game-snapshot197.json')),provenance=read(path.join(root,'source-provenance197.json'));
const game=path.resolve(args.game||path.join(repo,'game'));
for(const[rel,expected]of Object.entries(snapshot.files)){
 assert(rel.startsWith('game/')&&!rel.includes('..')&&!rel.includes('\\'),rel);
 const bytes=fs.readFileSync(path.join(game,rel.slice(5)));assert.equal(bytes.length,expected.bytes,rel+' size');assert.equal(sha(bytes),expected.sha256,rel+' hash');
}
for(const[rel,expected]of Object.entries(provenance.files))assert.equal(sha(fs.readFileSync(path.join(root,'release197',rel))),expected.templateSHA256||expected.originalSHA256,'Native source changed: '+rel);
assert.equal(read(path.join(game,'lan-config.json')).build,snapshot.build);
if(args['verify-only']){console.log(JSON.stringify({passed:true,gameFiles:Object.keys(snapshot.files).length,nativeFiles:Object.keys(provenance.files).length,mode:'exact released source verification'}));process.exit(0);}
assert.equal(process.platform,'win32','Native release scripts target Windows PowerShell 5.1');
const out=path.resolve(args.out||path.join(repo,'build/native197'));
assert(!fs.existsSync(out),'Fresh output required; existing files will never be deleted or overwritten');
assert(out!==repo&&out!==root&&out!==game,'Build output must be separate from sources');
const runtime=path.resolve(args['pc-runtime-root']||path.join(repo,'.local/pc-runtime'));
const safe=p=>{assert(!/[\r\n'"`$]/.test(p),'Paths containing quotes, newlines, dollar signs or backticks are unsupported');return p;};
const portable=p=>safe(p).replaceAll('\\','/');
const substitutions={__ARK_BUILD_STAGE_WIN__:safe(out),__ARK_BUILD_STAGE__:portable(out),__ARK_NODE_EXE__:portable(process.execPath),__ARK_RUNTIME_ROOT__:portable(runtime),__ARK_REPO_ROOT__:portable(repo)};
function copyTemplates(dir,rel=''){
 for(const entry of fs.readdirSync(dir,{withFileTypes:true})){
  const next=path.join(rel,entry.name),source=path.join(dir,entry.name),target=path.join(out,next);
  if(entry.isDirectory()){copyTemplates(source,next);continue;}
  assert(entry.isFile(),'Symlinks are not native source');fs.mkdirSync(path.dirname(target),{recursive:true});
  let bytes=fs.readFileSync(source);
  if(!/\.png$/i.test(entry.name)){
   let text=bytes.toString('utf8');for(const[token,value]of Object.entries(substitutions))text=text.replaceAll(token,value);
   assert(!/__ARK_[A-Z_]+__/.test(text),'Unresolved native template in '+next);bytes=Buffer.from(text);
  }
  fs.writeFileSync(target,bytes,{flag:'wx'});
 }
}
copyTemplates(path.join(root,'release197'));
for(const rel of Object.keys(snapshot.files)){
 const target=path.join(out,rel);fs.mkdirSync(path.dirname(target),{recursive:true});fs.copyFileSync(path.join(game,rel.slice(5)),target,fs.constants.COPYFILE_EXCL);
}
fs.mkdirSync(path.join(out,'verification'),{recursive:true});
fs.writeFileSync(path.join(out,'verification/final-ready197.json'),JSON.stringify({passed:true,status:'approved-for-build',version:snapshot.version,build:snapshot.build,runtime:snapshot.runtime,runtimeSHA256:snapshot.runtimeSHA256,basis:'Exact file-by-file match to the accepted 1.9.7 game snapshot. Native build path substitutions require new output verification; this does not claim new device testing.'},null,2)+'\n',{flag:'wx'});
for(const script of ['freeze-game197.cjs','android/freeze-source197.cjs'])cp.execFileSync(process.execPath,[path.join(out,script),'--capture'],{stdio:'inherit',windowsHide:true});
console.log(JSON.stringify({passed:true,stage:out,gameFiles:Object.keys(snapshot.files).length,pcRuntimeRoot:runtime,packagesBuilt:false,signingMaterialCopied:false}));
