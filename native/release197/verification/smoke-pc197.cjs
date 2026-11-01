'use strict';
// Actual native launcher -> its extracted bundled Node -> local HTTP service.
// No browser window or foreground interaction is needed for this smoke test.
const fs=require('node:fs'),path=require('node:path'),cp=require('node:child_process'),crypto=require('node:crypto'),net=require('node:net'),assert=require('node:assert/strict');
const stage=path.resolve(__dirname,'..'),pc=path.join(stage,'package-final'),out=path.join(stage,'verification/pc-host197.json'),host=path.join(pc,'host-test197-v1'),hash=b=>crypto.createHash('sha256').update(b).digest('hex');
assert.equal(stage.toLowerCase(),path.resolve('__ARK_BUILD_STAGE__').toLowerCase());
assert(!fs.existsSync(out)&&!fs.existsSync(host),'Fresh smoke outputs required');
const read=p=>JSON.parse(fs.readFileSync(p,'utf8').replace(/^\uFEFF/,'')),freeze=path.join(stage,'freeze-game197.cjs'),validation=read(path.join(pc,'validation.json'));
assert(validation.passed&&validation.version==='1.9.7');
const readiness=read(path.join(stage,'verification/final-ready197.json'));
assert(readiness.passed===true&&readiness.status==='approved-for-build'&&readiness.version==='1.9.7'&&readiness.build==='ark-moba-release-197');
assert.equal(hash(fs.readFileSync(path.join(stage,'verification/final-ready197.json'))),validation.readinessSHA256,'Validated readiness must remain unchanged');
assert.equal(hash(fs.readFileSync(path.join(stage,'verification/game-freeze197.json'))),validation.freezeSHA256,'Validated freeze must remain unchanged');
assert.equal(hash(fs.readFileSync(path.join(pc,'release/ARK moba.exe'))),validation.sha256);
const report={passed:false,version:'1.9.7',build:'ark-moba-release-197',startedAt:new Date().toISOString(),foregroundUsed:false,requests:[],checks:[],freezeSHA256:hash(fs.readFileSync(path.join(stage,'verification/game-freeze197.json')))};
let serverPid=0;
function exec(file,args){return new Promise((resolve,reject)=>{const child=cp.spawn(file,args,{windowsHide:true,cwd:stage,stdio:'ignore'}),timer=setTimeout(()=>{child.kill();reject(Error('Process exit timeout: '+path.basename(file)));},240000);child.once('error',error=>{clearTimeout(timer);reject(error);});child.once('exit',code=>{clearTimeout(timer);code===0?resolve({}):reject(Error(path.basename(file)+' exit '+code));});});}
async function freePort(port){await new Promise((resolve,reject)=>{const socket=net.createServer();socket.once('error',reject);socket.listen({host:'127.0.0.1',port,exclusive:true},()=>socket.close(resolve));});}
async function content(url,expected,kind){const response=await fetch(url,{signal:AbortSignal.timeout(30000)});assert.equal(response.status,200,url);const bytes=Buffer.from(await response.arrayBuffer());if(expected)assert.equal(hash(bytes),hash(fs.readFileSync(expected)),url);report.requests.push({path:new URL(url).pathname,status:response.status,bytes:bytes.length,sha256:hash(bytes),contentType:response.headers.get('content-type'),kind});return bytes;}
(async()=>{
 await exec(process.execPath,[freeze,'--verify']);
 // Host-test is a mature fixed-port launcher path; do not reuse or terminate
 // anyone else's service if a previous launcher already owns that range.
 for(let p=18787;p<18797;p++)await freePort(p);
 await exec(path.join(pc,'release/ARK moba.exe'),['--host-test',host]);
 const metadata=read(path.join(host,'内置联机服务.json'));serverPid=Number(metadata.pid);assert(Number.isInteger(serverPid)&&serverPid>0);assert(metadata.port>=18787&&metadata.port<18797);
 const url=fs.readFileSync(path.join(host,'测试地址.txt'),'utf8').trim();assert.equal(new URL(url).hostname,'127.0.0.1');assert.equal(Number(new URL(url).port),metadata.port);
 const config=read(path.join(host,'lan-config.json'));assert.equal(config.build,'ark-moba-release-197');assert.equal(config.version,'1.9.7');
 const status=JSON.parse((await content(url+'api/status',null,'actual bundled host readiness')).toString());assert.equal(status.build,'ark-moba-release-197');report.status={build:status.build,maps:status.maps,rooms:status.rooms.length};
 const html=await content(url,path.join(host,'moba_single.html'),'frozen game HTML');
 const runtime=html.toString().match(/assets\/(runtime-05-[^"']+\.js)/)[1];report.runtime=runtime;assert.equal(runtime,readiness.runtime,'Actual packaged runtime must equal195 readiness');const runtimeBytes=await content(url+'assets/'+runtime,path.join(host,'assets',runtime),'linked production runtime');assert.equal(hash(runtimeBytes),readiness.runtimeSHA256,'Actual native-host runtime SHA must equal195 readiness');
 await content(url+'map-editor',path.join(host,'PRTS地图编辑器.html'),'packaged map editor');
 const editor=await content(url+'editor-map.js',null,'server-generated map editor configuration');assert(editor.toString().startsWith('window.ARK_EDITOR_MAP25='));
 const manifest=read(path.join(stage,'game/assets-manifest.json')),selected=[];
 for(const extension of ['.png','.jpg','.webp','.skel','.atlas','.wav','.json','.svg']){const candidates=Object.keys(manifest).filter(n=>n.endsWith(extension)).sort((a,b)=>manifest[a].bytes-manifest[b].bytes);if(candidates.length)selected.push(candidates[0]);}
 for(const name of selected)await content(url+'assets/'+name,path.join(host,'assets',name),'sample static asset '+path.extname(name));
 assert.deepEqual(config.heroes.zuole.mechanicsE154.shieldRatios,[.3,.3375,.375,.4125,.45]);
 assert.equal(config.heroes.ceobe.mechanics149w.e.ammo,10);assert.equal(config.heroes.ceobe.mechanics149w.e.ammoCap194,20);assert.equal(config.heroes.ceobe.mechanics149w.e.ammoByCastAttackSpeed194,true);
 assert.equal(config.heroes.ines.pickupQCooldownRefund195,.2,'Ines pickup Q refund195');
 const ew=config.heroes.wisdel.mechanics195,logos=config.heroes.logos.mechanics195;assert(ew?.version===195&&ew.finalized===true);assert.equal(ew.q.charges,2);assert(config.heroes.wisdel.skills.every((s,i)=>s.kind===['ewq195','ewe195','ewr195'][i]));
 assert.equal(logos?.version,195);assert.equal(logos.policy.evolutionIntent,'evolveLogos195');assert(logos.policy.upgradeButtonPrecedesEvolution&&logos.policy.noAutomaticHumanEvolution&&logos.policy.evolutionRequiresLearnedSkill);report.ew195Metadata={status:'finalized',version:195,qCharges:2,logosEvolutionIntent:logos.policy.evolutionIntent};
 report.balance={inesPickupQCooldownRefund:config.heroes.ines.pickupQCooldownRefund195,ew195:report.ew195Metadata,zuoleShieldRatios:config.heroes.zuole.mechanicsE154.shieldRatios,ceobeBaseAmmo:10,ceobeCap:20,castAttackSpeedMagazine:true};
 report.bundledNodeVersion=cp.execFileSync(path.join(host,'运行环境/node.exe'),['--version'],{windowsHide:true,timeout:10000,encoding:'utf8'}).trim();
 async function api(action,body,token){const response=await fetch(url+'api/'+action,{method:'POST',headers:{'Content-Type':'application/json',Origin:new URL(url).origin,...(token?{Authorization:'Bearer '+token}:{})},body:JSON.stringify(body),signal:AbortSignal.timeout(10000)}),value=await response.json();assert.equal(response.status,200,action+': '+value.error);report.requests.push({path:'/api/'+action,status:response.status,kind:'Packaged actual roster acceptance'});return value;}
 async function deltaSnapshot195(token,hero){
  const controller=new AbortController(),timer=setTimeout(()=>controller.abort(),15000);let reader;const tables=['flyingProjectiles195','logosFields195','ewProjectiles195'];
  function stateOf(value){if(!value||typeof value!=='object')return null;if(hero==='wisdel'&&value.ew195||hero==='logos'&&value.logos195)return value;for(const v of Object.values(value)){const hit=stateOf(v);if(hit)return hit;}return null;}
  function find(value){if(!value||typeof value!=='object')return null;if(value.d41===1||value.d41===true)return value;for(const v of Object.values(value)){const hit=find(v);if(hit)return hit;}return null;}
  try{const response=await fetch(url+'api/events',{headers:{Authorization:'Bearer '+token},signal:controller.signal});assert.equal(response.status,200);reader=response.body.getReader();const decoder=new TextDecoder();let buffer='',observedState=null;while(true){const row=await reader.read();assert(!row.done,'SSE ended before an actual delta41 snapshot');buffer+=decoder.decode(row.value,{stream:true}).replace(/\r\n/g,'\n');let at;while((at=buffer.indexOf('\n\n'))>=0){const event=buffer.slice(0,at);buffer=buffer.slice(at+2);const json=event.split('\n').filter(l=>l.startsWith('data:')).map(l=>l.slice(5).trimStart()).join('\n');if(!json)continue;const payload=JSON.parse(json);observedState=stateOf(payload)||observedState;const packet=find(payload);if(!packet)continue;for(const key of tables)assert(Array.isArray(packet[key]),'Actual delta41 SSE table must be present as an array: '+key);const state=(packet.units||[]).find(u=>u.hero===hero&&(u.ew195||u.logos195))||observedState;if(!state)continue;if(hero==='wisdel'){assert(state?.ew195,'Actual delta41 W state missing');assert.equal(state.ew195.q.maxCharges,2);}if(hero==='logos'){assert(state?.logos195,'Actual delta41 Logos state missing');for(const key of['evolved','canEvolve','skillCd','gates'])assert(Array.isArray(state.logos195[key]),'Actual Logos snapshot field '+key);}return{actualSSE:true,delta41:packet.d41,tables:Object.fromEntries(tables.map(key=>[key,{array:true,length:packet[key].length}])),hero,heroState:hero==='wisdel'?state.ew195:hero==='logos'?state.logos195:null};}}}
  finally{clearTimeout(timer);if(reader)await reader.cancel().catch(()=>{});controller.abort();}
 }
 report.playableHeroes=[];report.actualDelta41=[];
 for(const key of ['jian','texas2','zuole','ceobe','ines','wisdel','logos','viviana']){
  const definition=config.heroes[key];assert(definition,'Packaged hero definition missing '+key);for(const flag of ['disabled','previewOnly','excludeFromAIPool']){if(key==='jian'||key==='texas2')assert.equal(definition[flag],false,'Restored playable packaged flag '+key+'/'+flag);else assert.notEqual(definition[flag],true,'Packaged hero cannot be disabled '+key+'/'+flag);}if(key==='texas2')assert.equal(definition.implemented,true);
  const room=await api('create',{hero:key,d41:true,name:'package195-'+key,mapId:'prts-duel149h',fillAI:false,bpEnabled:false}),peer=await api('join',{code:room.room.code,name:'package195-'+key+'-peer',team:'E',hero:key});await api('ready',{hero:key,ready:true},room.token);await api('ready',{hero:key,ready:true},peer.token);const started=await api('start',{},room.token);assert.equal(started.room.started,true,'Packaged actual room must start '+key);report.playableHeroes.push({hero:key,status:200,created:true,joined:true,ready:true,started:true});if(key==='wisdel'||key==='logos')report.actualDelta41.push(await deltaSnapshot195(room.token,key));
 }
 report.checks=['Native EXE host-test extracted and started bundled Node without opening a browser','Version/build 1.9.7 from extracted config and running server','HTML/runtime/editor/native-static samples returned exact expected bytes','Jian, Texas, Zuole, Ceobe, Ines, Wisdel and Logos each create, join, ready and start a real multiplayer room','Packaged server config retains Zuole/Ceobe/Ines balances and finalized EW/Logos195 metadata;actual delta41 SSE carries all3 tables and W/Logos per-unit state'];
 await exec(process.execPath,[freeze,'--verify']);report.passed=true;
})().catch(error=>{report.error=String(error.stack||error);process.exitCode=1;}).finally(async()=>{
 if(serverPid){try{process.kill(serverPid);}catch(error){if(error.code!=='ESRCH')report.cleanupError=String(error.message);}for(let n=0;n<150;n++){try{process.kill(serverPid,0);}catch(error){if(error.code==='ESRCH'){report.ownedServerStopped=true;break;}report.cleanupError=String(error.message);break;}await new Promise(resolve=>setTimeout(resolve,100));}if(!report.ownedServerStopped){report.passed=false;report.cleanupError=report.cleanupError||'Owned extracted server PID remained live after shutdown';process.exitCode=1;}else{try{const metadata=read(path.join(host,'内置联机服务.json'));await freePort(metadata.port);report.ownedPortReleased=true;}catch(error){report.passed=false;report.cleanupError=String(error.message);process.exitCode=1;}}} 
 report.finishedAt=new Date().toISOString();fs.writeFileSync(out,JSON.stringify(report,null,2));console.log(JSON.stringify(report));
});
