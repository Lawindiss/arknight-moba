'use strict';
// Narrow feedback adapters. Original 193 authors and map/collision data stay intact.
const assert=require('node:assert/strict'),U=require('../../tools/jian186-patch-utils.cjs'),A=require('../../tools/add-theresis.cjs');
const BEGIN='/* COMBAT194_FEEDBACK_BEGIN */',END='/* COMBAT194_FEEDBACK_END */',CLIENT_BEGIN='/* COMBAT194_AUDIO_BEGIN */',CLIENT_END='/* COMBAT194_AUDIO_END */';
const AI_OLD="!this.players.some(q=>q.alive&&q.team!==p.team&&Math.hypot(q.x-p.x,q.z-p.z)<p.range+4)",AI_NEW="!this.players.some(q=>q.alive&&q.team!==p.team&&this.visible(p.team,q)&&Math.hypot(q.x-p.x,q.z-p.z)<p.range+4)";
const AUDIO_OLD="this.damage(p,u,damage,mode==='medical',mode==='meltdown',null);",AUDIO_NEW="const oldMode194=this.mon3trAudioFrame194;this.mon3trAudioFrame194={from:p.id,mode};try{this.damage(p,u,damage,mode==='medical',mode==='meltdown',null);}finally{this.mon3trAudioFrame194=oldMode194;}";
const STRUCTURE_MARK='/* COMBAT194_STRUCTURE_ABSORPTION */',STRUCTURE_REPLACEMENTS=[['shield=u.shield||0','shield=(u.shield||0)+(u.theresis?.shield?.value||0)',1],['shield=u?.shield||0','shield=(u?.shield||0)+(u?.theresis?.shield?.value||0)',1],['(u.shield||0)<shield','((u.shield||0)+(u.theresis?.shield?.value||0))<shield',2],['&&e.n>0','&&(e.n>0||e.absorbed171>0)',2]];
const FOUNTAIN=Object.freeze({initialDelay:.2,interval:.5,flat:200,initialRatio:.30,ratioStep:.10,maxRatio:.60,retainHeat:3});
function once(s,a,b){if(s.includes(b)){assert.equal(s.split(b).length,2);assert(!s.replace(b,'').includes(a));return s;}assert.equal(s.split(a).length,2,'One known combat194 anchor: '+a);return s.replace(a,b);}
function replaceBlock(s,begin,end,block){if(s.includes(begin)){const a=U.uniqueIndex(s,begin),b=U.uniqueIndex(s,end)+end.length;assert(b>a);assert.equal(s.slice(a,b),block,'Known combat194 block');return s;}assert(!s.includes(end));return s+'\n'+block+'\n';}
const BLOCK=String.raw`/* COMBAT194_FEEDBACK_BEGIN */
(function installCombatFeedback194(Match){
 const P=Match.prototype,old={tick:P.tick,emit:P.emit},guards=new WeakMap(),r=${JSON.stringify(FOUNTAIN)},EPS=1e-8,totalShield=p=>(p.shield||0)+Math.max(0,p.theresis?.shield?.value||0);
 // Mode is captured by the native pending attack, not inferred from the later snapshot.
 P.emit=function(e){if(e?.hero==='mon3tr'&&(e.type==='attack'||e.type==='hit'&&e.slot==null)){
  const p=this.players.find(p=>p.id===e.from),frame=this.mon3trAudioFrame194;
  if(p){const mode=frame?.from===p.id?frame.mode:p.mon3tr170?.mode;if(mode==='medical'||mode==='meltdown')e={...e,mon3trMode194:mode};}
 }return old.emit.call(this,e);};
 P.tick=function(...args){const result=old.tick.apply(this,args);if(this.result)return result;
  for(const p of this.players||[]){
   if(!p.alive){guards.delete(p);continue;}
   const team=p.team==='A'?'E':p.team==='E'?'A':null;
   if(!team||!FOUNTAIN18.contains(this.map,team,p)){const s=guards.get(p);if(s){s.inside=false;if(this.t-s.lastInside>r.retainHeat)guards.delete(p);}continue;}
   const base=this.units.find(u=>u.kind==='base'&&u.team===team&&u.alive);if(!base)continue;
   let s=guards.get(p);if(!s||s.team!==team||this.t-s.lastInside>r.retainHeat){s={team,stack:0,nextAt:this.t+r.initialDelay,lastInside:this.t,inside:true};guards.set(p,s);}
   if(!s.inside){s.nextAt=Math.max(this.t+r.initialDelay,s.nextAt);s.inside=true;}s.lastInside=this.t;
   // The existing defender reveal lane is scoped to the existing fountain area.
   p.revealed||(p.revealed={});p.revealed[team]=Math.max(p.revealed[team]||0,this.t+1);
   if(this.t+EPS<s.nextAt)continue;s.nextAt=this.t+r.interval;
   const ratio=Math.min(r.maxRatio,r.initialRatio+s.stack*r.ratioStep),n=r.flat+p.maxHp*ratio,f=FOUNTAIN18.center(this.map,team),hp=p.hp,shield=totalShield(p);
   this.damage(base,p,n,false,true,null,true);
   this.emit({type:'fountainGuard194',from:base.id,to:p.id,team,ox:f.x,oz:f.z,x:p.x,z:p.z,stack:s.stack,ratio,rawDamage:n,actualDamage:Math.max(0,hp-p.hp),absorbed:Math.max(0,shield-totalShield(p))});
   s.stack=Math.min(s.stack+1,Math.ceil((r.maxRatio-r.initialRatio)/r.ratioStep));
  }return result;
 };
 module.exports.CombatFeedback194=Object.freeze({version:'1.9.4-combat-feedback-1',fountain:r,state:p=>{const s=guards.get(p);return s?{...s}:null;},hiddenPlayerGate:true,nativeMon3trMode:true});
})(Match);
/* COMBAT194_FEEDBACK_END */`;
const CLIENT_BLOCK=String.raw`/* COMBAT194_AUDIO_BEGIN */
(function installCombatAudio194(){
 const original=routeSound37,trace=[],voices=new Set(),pending=new Map(),seen=new Set(),S={epoch:0,time:-Infinity,connection:'',reason:'initial',played:[]};
 const muted=()=>document.hidden||!LAN.active||gameResult||typeof REPLAY165!=='undefined'&&REPLAY165.active&&(REPLAY165.warming||REPLAY165.busy);
 function dispose(v,stop=false){if(!voices.delete(v))return;if(stop)try{v.source.stop();}catch{}try{v.source.disconnect();}catch{}try{v.gain.disconnect();}catch{}}
 function reset(reason){S.epoch++;S.reason=reason;pending.clear();for(const v of [...voices])dispose(v,true);}
 function inspect(snap){const key=[LAN.token||'',LAN.room?.code||'',LAN.id||''].join('|');if(snap?.time<S.time||S.connection&&key!==S.connection){reset(snap?.time<S.time?'seek':'match-change');seen.clear();}S.connection=key;if(snap)S.time=snap.time;if(muted()){if(voices.size||pending.size)reset('inactive');return;}const units=new Map((snap?.units||[]).map(u=>[u.id,u]));for(const v of [...voices])if(!units.get(v.from)?.alive)dispose(v,true);}
 function route(e){if(e.hero!=='mon3tr'||!(e.type==='attack'||e.type==='hit'&&e.slot==null)||!['medical','meltdown'].includes(e.mon3trMode194))return e;
  const slot=e.mon3trMode194==='meltdown'?2:-1;trace.push({id:e.id,type:e.type,mode:e.mon3trMode194,originalSlot:e.slot,slot});if(trace.length>64)trace.shift();return{...e,slot};}
 function request(clip,e,phase,at){if(!clip||muted()||!near37(at))return;const tag=e.from+':'+clip+':'+phase,time=e.time??sound37.clock,gap=phase==='hit'?.07:0;if(gap&&time-(sound37.throttle.get(tag)??-999)<gap)return;sound37.throttle.set(tag,time);const epoch=S.epoch,requested=performance.now(),point={x:at.x,z:at.z},token={};pending.set(token,true);
  const play=buf=>{pending.delete(token);if(!buf||epoch!==S.epoch||performance.now()-requested>700||muted()||!near37(point))return;const actor=LAN.snapshot?.units.find(u=>u.id===e.from);if(!actor?.alive)return;
   // This graph is entered only for a genuine Mon3tr AA event, never by matching
   // a shared buffer identity. Q/E/R and every other actor keep their old route.
   if(voices.size>=8)dispose(voices.values().next().value,true);const source=audioCtx.createBufferSource(),gain=audioCtx.createGain(),d=Math.hypot(point.x-charX,point.z-charZ);source.buffer=buf;source.loop=false;source.playbackRate.value=1;gain.gain.value=(phase==='hit'?.28:.43)*Math.max(.12,1-d/60);source.connect(gain);gain.connect(audioCtx.destination);const v={source,gain,from:e.from,clip,id:e.id};voices.add(v);source.onended=()=>dispose(v);source.start();const row={id:e.id,hero:e.hero,from:e.from,slot:e.slot??-1,phase,clip,time,played:true,mon3trManaged194:true};trace37(row);S.played.push({...row,attack188Id:e.attack188Id??null,mode:e.mon3trMode194});if(S.played.length>120)S.played.shift();};
  if(sound37.buffers.has(clip))play(sound37.buffers.get(clip));else loadClip37(clip).then(play,()=>pending.delete(token));
 }
 routeSound37=function(snap,fresh){inspect(snap);const ordinary=[],units=new Map((snap?.units||[]).map(u=>[u.id,u]));for(const e of fresh||[]){const aa=e.hero==='mon3tr'&&['medical','meltdown'].includes(e.mon3trMode194)&&(e.type==='attack'&&e.attack188Id!=null&&e.attackLaunched188||e.type==='hit'&&e.slot==null);if(!aa){ordinary.push(route(e));continue;}const key=e.from+':'+e.id+':'+e.time;if(seen.has(key))continue;seen.add(key);if(seen.size>256)seen.delete(seen.values().next().value);const routed=route(e),d=SOUND_MAP37.mon3tr;if(e.type==='attack')request(d.attack[routed.slot+1],routed,'attack',units.get(e.from)||e);else if(e.n>0)request(d.hit[routed.slot+1],routed,'hit',e);}return original(snap,ordinary);};
 const clear=combatClear;combatClear=function(){reset('combat-clear');return clear.apply(this,arguments);};const start=lanStartView;lanStartView=function(){reset('start');seen.clear();return start.apply(this,arguments);};const select=selectHero;selectHero=function(){reset('select');seen.clear();return select.apply(this,arguments);};const frame=lanFrame;lanFrame=function(){inspect(LAN.snapshot);return frame.apply(this,arguments);};document.addEventListener('visibilitychange',()=>{if(document.hidden)reset('hidden');});window.addEventListener('pagehide',()=>reset('pagehide'));
 window.__MON3TR_AUDIO194=Object.freeze({nativeOnly:true,trace:()=>trace.slice(),clear:()=>{trace.length=0;},reset,status:()=>({voices:voices.size,pending:pending.size,epoch:S.epoch,reason:S.reason,played:S.played.slice(),managedClips:['p_atk_kxdtctm_n','p_imp_kxdtctm_n','p_atk_kxdtctm_s','p_imp_kxdtctm_s']})});
})();
/* COMBAT194_AUDIO_END */`;
function patchStructures(source){const a=U.uniqueIndex(source,'function installStructures170(Match){'),b=U.uniqueIndex(source,'\ninstallStructures170(Match);');let s=source.slice(a,b);if(!s.includes(STRUCTURE_MARK)){for(const[old,next,count]of STRUCTURE_REPLACEMENTS){assert.equal(s.split(old).length,count+1,'Known structure contact checks required '+old);s=s.replaceAll(old,next);}s=s.replace('function installStructures170(Match){','function installStructures170(Match){'+STRUCTURE_MARK);}else for(const[,next,count]of STRUCTURE_REPLACEMENTS)assert.equal(s.split(next).length,count+1,'Installed structure absorption check required');return source.slice(0,a)+s+source.slice(b);}
function patchCore(source){let s=once(source,AI_OLD,AI_NEW);s=once(s,AUDIO_OLD,AUDIO_NEW);s=patchStructures(s);s=replaceBlock(s,BEGIN,END,BLOCK);return U.syntax(s,'combat194-core.cjs');}
function patchRuntime(source){const r=A.browserCoreRange(source);let s=source.slice(0,r.bodyStart)+patchCore(source.slice(r.bodyStart,r.bodyEnd))+source.slice(r.bodyEnd);if(s.includes(CLIENT_BEGIN))s=replaceBlock(s,CLIENT_BEGIN,CLIENT_END,CLIENT_BLOCK);else{const i=U.uniqueIndex(s,'\ninitClient23();');s=s.slice(0,i)+'\n'+CLIENT_BLOCK+'\n'+s.slice(i);}return U.syntax(s,'combat194-runtime.js');}
function patchConfig(source){const cfg=JSON.parse(source);assert(cfg.structures154?.tower);cfg.structures154.tower.maxStacks=6;cfg.combatFeedback194={version:194,towerContinuousHeatMax:6,fountain:FOUNTAIN};return JSON.stringify(cfg);}
module.exports={BEGIN,END,CLIENT_BEGIN,CLIENT_END,AI_OLD,AI_NEW,AUDIO_OLD,AUDIO_NEW,STRUCTURE_MARK,STRUCTURE_REPLACEMENTS,FOUNTAIN,BLOCK,CLIENT_BLOCK,patchStructures,patchCore,patchRuntime,patchConfig,assets:()=>[]};
