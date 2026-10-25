'use strict';
// Explicit Texas2 feedback changes, derived from the shipped 193 installers.
// The original author files, particles, mesh materials, and animations are kept.
const fs=require('node:fs'),path=require('node:path'),assert=require('node:assert/strict');
const U=require('../../tools/jian186-patch-utils.cjs'),A=require('../../tools/add-theresis.cjs'),T=require('../texas193/patch.js'),C=require('../texas193/config.js');
const RULE_BEGIN='/* TEXAS194_RULES_BEGIN */',RULE_END='/* TEXAS194_RULES_END */',MODEL_BEGIN='/* TEXAS194_MODEL_BEGIN */',MODEL_END='/* TEXAS194_MODEL_END */';
const walk=JSON.parse(fs.readFileSync(path.join(__dirname,'walk-assets.json'),'utf8'));
const START=['arena_1101','arena_2003'],BUILD=['arena_3100','arena_3152','arena_4645','arena_3135','arena_3089','arena_3020'];
const HERO=structuredClone(C.HERO);HERO.walkModel='texas194Walk';HERO.walkAnim='Move';HERO.recommendedBuild149m=BUILD.slice();HERO.recommendedStart194=START.slice();
HERO.skills[0].desc=HERO.skills[0].desc.replace('短冲刺3单位','短冲刺5单位');
HERO.skills[1].desc=HERO.skills[1].desc.replace('突进不能穿墙。','突进可穿墙，落点避开墙体和地图边界。');
HERO.skills[2].desc=HERO.skills[2].desc.replace('突进不能穿墙，','突进可穿墙，落点避开墙体和地图边界；');
HERO.desc=[HERO.talents[0].desc,...HERO.skills.map(s=>s.desc)];
function once(s,a,b,label=a.slice(0,75)){assert.equal(s.split(a).length,2,'One known Texas194 anchor: '+label);return s.replace(a,b);}
function bounded(s,begin,end,fn){const a=U.uniqueIndex(s,begin),b=U.uniqueIndex(s,end)+end.length;assert(b>a);return s.slice(0,a)+fn(s.slice(a,b))+s.slice(b);}
function coreBlock(){
 let b=T.block();
 b=once(b,'windup:.22,dash:3,cd:5','windup:.22,dash:5,cd:5','Q buffered dash');
 const old=' function line(u,a,b){';
 const helper=" function blinkLanding194(m,from,raw){const distance=D(from,raw);if(!Number.isFinite(distance)||distance<EPS)return from;const steps=Math.max(1,Math.ceil(distance/.1));for(let i=0;i<=steps;i++){const f=1-i/steps,c={x:from.x+(raw.x-from.x)*f,z:from.z+(raw.z-from.z)*f},r=m.nav?.resolve?m.nav.resolve(c.x,c.z):c;if(D(c,r)<=.05&&(!m.nav?.walkClear24||m.nav.walkClear24(c.x,c.z)))return c;}return from;}\n";
 b=once(b,old,helper+old,'Legal blink endpoint');
 b=once(b,'to=landing(m,from,raw);if(D(from,to)<.05)return false;','to=blinkLanding194(m,from,raw);if(D(from,to)<.05)return false;','E blink');
 b=once(b,'to=landing(m,from,{x:from.x+dir.x*travel,z:from.z+dir.z*travel});','to=blinkLanding194(m,from,{x:from.x+dir.x*travel,z:from.z+dir.z*travel});','R blink');
 b=once(b,'||m.nav?.walkLine24&&!m.nav.walkLine24(from,u))continue;',' )continue;','E traversed path contacts');
 b=b.replace(T.BEGIN,T.BEGIN+'\n'+RULE_BEGIN).replace(T.END,RULE_END+'\n'+T.END);
 return b;
}
function patchCore(source){const desired=coreBlock();return U.syntax(bounded(source,T.BEGIN,T.END,current=>{assert(current===T.block()||current===desired,'Known original or 194 Texas rule block required');return desired;}),'texas194-feedback-core.cjs');}
function patchConfig(source){const hs=U.jsonProperty(source,0,'heroes');assert(hs);const h=U.jsonProperty(source,hs.start,'texas2');assert(h);return source.slice(0,h.start)+JSON.stringify(HERO)+source.slice(h.end);}
const HEIGHT_HELPER=" function texasHeight194(){const h=MODEL_HEIGHT153.chen;const n=h?.height*h?.scale;if(!(n>0))throw Error('Texas194 standard body height unavailable');return n;}\n";
function visualBlock(current){
 if(current.includes('function texasHeight194()'))return current;
 const start=current.indexOf(' function calibrate(m){'),end=current.indexOf(' async function prepare(){',start);assert(start>=0&&end>start);
 const oldCalibrate=current.slice(start,end),battle=oldCalibrate.replace('m.scale=TARGET_H/height','m.scale=texasHeight194()/height'),moving=battle.replace('function calibrate(m)','function calibrateWalk194(m)').replaceAll('texasCalibration193','texasWalkCalibration194').replace("state.setAnimation(0,'Idle',true)","state.setAnimation(0,'Move',true)").replace('texas193 native Idle .2','texas194 original Move .2');
 assert(battle!==oldCalibrate&&moving!==battle);current=current.slice(0,start)+HEIGHT_HELPER+battle+moving+current.slice(end);
 current=once(current,"const m=models.texas193,h=HEROES.texas2;calibrate(m);h.atkAnim='Attack';h.walkAnim='Idle';","if(!models.texas194Walk)models.texas194Walk=await loadModel(MODELS.texas194Walk);const m=models.texas193,h=HEROES.texas2;calibrate(m);calibrateWalk194(models.texas194Walk);h.atkAnim='Attack';h.walkModel='texas194Walk';h.walkAnim='Move';const u=HERO_UNITS.hu_texas2;if(u){u.buildKey='texas194Walk';u.move='Move';u.sizeMul=1;}",'Native walking prepare');
 current=once(current,"if(models.texas193?.data){prepare();","if(models.texas193?.data&&models.texas194Walk?.data){prepare();",'Async model readiness');
 return current;
}
function modelBlock(){return MODEL_BEGIN+'\n'+String.raw`(function installTexasFeedback194(){
 MODELS.texas194Walk=${JSON.stringify(walk.model)};
 const h=HEROES.texas2;h.walkModel='texas194Walk';h.walkAnim='Move';
 const u=HERO_UNITS.hu_texas2;if(u){u.buildKey='texas194Walk';u.move='Move';u.sizeMul=1;}
 BUILDS17.texas2={style:'法术刺客 · 打野',tip:'技能连段与强化普攻；按对局情况调整装备。',start:${JSON.stringify(START)},items:${JSON.stringify(BUILD)},why:['强化普攻连段','突进与爆发','提高法术输出','应对技艺抗性','强化法术伤害','补足机动'],situ:[]};
 SHOP_BUILDS160.texas2={...BUILDS17.texas2,start:BUILDS17.texas2.start.slice(),items:BUILDS17.texas2.items.slice()};
 const planBase194=plan17;plan17=function(key,spells=[]){const p=planBase194(key,spells);return key==='texas2'?{...p,start:${JSON.stringify(START)}}:p;};
 const clearBase194=combatClear;combatClear=function(){__TEXAS193.clear(true);return clearBase194.apply(this,arguments);};
 window.__TEXAS_FEEDBACK194=Object.freeze({revision:194,qDash:5,eCrossesWalls:true,rCrossesWalls:true,walkModel:'texas194Walk',walkAnimation:'Move',start:${JSON.stringify(START)},build:${JSON.stringify(BUILD)},state:()=>({battle:models.texas193?.texasCalibration193,walk:models.texas194Walk?.texasWalkCalibration194,battleWorldHeight:models.texas193?.height153?.height*models.texas193?.scale*CHAR_SCALE,walkWorldHeight:models.texas194Walk?.height153?.height*models.texas194Walk?.scale*CHAR_SCALE,referenceWorldHeight:MODEL_HEIGHT153.chen.height*MODEL_HEIGHT153.chen.scale*CHAR_SCALE})});
})();`+'\n'+MODEL_END;}
function patchRuntime(source){
 const r=A.browserCoreRange(source);let out=source.slice(0,r.bodyStart)+patchCore(source.slice(r.bodyStart,r.bodyEnd))+source.slice(r.bodyEnd);
 const anchor='var TEXAS193_ASSETS=',a=U.uniqueIndex(out,anchor)+anchor.length,h=U.jsonProperty(out,a,'hero');assert(h);out=out.slice(0,h.start)+JSON.stringify(HERO)+out.slice(h.end);
 out=bounded(out,'/* TEXAS193_VISUALS_BEGIN */','/* TEXAS193_VISUALS_END */',visualBlock);
 if(out.includes(MODEL_BEGIN))out=bounded(out,MODEL_BEGIN,MODEL_END,current=>{assert.equal(current,modelBlock(),'Known Texas194 model block');return current;});else{assert(!out.includes(MODEL_END));const i=U.uniqueIndex(out,'\ninitClient23();');out=out.slice(0,i)+'\n'+modelBlock()+'\n'+out.slice(i);}
 return U.syntax(out,'texas194-feedback-runtime.js');
}
function assets(){return walk.files.map(a=>{const source=path.join(__dirname,a.path),bytes=fs.readFileSync(source);assert.equal(bytes.length,a.bytes);assert.equal(U.sha256(bytes),a.sha256);return{...a,source};});}
module.exports={HERO,START,BUILD,RULE_BEGIN,RULE_END,MODEL_BEGIN,MODEL_END,walk,coreBlock,patchCore,patchConfig,patchRuntime,visualBlock,modelBlock,assets};
