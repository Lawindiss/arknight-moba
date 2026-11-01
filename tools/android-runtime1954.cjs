'use strict';
// Android-only derived build: pure, once-initialized data leaves the JS compiler.
// The source directory is read-only. Restoring every extracted RHS must recover
// the original runtime byte-for-byte; no gameplay/module code is transformed.
const fs=require('node:fs'),path=require('node:path'),crypto=require('node:crypto'),vm=require('node:vm'),assert=require('node:assert/strict');
const VERSION=1954,THRESHOLD=50000,GLOBAL='__ARK_DATA1954';
const sha=x=>crypto.createHash('sha256').update(x).digest('hex');
const fileInfo=p=>{const b=fs.readFileSync(p);return{bytes:b.length,sha256:sha(b)};};
function safeInside(root,relative){const p=path.resolve(root,relative);assert(p.startsWith(path.resolve(root)+path.sep),'Path leaves target directory: '+relative);return p;}
function parser(){
 const key='internal/deps/acorn/acorn/dist/acorn',text=process.binding('natives')[key];
 assert(text,'This Node build must provide its bundled Acorn parser');
 const m={exports:{}};new vm.Script(text,{filename:key}).runInNewContext({module:m,exports:m.exports});
 return{acorn:m.exports,metadata:{source:key,version:m.exports.version,sha256:sha(text),node:process.version}};
}
function jsonEnd(s,start){
 let depth=0,quote=false;
 for(let i=start;i<s.length;i++){
  const c=s[i];if(quote){if(c==='\\'){i++;continue;}if(c==='"')quote=false;continue;}
  if(c==='"'){quote=true;continue;}if(c==='{'||c==='[')depth++;
  if(c==='}'||c===']'){depth--;if(depth===0)return i+1;if(depth<0)return -1;}
 }
 return -1;
}
// Canonical value digest includes -0 and object key order. Source JSON is never
// serialized back into asset files, so textual number/string forms stay exact.
function structureHash(value){
 const h=crypto.createHash('sha256');let nodes=0;
 function visit(v){nodes++;if(v===null){h.update('null;');return;}
  if(typeof v==='string'){h.update('s'+Buffer.byteLength(v)+':'+v+';');return;}
  if(typeof v==='number'){assert(Number.isFinite(v),'Non-finite JSON numeric value');h.update('n'+(Object.is(v,-0)?'-0':String(v))+';');return;}
  if(typeof v==='boolean'){h.update(v?'true;':'false;');return;}
  assert(v&&typeof v==='object');
  if(Array.isArray(v)){h.update('['+v.length+':');for(const x of v)visit(x);h.update(']');return;}
  const keys=Object.keys(v);assert(!keys.includes('__proto__'),'JSON __proto__ changes literal semantics');
  h.update('{'+keys.length+':');for(const k of keys){visit(k);visit(v[k]);}h.update('}');
 }
 visit(value);return{sha256:h.digest('hex'),nodes};
}
function extract(source,slot){
 // Candidates are only a fast prefilter. Acorn below verifies each declaration
 // is real code at the allowed once-executed lexical level, never in a loop,
 // conditional, nested function, comment, string, class, or arbitrary call.
 const candidates=[],re=/\b(?:const|let|var)\s+([A-Z][A-Za-z0-9_]*)\s*=\s*(?=[{\[])/g;
 let m;while((m=re.exec(source))){const start=re.lastIndex,end=jsonEnd(source,start);if(end<0||end-start<THRESHOLD)continue;
  const raw=source.slice(start,end);let value;try{value=JSON.parse(raw);}catch{continue;}
  const structure=structureHash(value);candidates.push({name:m[1],start,end,raw,structure});re.lastIndex=end;
 }
 const parts=[];let cursor=0;for(const c of candidates){parts.push(source.slice(cursor,c.start),'null'+c.raw.slice(4).replace(/[^\r\n]/g,' '));cursor=c.end;}parts.push(source.slice(cursor));
 const masked=parts.join(''),{acorn,metadata}=parser(),ast=acorn.parse(masked,{ecmaVersion:'latest',sourceType:'script'});
 const byStart=new Map(candidates.map(c=>[c.start,c])),approved=[];
 function references(node,name){if(!node||typeof node!=='object')return false;if(node.type==='Identifier'&&node.name===name)return true;return Object.values(node).some(v=>Array.isArray(v)?v.some(x=>references(x,name)):references(v,name));}
 function declarations(body,scope){for(const statement of body){
  if(statement.type==='VariableDeclaration')for(const d of statement.declarations){const c=byStart.get(d.init?.start);if(!c||d.id.type!=='Identifier'||d.id.name!==c.name||d.init.type!=='Literal'||d.init.value!==null)continue;approved.push({...c,scope,declarationKind:statement.kind,id:slot+':'+c.name+':'+c.start});}
  const call=statement.type==='ExpressionStatement'&&statement.expression;if(!call||call.type!=='CallExpression'||call.arguments.length!==0)continue;
  const fn=call.callee;
  if(!['FunctionExpression','ArrowFunctionExpression'].includes(fn.type)||fn.async||fn.generator||fn.params.length!==0||fn.body.type!=='BlockStatement'||fn.id&&references(fn.body,fn.id.name))continue;
  declarations(fn.body.body,scope+'/immediate-function@'+fn.start);
 }}
 declarations(ast.body,'program');
 approved.sort((a,b)=>a.start-b.start);assert(approved.length>0,'No eligible boot data in runtime '+slot);
 const out=[];cursor=0;for(const c of approved){assert(c.start>=cursor,'Overlapping literals');c.replacement='globalThis.'+GLOBAL+'.take('+JSON.stringify(c.id)+')';out.push(source.slice(cursor,c.start),c.replacement);cursor=c.end;}out.push(source.slice(cursor));
 const output=out.join('');new vm.Script(output,{filename:'runtime-'+slot+'-derived.js'});
 let restored=output;for(const c of approved){const a=restored.indexOf(c.replacement);assert(a>=0&&a===restored.lastIndexOf(c.replacement),'Replacement must occur once');restored=restored.slice(0,a)+c.raw+restored.slice(a+c.replacement.length);}
 assert.equal(restored,source,'Extraction inverse must be exact');
 return{output,objects:approved,parser:metadata,skipped:candidates.filter(c=>!approved.some(a=>a.start===c.start)).map(c=>({name:c.name,start:c.start,chars:c.end-c.start,reason:'not a direct once-initialized boot declaration'}))};
}
function loaderSource(groups){return `'use strict';
/* ANDROID_DATA1954: serial JSON loading, exact original script order. */
(async function(){
 const groups=${JSON.stringify(groups)},pending=new Map(),total=groups.reduce((n,g)=>n+g.objects.length,0);
 const status={version:1954,phase:'document',loaded:0,total,consumed:0,bytes:0,pending:0,error:null,startedAt:performance.now()};
 window.__ANDROID_DATA1954={status:()=>({...status,pending:pending.size,elapsedMs:Math.round(performance.now()-status.startedAt)})};
 function phase(text){status.phase=text;console.info('[ARK_BOOT177] '+text);}
 function progress(){try{window.__LOAD_UI?.set(Math.round(status.loaded/total*2),'准备游戏资源 '+status.loaded+' / '+total);}catch{}}
 globalThis.${GLOBAL}={take(id){if(!pending.has(id))throw Error('Boot data not available: '+id);const value=pending.get(id);pending.delete(id);status.consumed++;return value;}};
 async function data(row){const response=await fetch(row.url);if(!response.ok)throw Error('Boot data fetch '+response.status+' '+row.id);let text=await response.text();const value=JSON.parse(text);text=null;pending.set(row.id,value);status.loaded++;status.bytes+=row.bytes;progress();phase('data '+status.loaded+'/'+total+' '+row.name);await new Promise(resolve=>setTimeout(resolve,0));}
 function script(url){return new Promise((resolve,reject)=>{const el=document.createElement('script');el.async=false;el.src=url;let failure=null;const absolute=new URL(url,location.href).href;const failed=e=>{if(e.filename===absolute)failure=e.error||Error(e.message||'Runtime execution failed');};window.addEventListener('error',failed);el.onerror=()=>{window.removeEventListener('error',failed);reject(Error('Runtime load failed: '+url));};el.onload=()=>{window.removeEventListener('error',failed);if(failure)reject(failure);else resolve();};document.body.appendChild(el);});}
 try{phase('document ready; libraries ready; data preparing');for(const group of groups){for(const row of group.objects)await data(row);phase('runtime '+group.slot+' preparing');await script(group.runtime);if(pending.size)throw Error('Unconsumed boot data after runtime '+group.slot);phase('runtime '+group.slot+' entered');}delete globalThis.${GLOBAL};status.complete=true;phase('runtime started; awaiting menu');}
 catch(error){pending.clear();delete globalThis.${GLOBAL};status.error=String(error?.message||error);status.complete=false;phase('data bootstrap failed: '+status.error);const el=document.getElementById('err');if(el)el.textContent='游戏资源载入失败，请重新打开游戏。\\n'+status.error;console.error('[ARK_BOOT177] '+status.error);}
})();
`;}
function linked(html){const list=[...html.matchAll(/<script\b[^>]*\bsrc=["'](assets\/(runtime-0[45]-[a-f0-9]+\.js))["'][^>]*>\s*<\/script>/g)];assert.equal(list.length,2,'Expected exactly runtime 04 and 05 script tags');assert(list[0][2].startsWith('runtime-04-')&&list[1][2].startsWith('runtime-05-'),'Script order changed');return list;}
function args(argv){const out={};for(let i=0;i<argv.length;i++){assert(['--src','--dst','--report','--verify'].includes(argv[i]),'Unknown argument '+argv[i]);if(argv[i]==='--verify')out.verify=true;else{assert(argv[i+1]&&!argv[i+1].startsWith('--'),'Missing argument '+argv[i]);out[argv[i].slice(2)]=argv[++i];}}assert(out.src&&out.dst&&out.report,'Explicit --src, --dst and --report are required');return out;}
function paths(options){const source=fs.realpathSync(path.resolve(options.src)),destination=fs.realpathSync(path.resolve(options.dst)),report=path.resolve(options.report);assert.notEqual(source.toLowerCase(),destination.toLowerCase(),'In-place transformation is forbidden');assert(!destination.toLowerCase().startsWith(source.toLowerCase()+path.sep),'Destination cannot be within source');assert(!source.toLowerCase().startsWith(destination.toLowerCase()+path.sep),'Destination cannot contain source');assert(!report.toLowerCase().startsWith(source.toLowerCase()+path.sep),'Report cannot modify source');return{source,destination,report};}
function write(root,name,data){const p=safeInside(root,name);fs.mkdirSync(path.dirname(p),{recursive:true});fs.writeFileSync(p,data);return fileInfo(p);}
function transform(options){
 const {source,destination,report}=paths(options),html=fs.readFileSync(path.join(source,'moba_single.html'),'utf8'),entries=linked(html),manifest=JSON.parse(fs.readFileSync(path.join(source,'assets-manifest.json'),'utf8'));
 const previous=fs.existsSync(report)?JSON.parse(fs.readFileSync(report,'utf8')):null;
 if(previous){assert.equal(previous.source,source);assert.equal(previous.destination,destination);assert.equal(previous.kind,'android-pure-data-extraction');}
 const sourceManifestSHA256=fileInfo(path.join(source,'assets-manifest.json')).sha256,sourceHTMLSHA256=sha(html),runtimes=[],groups=[];
 for(const entry of entries){const filename=entry[2],slot=filename.slice(8,10),raw=fs.readFileSync(path.join(source,'assets',filename),'utf8'),result=extract(raw,slot),outputSHA256=sha(result.output),output='runtime-'+slot+'-'+outputSHA256.slice(0,20)+'.js';
  const objects=result.objects.map(c=>{const dataSHA256=sha(c.raw),data='android-data1954-'+dataSHA256+'.json',info=write(destination,'assets/'+data,c.raw);assert.equal(info.sha256,dataSHA256);manifest[data]={mime:'application/json',bytes:info.bytes};return{id:c.id,name:c.name,start:c.start,end:c.end,scope:c.scope,declarationKind:c.declarationKind,replacement:c.replacement,data,dataSHA256,bytes:info.bytes,structureSHA256:c.structure.sha256,nodes:c.structure.nodes};});
  const info=write(destination,'assets/'+output,result.output);manifest[output]={mime:'text/javascript',bytes:info.bytes};delete manifest[filename];
  runtimes.push({slot,source:filename,sourceSHA256:sha(raw),sourceBytes:Buffer.byteLength(raw),output,outputSHA256,outputBytes:info.bytes,objects,parser:result.parser,skipped:result.skipped,inverseExact:true});
  groups.push({slot,runtime:'assets/'+output,objects:objects.map(o=>({id:o.id,name:o.name,url:'assets/'+o.data,bytes:o.bytes}))});
 }
 const loaderText=loaderSource(groups),loaderSHA256=sha(loaderText),loaderFile='android-bootstrap1954-'+loaderSHA256.slice(0,20)+'.js',loaderInfo=write(destination,'assets/'+loaderFile,loaderText);new vm.Script(loaderText);manifest[loaderFile]={mime:'text/javascript',bytes:loaderInfo.bytes};
 const tag='<script src="assets/'+loaderFile+'" data-runtime-04="assets/'+runtimes[0].output+'" data-runtime-05="assets/'+runtimes[1].output+'"></script>';
 let outputHTML=html.replace(entries[0][0],tag).replace(entries[1][0],'<!-- Android1954 runtime 05 is loaded serially by the data bootstrap. -->');
 write(destination,'moba_single.html',outputHTML);write(destination,'assets-manifest.json',JSON.stringify(manifest)+'\n');
 // Only obsolete runtime copies in this explicit derived target are removed.
 for(const r of runtimes){const p=safeInside(destination,'assets/'+r.source);if(fs.existsSync(p)){assert.equal(fileInfo(p).sha256,r.sourceSHA256,'Refusing to remove a changed target runtime');fs.unlinkSync(p);}}
 if(previous){const oldFiles=[...previous.runtimes.map(r=>[r.output,r.outputSHA256]),[previous.loader.file,previous.loader.sha256],...previous.runtimes.flatMap(r=>r.objects.map(o=>[o.data,o.dataSHA256]))];for(const [name,hash]of oldFiles){if(manifest[name])continue;const p=safeInside(destination,'assets/'+name);if(fs.existsSync(p)){assert.equal(fileInfo(p).sha256,hash,'Refusing to remove changed generated output');fs.unlinkSync(p);}}}
 const gameConfig=JSON.parse(fs.readFileSync(path.join(source,'lan-config.json'),'utf8'));
 const proof={schemaVersion:1,version:VERSION,kind:'android-pure-data-extraction',createdAt:new Date().toISOString(),passed:true,source,destination,gameVersion:gameConfig.version,gameBuild:gameConfig.build,sourceHTMLSHA256,htmlSHA256:sha(outputHTML),sourceManifestSHA256,manifestSHA256:fileInfo(path.join(destination,'assets-manifest.json')).sha256,runtime:runtimes[1].output,runtimeSHA256:runtimes[1].outputSHA256,sourceRuntimeSHA256:runtimes[1].sourceSHA256,runtimes,loader:{file:loaderFile,...loaderInfo},dataFiles:[...new Set(runtimes.flatMap(r=>r.objects.map(o=>o.data)))],scope:{gameplayChanged:false,assetsReduced:false,sourceChanged:false,oldMapsPreserved:true,loading:'serial JSON.parse, then original runtime 04/05 order',browserSemantics:'No window-load dependency; original runtime has a readyState-aware ui21Boot and interval-backed notice watcher.'}};
 proof.verify=verifyProof(proof);fs.mkdirSync(path.dirname(report),{recursive:true});fs.writeFileSync(report,JSON.stringify(proof,null,2)+'\n');return proof;
}
function verifyProof(p){
 assert(p.passed&&p.version===VERSION);assert.equal(fileInfo(path.join(p.source,'moba_single.html')).sha256,p.sourceHTMLSHA256);assert.equal(fileInfo(path.join(p.source,'assets-manifest.json')).sha256,p.sourceManifestSHA256);assert.equal(fileInfo(path.join(p.destination,'moba_single.html')).sha256,p.htmlSHA256);assert.equal(fileInfo(path.join(p.destination,'assets-manifest.json')).sha256,p.manifestSHA256);
 const sourceManifest=JSON.parse(fs.readFileSync(path.join(p.source,'assets-manifest.json'),'utf8')),manifest=JSON.parse(fs.readFileSync(path.join(p.destination,'assets-manifest.json'),'utf8')),replaced=new Set(p.runtimes.map(r=>r.source));let preservedAssets=0,preservedBytes=0,objects=0;
 for(const r of p.runtimes){assert.equal(fileInfo(path.join(p.source,'assets',r.source)).sha256,r.sourceSHA256);let restored=fs.readFileSync(path.join(p.destination,'assets',r.output),'utf8');assert.equal(sha(restored),r.outputSHA256);assert.equal(Buffer.byteLength(restored),r.outputBytes);new vm.Script(restored);
  for(const o of r.objects){const raw=fs.readFileSync(path.join(p.destination,'assets',o.data),'utf8');assert.equal(sha(raw),o.dataSHA256);assert.equal(Buffer.byteLength(raw),o.bytes);assert.equal(structureHash(JSON.parse(raw)).sha256,o.structureSHA256);const at=restored.indexOf(o.replacement);assert(at>=0&&at===restored.lastIndexOf(o.replacement));restored=restored.slice(0,at)+raw+restored.slice(at+o.replacement.length);objects++;}
  assert.equal(sha(restored),r.sourceSHA256,'Restored runtime differs from original');assert.equal(Buffer.byteLength(restored),r.sourceBytes);assert(!manifest[r.source]);
 }
 assert.deepEqual(fileInfo(path.join(p.destination,'assets',p.loader.file)),{bytes:p.loader.bytes,sha256:p.loader.sha256});
 for(const [name,item]of Object.entries(sourceManifest)){if(replaced.has(name))continue;assert.deepEqual(manifest[name],item,'Non-runtime manifest entry changed: '+name);const a=fileInfo(path.join(p.source,'assets',name)),b=fileInfo(path.join(p.destination,'assets',name));assert.deepEqual(b,a,'Non-runtime asset changed: '+name);preservedAssets++;preservedBytes+=a.bytes;}
 for(const [name,item]of Object.entries(manifest)){assert.equal(fs.statSync(path.join(p.destination,'assets',name)).size,item.bytes,'Manifest byte count: '+name);}
 const gameFiles=fs.readdirSync(p.source,{withFileTypes:true}).filter(e=>e.isFile()&&!['moba_single.html','assets-manifest.json'].includes(e.name)).map(e=>e.name);
 for(const name of gameFiles)assert.deepEqual(fileInfo(path.join(p.destination,name)),fileInfo(path.join(p.source,name)),'Game file changed: '+name);
 const derivedHTML=fs.readFileSync(path.join(p.destination,'moba_single.html'),'utf8');for(const r of p.runtimes)assert(derivedHTML.includes('assets/'+r.output));assert(derivedHTML.includes('assets/'+p.loader.file));
 return{passed:true,inverseExact:true,objectStructuresExact:true,objects,preservedAssets,preservedBytes,gameFilesExact:gameFiles,manifestAssets:Object.keys(manifest).length,gameplayAndProtocolUnchanged:true};
}
function verify(options){const pth=paths(options),p=JSON.parse(fs.readFileSync(pth.report,'utf8'));assert.equal(p.source,pth.source);assert.equal(p.destination,pth.destination);return{...p,verify:verifyProof(p)};}
function compact(p){return{passed:p.verify.passed,gameBuild:p.gameBuild,runtime:p.runtime,runtimeSHA256:p.runtimeSHA256,runtimes:p.runtimes.map(r=>({slot:r.slot,sourceBytes:r.sourceBytes,outputBytes:r.outputBytes,objects:r.objects.length})),dataFiles:p.dataFiles.length,preservedAssets:p.verify.preservedAssets,manifestAssets:p.verify.manifestAssets};}
if(require.main===module){try{const options=args(process.argv.slice(2)),proof=options.verify?verify(options):transform(options);console.log(JSON.stringify(compact(proof)));}catch(e){console.error(e.stack||e);process.exitCode=1;}}
module.exports={VERSION,THRESHOLD,extract,structureHash,loaderSource,transform,verify,verifyProof,compact};
