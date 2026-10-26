'use strict';
// QA scheduling contract only. No game, model, asset or native clock mutation.
const assert=require('node:assert/strict'),fs=require('node:fs'),path=require('node:path');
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
 r=await one('Exhausted bounded timer window is a hard failure',{stall:true},/bounded 10-second/);assert.equal(r.steps,400);
 await one('Actual resource rejection is retained',{reject:true},/actual resource unavailable/);
 for(const file of ['test-jian193-browser.cjs','test-combat194-browser.cjs']){
  const s=fs.readFileSync(path.join(__dirname,file),'utf8');assert(!/async\(\)=>\{if\(MOBILE_BOOT177\)await mobilePrepareSnapshot177/.test(s),'Split resource preparation from unrelated rendering work');
 }
 checks.push({label:'Both legacy sync helpers call the exact resource entry separately',passed:true});
 const out=process.argv.find(s=>s.startsWith('--out='))?.slice(6);if(out){fs.mkdirSync(path.dirname(path.resolve(out)),{recursive:true});fs.writeFileSync(out,JSON.stringify({passed:true,qaOnly:true,checks},null,2)+'\n');}
 console.log(JSON.stringify({passed:true,checks:checks.length}));
})().catch(e=>{console.error(e.stack);process.exitCode=1;});
