'use strict';
// QA only: resource preloads legitimately poll timers after combatClear. A paused
// browser clock must advance those timers without advancing the real Match.
const assert=require('node:assert/strict');
module.exports=async function resourceEval194({page,name,source,paused,report,timeoutMs=30000}){
 const raw=s=>page.evaluate(({name,source})=>window[name](source),{name,source:s});
 const timers=new Set();
 const bounded=async work=>{let timer;try{return await Promise.race([work,new Promise((_,reject)=>{timer=setTimeout(()=>reject(Error('QA evaluation timeout: '+source.slice(0,120))),timeoutMs);timers.add(timer);})]);}finally{clearTimeout(timer);timers.delete(timer);}};
 try{
 const resourceCall=/^\s*(?:mobilePrepareSnapshot177\([\s\S]*\)|__TEXAS193\.prepare\(\))\s*;?\s*$/.test(source);
 if(!paused||!resourceCall)return await bounded(raw(source));
 const before=await bounded(raw('({time:local23?.t,speed:gameSpeed})'));assert.equal(before.speed,0,'Resource preload clock requires gameSpeed=0');
 let done=false,value,error;const pending=bounded(raw(source)).then(v=>{value=v;done=true;},e=>{error=e;done=true;});let readyTimer;try{await Promise.race([pending,new Promise(resolve=>{readyTimer=setTimeout(resolve,20);})]);}finally{clearTimeout(readyTimer);}let steps=0;
 while(!done&&steps<400){await page.clock.runFor(25);steps++;}
 assert(done,'Resource preload exceeded bounded 10-second timer window');await pending;if(error)throw error;
 const after=await bounded(raw('({time:local23?.t,speed:gameSpeed})'));assert.equal(after.time,before.time,'QA resource timers cannot advance actual Match');assert.equal(after.speed,0);
 (report.resourceClockWaits194??=[]).push({resource:source.startsWith('__TEXAS193.')?'texas-native-prepare':'mobile-model-prepare',beforeTime:before.time,afterTime:after.time,steps,advancedMs:steps*25,gameSpeed:after.speed});return value;
 }finally{for(const timer of timers)clearTimeout(timer);}
};
