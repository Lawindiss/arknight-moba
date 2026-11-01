'use strict';
const fs=require('fs'),path=require('path'),vm=require('vm'),assert=require('assert/strict'),crypto=require('crypto');
const root=path.resolve(__dirname,'..'),source=fs.readFileSync(root+'/app/src/main/assets/shell/audio-lifecycle197.js','utf8');
let checks=0;function check(value,name){checks++;assert(value,name);}
function environment(deferred=false){
 const media=[],events={},nav=[];
 class Context {
  static supported='yes';
  constructor(opts){this.state='running';this.options=opts;this.listeners=new Set();this.calls={suspend:0,resume:0};}
  addEventListener(type,f){this.listeners.add(f);} removeEventListener(type,f){this.listeners.delete(f);}
  emit(){for(const f of this.listeners)f();}
  suspend(){this.calls.suspend++;if(deferred)return new Promise(resolve=>{this.completeSuspend=()=>{this.state='suspended';this.emit();resolve();};});this.state='suspended';this.emit();return Promise.resolve();}
  resume(){this.calls.resume++;this.state='running';this.emit();return Promise.resolve();}
  close(){this.state='closed';this.emit();return Promise.resolve();}
 }
 const env={Promise,Set,WeakMap,Reflect,TypeError,document:{querySelectorAll:()=>media,addEventListener:(k,f)=>events[k]=f},location:{set href(v){nav.push(v);}}};env.window=env;env.AudioContext=Context;env.webkitAudioContext=Context;
 vm.createContext(env);return{env,media,events,nav,Context};
}
const flush=async()=>{for(let i=0;i<10;i++)await Promise.resolve();};
(async()=>{
 // Demonstrate the real previous Java snippet loses the paused context on a second callback.
 const previous=JSON.parse(fs.readFileSync(path.join(__dirname,'fixtures/audio1954.json'),'utf8'));
 const constant=name=>previous[name];
 const before=environment();vm.runInContext(constant('AUDIO_INSTALL'),before.env);const old=new before.env.AudioContext();vm.runInContext(constant('AUDIO_PAUSE'),before.env);vm.runInContext(constant('AUDIO_PAUSE'),before.env);vm.runInContext(constant('AUDIO_RESUME'),before.env);await flush();check(old.state==='suspended','previous code reproducibly loses pending resume after repeated pause');
 const w=environment();vm.runInContext(source,w.env);const a=w.env.__ANDROID_AUDIO149X,C=w.env.AudioContext,c=new C({sampleRate:48000});
 check(C===w.env.webkitAudioContext,'constructor aliases share wrapper');check(C.supported==='yes','static prototype inherited');check(c instanceof w.Context&&c instanceof C,'native instance prototype retained');check(c.options.sampleRate===48000,'constructor options retained');
 class Derived extends C{}const d=new Derived();check(d instanceof Derived,'subclass new.target retained');let noNew=false;try{C();}catch{noNew=true;}check(noNew,'calling without new rejected');
 const m={paused:false,isConnected:true,plays:0,pause(){this.paused=true;},play(){this.paused=false;this.plays++;return Promise.resolve();}};w.media.push(m);
 a.pause();a.pause();check(a.resume.size===2,'repeated pause retains all waiting contexts');check(a.media.size===1,'repeated pause retains media once');await flush();a.restore();await flush();check(c.state==='running'&&d.state==='running','contexts resume after repeated pauses');check(m.plays===1&&!m.paused,'media resumes once');check(a.resume.size===0&&a.media.size===0,'resume bookkeeping cleared');
 a.pause();const fresh=new C();check(fresh.state==='suspended'&&a.resume.has(fresh),'context created during pause is suspended and remembered');await flush();a.restore();await flush();check(fresh.state==='running','new background context restored');await fresh.close();check(!a.contexts.has(fresh)&&fresh.listeners.size===0,'closed context and listener released');
 a.pause();m.isConnected=false;await flush();a.restore();await flush();check(m.plays===2,'removed media not resumed');
 vm.runInContext(source,w.env);check(w.env.AudioContext===C&&w.env.__ANDROID_AUDIO149X===a,'repeated installation is idempotent');
 let prevented=0;w.events.webglcontextlost({preventDefault(){prevented++;}});w.events.webglcontextlost({preventDefault(){prevented++;}});check(w.nav.length===1&&prevented===2,'repeated WebGL loss yields one recovery navigation');
 const race=environment(true);vm.runInContext(source,race.env);const r=new race.env.AudioContext(),ra=race.env.__ANDROID_AUDIO149X;ra.pause();ra.restore();r.completeSuspend();await flush();check(r.state==='running','resume waits for pending async suspend');ra.pause();ra.restore();ra.pause();r.completeSuspend();await flush();check(r.state==='suspended'&&ra.resume.has(r),'rapid background-foreground-background remains paused');ra.restore();await flush();check(r.state==='running','rapid cycle later foreground restores');
 for(let i=0;i<100;i++){const x=new C();await x.close();}check(a.contexts.size===2,'100 closed contexts do not accumulate');
 const main=fs.readFileSync(root+'/app/src/main/java/cn/prts/arknightmoba/MainActivity.java','utf8');check(main.includes('html.substring(0, head + 6)'),'early install preserves doctype and standards mode');check(main.includes('releaseGameWebView1954();\n        if (localAssets'),'activity destroy uses full detachment');
 const report={passed:true,checks,regressionReproduced:true,actualAndroidDeviceTested:false,scriptSHA256:crypto.createHash('sha256').update(source).digest('hex'),createdAt:new Date().toISOString()};fs.writeFileSync(root+'/verification/audio-lifecycle197.json',JSON.stringify(report,null,2));console.log(JSON.stringify(report));
})().catch(e=>{console.error(e);process.exitCode=1;});
