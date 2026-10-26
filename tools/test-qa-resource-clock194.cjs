'use strict';
// QA scheduling contract only. No game, model, asset or native clock mutation.
const assert=require('node:assert/strict'),fs=require('node:fs'),path=require('node:path'),vm=require('node:vm');
const evaluate=require('./qa-resource-clock194.cjs');
const checks=[];
async function one(label,{source='mobilePrepareSnapshot177(local23.snapshot())',paused=true,speed=0,drift=0,readyAt=2,stall=false,reject=false}={},failure){
 let steps=0,resolveResource,rejectResource;
 const resource=new Promise((resolve,reject)=>{resolveResource=resolve;rejectResource=reject;});
 const report={},page={evaluate:async(_,{source:s})=>{
  if(s==='({time:local23?.t,speed:gameSpeed})')return{time:50+steps*drift,speed};
  if(readyAt===0)resolveResource('native-ready');
  if(reject)rejectResource(Error('actual resource unavailable'));
  return resource;
 },clock:{runFor:async ms=>{assert.equal(ms,25);steps++;if(!stall&&steps>=readyAt)resolveResource('native-ready');}}};
 const work=evaluate({page,name:'__QA_EVAL',source,paused,report,timeoutMs:50});
 if(failure)await assert.rejects(work,failure);else assert.equal(await work,'native-ready');
 checks.push({label,passed:true,steps,waits:report.resourceClockWaits194||[]});return checks.at(-1);
}
async function automatic(label,{hold=true,failResource=false,manual=false,source='mobilePrepareSnapshot177(local23.snapshot())'}={},failure){
 let steps=0,resolveResource,rejectResource;const pending=new Promise((resolve,reject)=>{resolveResource=resolve;rejectResource=reject;});
 const sandbox={local23:{t:20,snapshot:()=>({})},gameSpeed:0,NATIVE10:{clock:3},manualCalls:0};sandbox.window=sandbox;
 const context=vm.createContext(sandbox);vm.runInContext(`window.__QA_RESOURCE_AUTO_TRACKED194=true;window.__QA_RESOURCE_AUTO_DEPTH194=0;function nTick10(dt){NATIVE10.clock+=dt;}function lanFrame(dt){nTick10(dt||.05);}window.originalFrame=lanFrame;window.originalTick=nTick10;`,context);
 sandbox.mobilePrepareSnapshot177=()=>pending;sandbox.unrelated={prepare:()=>pending};
 const report={},page={evaluate:async(_,{source:s})=>vm.runInContext(s,context),clock:{runFor:async ms=>{assert.equal(ms,25);steps++;vm.runInContext(`window.__QA_RESOURCE_AUTO_DEPTH194++;try{lanFrame(0);nTick10(.05);}finally{window.__QA_RESOURCE_AUTO_DEPTH194--;}`,context);if(manual&&steps===1)vm.runInContext('manualCalls++;lanFrame(.01);nTick10(.01)',context);if(steps===3){if(failResource)rejectResource(Error('source resource rejected'));else resolveResource('actual-ready');}}}};
 const work=evaluate({page,name:'__QA_EVAL',source,paused:true,report,holdAutomaticFrames:hold,timeoutMs:100});
 if(failure)await assert.rejects(work,failure);else assert.equal(await work,'actual-ready');
 assert.equal(sandbox.lanFrame,sandbox.originalFrame,'Original automatic-frame function must be restored');assert.equal(sandbox.nTick10,sandbox.originalTick,'Original native-tick function must be restored');assert.equal(sandbox.__QA_RESOURCE_HOLD194,undefined,'No scoped gate can survive a resource wait');
 checks.push({label,passed:true,steps,native:sandbox.NATIVE10.clock,manualCalls:sandbox.manualCalls,holds:report.automaticResourceHolds194||[],waits:report.resourceClockWaits194||[]});return checks.at(-1);
}
(async()=>{
 let r=await one('Actual mobile resource wait pumps bounded timers, never Match time');assert(r.steps>=2&&r.steps<=8);assert.equal(r.waits[0].beforeTime,r.waits[0].afterTime);
 r=await one('Private native prepare is explicitly supported',{source:'__TEXAS193.prepare()'});assert(r.steps>=2&&r.steps<=8);assert.equal(r.waits[0].resource,'texas-native-prepare');
 r=await one('Native animation wait is not a resource-pump entry',{source:'__TEXAS193.wait()',readyAt:0});assert.equal(r.steps,0);
 r=await one('Already-ready preparation does not age native VFX',{readyAt:0});assert.equal(r.steps,0);
 r=await one('Real-time resource call never pumps the page clock',{paused:false,readyAt:0});assert.equal(r.steps,0);
 await one('Match drift is rejected',{drift:.01},/cannot advance actual Match/);
 await one('Normal-speed Match is rejected',{speed:1},/gameSpeed=0/);
 r=await one('Unknown source cannot request a timer pump',{source:'unrelated.prepare()',stall:true},/QA evaluation timeout/);assert.equal(r.steps,0);
 r=await one('Mentioning a resource in unrelated code cannot request a pump',{source:'(()=>{ /* mobilePrepareSnapshot177() */ return unrelated.prepare(); })()',stall:true},/QA evaluation timeout/);assert.equal(r.steps,0);
 r=await one('A resource call followed by unrelated work cannot request a pump',{source:'mobilePrepareSnapshot177(local23.snapshot());unrelated.prepare()',stall:true},/QA evaluation timeout/);assert.equal(r.steps,0);
 r=await one('Exhausted bounded timer window is a hard failure',{stall:true},/bounded 10-second/);assert.equal(r.steps,400);
 await one('Actual resource rejection is retained',{reject:true},/actual resource unavailable/);
 r=await automatic('Ungated automatic RAF reproduces the real zero-speed .05 native fallback',{hold:false});assert(r.native>3,'Negative reference must actually advance native clock');assert.equal(r.holds.length,0);
 r=await automatic('Scoped resource gate holds automatic RAF and direct native fallback, preserving both clocks');assert.equal(r.native,3);assert.equal(r.holds.length,1);assert.equal(r.holds[0].restored,true);assert(r.holds[0].counts.frames>0&&r.holds[0].counts.ticks>0);assert.equal(r.waits[0].beforeNative,r.waits[0].afterNative);
 r=await automatic('Manual frame and native work remain forwarded and unexpected drift is rejected',{manual:true},/cannot advance native presentation clock/);assert.equal(r.manualCalls,1);assert(r.native>3);
 r=await automatic('Actual resource exception restores scoped automatic owners',{failResource:true},/source resource rejected/);assert.equal(r.holds.length,1);assert.equal(r.holds[0].restored,true);
 r=await automatic('Non-resource expressions never install automatic-frame gates',{source:'unrelated.prepare()'},/QA evaluation timeout/);assert.equal(r.steps,0);assert.equal(r.holds.length,0);
 for(const file of ['test-jian193-browser.cjs','test-combat194-browser.cjs']){
  const s=fs.readFileSync(path.join(__dirname,file),'utf8');assert(!/async\(\)=>\{if\(MOBILE_BOOT177\)await mobilePrepareSnapshot177/.test(s),'Split resource preparation from unrelated rendering work');
 }
 checks.push({label:'Both legacy sync helpers call the exact resource entry separately',passed:true});
 const out=process.argv.find(s=>s.startsWith('--out='))?.slice(6);if(out){fs.mkdirSync(path.dirname(path.resolve(out)),{recursive:true});fs.writeFileSync(out,JSON.stringify({passed:true,qaOnly:true,checks},null,2)+'\n');}
 console.log(JSON.stringify({passed:true,checks:checks.length}));
})().catch(e=>{console.error(e.stack);process.exitCode=1;});
