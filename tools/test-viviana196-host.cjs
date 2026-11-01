'use strict';
// Exercise the actual HTTP host with two authenticated SSE clients. All fixture
// preparation uses existing sandbox commands; no server source is instrumented.
const fs=require('node:fs'),path=require('node:path'),cp=require('node:child_process'),net=require('node:net'),assert=require('node:assert/strict');
const U=require('./jian186-patch-utils.cjs');
const arg=k=>process.argv.find(a=>a.startsWith('--'+k+'='))?.slice(k.length+3),game=path.resolve(arg('game')||'D:/CodexBuild/ark-moba-art196/game'),out=path.resolve(arg('out')||'reports/viviana196/host-r1'),port=Number(arg('port')||8986),base='http://127.0.0.1:'+port;
assert(!fs.existsSync(path.join(out,'report.json')),'Use a fresh evidence folder');fs.mkdirSync(out,{recursive:true});
const runtime=U.linkedRuntime(fs.readFileSync(path.join(game,'moba_single.html'),'utf8')),source=fs.readFileSync(path.join(game,'assets',runtime),'utf8'),clientSource=source.slice(U.uniqueIndex(source,'function lanDiff41('),U.uniqueIndex(source,'function lanSyncNet41('));
const watched=['lan-core.cjs','lan-server.cjs','lan-config.json','moba_single.html','assets-manifest.json','assets/'+runtime],hashes=()=>Object.fromEntries(watched.map(n=>[n,U.sha256(fs.readFileSync(path.join(game,n)))]));
const report={kind:'viviana196-real-http-sse',game,runtime,runtimeSHA256:U.sha256(source),sandboxFixture:true,productionWritten:false,before:hashes(),checks:[],clients:[],errors:[],passed:false};
const wait=ms=>new Promise(r=>setTimeout(r,ms));let child,log,heartbeat;const clients=[];
function save(){fs.writeFileSync(path.join(out,'report.json'),JSON.stringify(report,null,2)+'\n');}
function check(name,yes,evidence){assert(yes,name);report.checks.push({name,passed:true,evidence});save();console.log('PASS '+name);}
async function until(fn,label,timeout=20000){const start=Date.now();while(Date.now()-start<timeout){const v=await fn();if(v)return v;await wait(75);}throw Error('Timeout: '+label);}
async function post(action,data={},c){const r=await fetch(base+'/api/'+action,{method:'POST',headers:{'Content-Type':'application/json',Origin:base,...(c?{Authorization:'Bearer '+c.token}:{})},body:JSON.stringify(data)}),j=await r.json();assert.equal(r.status,200,action+': '+JSON.stringify(j));return j;}
async function connect(info){const c={...info,snapshot:null,packets:0,eventIds:new Set(),events:[],abort:new AbortController()},LAN={acc41:null},merge=new Function('LAN',clientSource+';return lanDiff41;')(LAN);clients.push(c);
 const response=await fetch(base+'/api/events?token='+encodeURIComponent(c.token),{signal:c.abort.signal});assert.equal(response.status,200);
 c.reader=(async()=>{let buffer='';const decoder=new TextDecoder();for await(const chunk of response.body){buffer+=decoder.decode(chunk,{stream:true});let i;while((i=buffer.indexOf('\n\n'))>=0){const block=buffer.slice(0,i);buffer=buffer.slice(i+2);for(const line of block.split('\n'))if(line.startsWith('data:')){const v=JSON.parse(line.slice(5));c.packets++;c.room=v.room||c.room;if(v.snapshot){c.snapshot=v.delta?merge(c.snapshot,v.snapshot):v.snapshot;for(const e of c.snapshot.events||[])if(!c.eventIds.has(e.id)){c.eventIds.add(e.id);c.events.push(e);if(c.events.length>1000)c.events.shift();}}}}}})().catch(e=>{if(e.name!=='AbortError')report.errors.push({reader:e.message});});return c;
}
const me=c=>c.snapshot?.units?.find(u=>u.id===c.id),other=(c,id)=>c.snapshot?.units?.find(u=>u.id===id),command=(c,data)=>post('command',data,c);
async function learn(c,i,n){for(let j=0;j<n;j++){const r=await command(c,{type:'learn',i});assert.equal(r.accepted,true,'Real skill upgrade '+i);}}
(async()=>{
 await new Promise((resolve,reject)=>{const probe=net.createServer();probe.once('error',reject);probe.listen({host:'127.0.0.1',port,exclusive:true},()=>probe.close(resolve));});
 log=fs.openSync(path.join(out,'server.log'),'a');child=cp.spawn(process.execPath,[path.join(game,'lan-server.cjs'),'--port',String(port),'--managed-host'],{cwd:game,windowsHide:true,env:{...process.env,ARK_OPEN_BROWSER:'0',ARK_REPLAY_DIR:path.join(out,'replays'),ARK_BALANCE_SETTINGS_DIR:path.join(out,'balance'),ARK_UI_SETTINGS_DIR:path.join(out,'ui'),ARK_MAP_STUDIO_DIR:path.join(out,'maps'),ARK_LAN_LOG:path.join(out,'host.log')},stdio:['ignore',log,log]});
 const status=await until(async()=>{try{const r=await fetch(base+'/api/status');return r.ok?await r.json():false;}catch{return false;}},'host start');
 const expectedBuild=JSON.parse(fs.readFileSync(path.join(game,'lan-config.json'),'utf8')).build;
 check('The candidate actually starts its production HTTP host',status.build===expectedBuild,{build:status.build,expectedBuild,port});
 const map=status.maps.find(m=>m.teamSize===1);assert(map,'Existing duel map');const p=await connect(await post('create',{name:'VV host QA',hero:'viviana',team:'A',mapId:map.id,fillAI:false,bpEnabled:false,dev:true,d41:true}));
 const q=await connect(await post('join',{code:p.room.code,name:'VV peer QA',hero:'saria',team:'E',d41:true}));heartbeat=setInterval(()=>{for(const c of clients)post('heartbeat',{},c).catch(()=>{});},2000);
 const cfg=await post('config',{},p);check('A peer can fetch the registered hero with its actual skill and original base configuration',cfg.heroes.viviana?.skills.length===3&&cfg.heroes.viviana.base.speed===15.5,{heroes:Object.keys(cfg.heroes).length,name:cfg.heroes.viviana.name});
 await post('ready',{ready:true},p);await post('ready',{ready:true},q);await post('start',{},p);await post('loaded',{progress:100},p);await post('loaded',{progress:100},q);
 await until(()=>p.room?.phase==='playing'&&q.room?.phase==='playing'&&me(p)?.hero==='viviana','actual countdown');
 check('Both real clients enter the existing match and receive Viviana state',!!me(p).viviana196&&p.packets>2&&q.packets>2,{packets:[p.packets,q.packets],map:map.id});
 await command(p,{type:'dev',level:18,full:true,mana:true,freezeWave:true,clearMinions:true});await command(q,{type:'dev',level:18,full:true,freezeWave:true,clearMinions:true});await learn(p,0,5);await learn(p,1,5);await learn(p,2,3);
 report.spawn=clients.map(c=>({id:c.id,unit:me(c),roomPhase:c.room?.phase}));save();
 assert((await command(p,{type:'moveTo',x:-2,z:-2})).accepted);assert((await command(q,{type:'moveTo',x:2,z:2})).accepted);
 // Navigator intentionally finishes within its existing arrival radius.
 await until(()=>me(p)&&me(q)&&Math.hypot(me(p).x+2,me(p).z+2)<1.5&&Math.hypot(me(q).x-2,me(q).z-2)<1.5,'both players walk through actual navigation',25000);
 await command(p,{type:'move',x:0,z:0});await command(q,{type:'move',x:0,z:0});
 const basic=await command(p,{type:'attack',autoAttack199:true,hardLock200:true,target199:q.id,p:{x:me(q).x,z:me(q).z}});assert(basic.accepted);
 await until(()=>me(p)?.viviana196?.qStacks>0,'real attack windup and passive');
 const startShield=me(p).viviana196.shield;check('A real HTTP attack launches after its windup and grants the actual shield and Q charge',startShield>0&&p.events.some(e=>e.type==='attack'&&e.from===p.id),{qStacks:me(p).viviana196.qStacks,shield:startShield});
 await command(p,{type:'move',x:0,z:0});const castQ=await command(p,{type:'skill',i:0,p:{x:me(q).x,z:me(q).z}});assert(castQ.accepted);
 await until(()=>p.events.some(e=>e.type==='viviana196'&&e.phase==='qEnd'),'Q actual sequence');
 check('Actual Q multihit events and charge consumption survive SSE and delta merge',me(p).viviana196.qStacks===0&&p.events.some(e=>e.type==='viviana196'&&e.phase==='qHit'&&e.final),{qHits:p.events.filter(e=>e.type==='viviana196'&&e.phase==='qHit').length});
 const before={x:me(p).x,z:me(p).z};const castE=await command(p,{type:'skill',i:1,p:{x:me(q).x,z:me(q).z}});assert(castE.accepted);await until(()=>me(p)?.viviana196.eRemaining>0,'E state');
 check('Actual E moves backwards through authoritative navigation',Math.hypot(me(p).x-before.x,me(p).z-before.z)>3,{before,after:{x:me(p).x,z:me(p).z},remaining:me(p).viviana196.eRemaining});
 const rStart=await command(p,{type:'skill',i:2,p:{x:me(q).x,z:me(q).z,hold:true}});assert(rStart.accepted);await until(()=>me(p)?.viviana196.rCharge?.elapsed>=1.4,'R held charge');
 check('R hold reaches the authoritative charge state on both real peers',!!other(q,p.id)?.viviana196.rCharge,{elapsed:me(p).viviana196.rCharge.elapsed,remoteElapsed:other(q,p.id)?.viviana196.rCharge?.elapsed});
 const release=await command(p,{type:'skill',i:2,p:{release:true}});assert(release.accepted);await until(()=>p.events.some(e=>e.type==='viviana196'&&e.phase==='rBlink'),'real orb impact and entry');
 const released=p.events.find(e=>e.type==='viviana196'&&e.phase==='rRelease'),impact=p.events.find(e=>e.type==='viviana196'&&e.phase==='rImpact'),blink=p.events.find(e=>e.type==='viviana196'&&e.phase==='rBlink');
 check('Release, expanding impact and legal entry are authority events received by both peers',released?.aoeRadius>4&&impact?.hitTargets.includes(q.id)&&blink?.blinkSucceeded&&me(p).viviana196.enlightenedRemaining>0&&q.events.some(e=>e.id===blink.id),{charge:released.charge,radius:released.aoeRadius,hitTargets:impact.hitTargets,blink:{x:blink.x,z:blink.z},enlightenedRemaining:me(p).viviana196.enlightenedRemaining});
 await until(()=>Array.isArray(p.snapshot.vivianaProjectiles196)&&p.snapshot.vivianaProjectiles196.length===0,'orb retired from actual delta');
 check('The completed light orb clears from the real client accumulator',p.snapshot.vivianaProjectiles196.length===0&&q.snapshot.vivianaProjectiles196.length===0);
 report.clients=clients.map(c=>({id:c.id,packets:c.packets,hero:me(c)?.hero,events:c.events.filter(e=>e.type==='viviana196').map(e=>({id:e.id,phase:e.phase,from:e.from}))}));
 await post('leave',{},q);await post('leave',{},p);const rooms=await(await fetch(base+'/api/status')).json();check('Leaving the two real peers removes the test room',!rooms.rooms.some(r=>r.code===p.room.code));report.passed=true;
})().catch(e=>{report.error=e.stack;report.failureState=clients.map(c=>({id:c.id,unit:me(c),time:c.snapshot?.time,roomPhase:c.room?.phase,packets:c.packets}));process.exitCode=1;}).finally(async()=>{clearInterval(heartbeat);for(const c of clients)c.abort.abort();await Promise.allSettled(clients.map(c=>c.reader));if(child){child.kill();await Promise.race([new Promise(r=>child.once('exit',r)),wait(3000)]);}if(log!==undefined)fs.closeSync(log);report.after=hashes();report.sourceUnchanged=JSON.stringify(report.before)===JSON.stringify(report.after);if(!report.sourceUnchanged){report.passed=false;process.exitCode=1;}save();console.log(JSON.stringify({passed:report.passed,sourceUnchanged:report.sourceUnchanged,checks:report.checks.length,out,error:report.error}));});
