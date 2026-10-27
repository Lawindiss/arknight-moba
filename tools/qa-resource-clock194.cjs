'use strict';
// QA only: resource preloads legitimately poll timers after combatClear. A paused
// browser clock must advance those timers without advancing the real Match.
const assert=require('node:assert/strict');
module.exports=async function resourceEval194({page,name,source,paused,report,timeoutMs=30000,holdAutomaticFrames=false}){
 const raw=s=>page.evaluate(({name,source})=>window[name](source),{name,source:s});
 const timers=new Set();
 const bounded=async work=>{let timer;try{return await Promise.race([work,new Promise((_,reject)=>{timer=setTimeout(()=>reject(Error('QA evaluation timeout: '+source.slice(0,120))),timeoutMs);timers.add(timer);})]);}finally{clearTimeout(timer);timers.delete(timer);}};
 try{
 const resourceCall=/^\s*(?:mobilePrepareSnapshot177\(local23\.snapshot\(\)\)|__TEXAS193\.prepare\(\))\s*;?\s*$/.test(source);
 if(!paused||!resourceCall)return await bounded(raw(source));
 const clockRead=holdAutomaticFrames?'({time:local23?.t,speed:gameSpeed,native:NATIVE10.clock})':'({time:local23?.t,speed:gameSpeed})';
 const before=await bounded(raw(clockRead));assert.equal(before.speed,0,'Resource preload clock requires gameSpeed=0');
 let done=false,value,error;const pending=bounded(raw(source)).then(v=>{value=v;done=true;},e=>{error=e;done=true;});let readyTimer;try{await Promise.race([pending,new Promise(resolve=>{readyTimer=setTimeout(resolve,20);})]);}finally{clearTimeout(readyTimer);}let steps=0;
 let held=false,heldCounts=null;
 try{
 if(!done&&holdAutomaticFrames){await bounded(raw(`(()=>{if(!window.__QA_RESOURCE_AUTO_TRACKED194||window.__QA_RESOURCE_HOLD194)throw Error('QA automatic RAF tracker missing or nested hold');const g={frame:lanFrame,tick:nTick10,frames:0,ticks:0};g.frameGate=function(){if(window.__QA_RESOURCE_AUTO_DEPTH194>0){g.frames++;return;}return g.frame.apply(this,arguments);};g.tickGate=function(){if(window.__QA_RESOURCE_AUTO_DEPTH194>0){g.ticks++;return;}return g.tick.apply(this,arguments);};window.__QA_RESOURCE_HOLD194=g;lanFrame=g.frameGate;nTick10=g.tickGate;return true;})()`));held=true;}
 while(!done&&steps<400){await page.clock.runFor(25);steps++;}
 assert(done,'Resource preload exceeded bounded 10-second timer window');await pending;if(error)throw error;
 }finally{if(held){heldCounts=await bounded(raw(`(()=>{const g=window.__QA_RESOURCE_HOLD194;if(!g)throw Error('QA hold disappeared');const exact=lanFrame===g.frameGate&&nTick10===g.tickGate;lanFrame=g.frame;nTick10=g.tick;delete window.__QA_RESOURCE_HOLD194;if(!exact)throw Error('QA automatic-frame owner changed during prepare');return{frames:g.frames,ticks:g.ticks};})()`));(report.automaticResourceHolds194??=[]).push({steps,counts:heldCounts,restored:true});}}
 const after=await bounded(raw(clockRead));assert.equal(after.time,before.time,'QA resource timers cannot advance actual Match');assert.equal(after.speed,0);if(holdAutomaticFrames)assert.equal(after.native,before.native,'QA resource timers cannot advance native presentation clock');
 (report.resourceClockWaits194??=[]).push({resource:source.startsWith('__TEXAS193.')?'texas-native-prepare':'mobile-model-prepare',beforeTime:before.time,afterTime:after.time,beforeNative:before.native,afterNative:after.native,steps,advancedMs:steps*25,gameSpeed:after.speed,heldAutomaticFrames:heldCounts});return value;
 }finally{for(const timer of timers)clearTimeout(timer);}
};
