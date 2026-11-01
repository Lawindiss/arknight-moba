'use strict';
const fs=require('fs'),path=require('path'),assert=require('assert/strict'),crypto=require('crypto');
const {chromium}=require('__ARK_REPO_ROOT__/tools/browser-dependencies.cjs');
const root=path.resolve(__dirname,'..'),script=fs.readFileSync(root+'/app/src/main/assets/shell/audio-lifecycle197.js','utf8');
(async()=>{
 const browser=await chromium.launch({channel:'msedge',headless:true,args:['--autoplay-policy=no-user-gesture-required','--mute-audio']});
 try{
  const page=await browser.newPage();const errors=[];page.on('pageerror',e=>errors.push(e.message));await page.setContent('<!doctype html><head><meta charset="utf-8"></head><body>Audio lifecycle isolated test</body>');await page.addScriptTag({content:script});
  const result=await page.evaluate(async()=>{
   const a=window.__ANDROID_AUDIO149X,c=new AudioContext(),wait=ms=>new Promise(r=>setTimeout(r,ms));await c.resume();a.pause();await wait(60);a.pause();a.restore();await wait(100);const repeated=c.state;
   a.pause();const d=new AudioContext();await d.resume();await wait(100);const background=d.state;a.restore();await wait(100);const restored=d.state;
   await c.close();await d.close();await wait(60);const afterClose=a.contexts.size;
   for(let i=0;i<24;i++){const x=new AudioContext();await x.close();}await wait(60);
   return{repeatedPauseResume:repeated,backgroundContext:background,foregroundContext:restored,afterClose,after24Closed:a.contexts.size,pendingResume:a.resume.size,standardsMode:document.compatMode};
  });
  assert.equal(result.repeatedPauseResume,'running');assert.equal(result.backgroundContext,'suspended');assert.equal(result.foregroundContext,'running');assert.equal(result.afterClose,0);assert.equal(result.after24Closed,0);assert.equal(result.pendingResume,0);assert.equal(result.standardsMode,'CSS1Compat');assert.equal(errors.length,0);
  const report={passed:true,browserVersion:browser.version(),realAudioContext:true,actualAndroidDeviceTested:false,scriptSHA256:crypto.createHash('sha256').update(script).digest('hex'),result,errors};fs.writeFileSync(root+'/verification/audio-browser197.json',JSON.stringify(report,null,2));console.log(JSON.stringify(report));
 }finally{await browser.close();}
})().catch(e=>{console.error(e);process.exitCode=1;});
