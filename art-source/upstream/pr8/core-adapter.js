'use strict';
const fs=require('node:fs'),path=require('node:path'),assert=require('node:assert/strict'),U=require('../../../tools/jian186-patch-utils.cjs'),A=require('../../../tools/add-theresis.cjs'),C=require('./contract.js'),{installPR8Compatibility195}=require('./bridge.js');
const BEGIN=C.BEGIN,END=C.END,PB='/* COMBAT_POLISH200_CORE_BEGIN */',PE='/* COMBAT_POLISH200_CORE_END */',ANCHOR='/* THERESIS_TRIAL_NAVIGATION193_END */',original=fs.readFileSync(path.join(__dirname,'original-combat200-core.js'),'utf8').trimEnd();
const retarget=["   if(p.attack188?.phase==='windup'&&p.attack188.target!==u.id)O.intent.call(this,id,{type:'move',x:1,z:0});","    if(p.attack188?.phase==='windup'&&p.attack188.target!==u.id)O.intent.call(this,id,{type:'move',x:1,z:0,retarget194:true});"];
const RETARGET_OLD="if(!u)return false;\n   p.input={x:0,z:0};",RETARGET_NEW="if(!u)return false;\n   if(p.attack188?.phase==='windup'&&p.attack188.target!==u.id)O.intent.call(this,id,{type:'move',x:1,z:0,retarget194:true});\n   p.explicitAttack194=null;p.protectedMove194=null;\n   p.input={x:0,z:0};";
U.uniqueIndex(original,RETARGET_OLD);const derived=original.replace(RETARGET_OLD,RETARGET_NEW);
function replace(s,[old,next],inverse=false){const a=inverse?next:old,b=inverse?old:next;if(s.includes(a)){U.uniqueIndex(s,a);assert(!s.replace(a,'').includes(b),'Mixed PR8 known transform');return s.replace(a,b);}U.uniqueIndex(s,b);return s;}
function remove(s,begin,end){const a=U.uniqueIndex(s,begin),b=U.uniqueIndex(s,end)+end.length;assert.equal(s[a-1],'\n');assert.equal(s[b],'\n');return s.slice(0,a-1)+s.slice(b+1);}
function block(){return BEGIN+'\n('+installPR8Compatibility195.toString()+')(Match);\n'+END;}
function controlRetarget(s,inverse=false){const a=U.uniqueIndex(s,'/* CONTROLS194_CORE_BEGIN */'),b=U.uniqueIndex(s,'/* CONTROLS194_CORE_END */');return s.slice(0,a)+replace(s.slice(a,b),retarget,inverse)+s.slice(b);}
function patchCore(s){for(const pair of[...C.TUNING,...C.SHARED,C.EW_FOG])s=replace(s,pair);s=controlRetarget(s);
 if(s.includes(PB)){const a=U.uniqueIndex(s,PB),b=U.uniqueIndex(s,PE)+PE.length;assert([original,derived].includes(s.slice(a,b)),'Exact original or declared compatible PR8 owner required');s=s.slice(0,a)+derived+s.slice(b);}else{const at=U.uniqueIndex(s,ANCHOR)+ANCHOR.length;s=s.slice(0,at)+'\n'+derived+'\n'+s.slice(at);}
 if(s.includes(BEGIN)){const a=U.uniqueIndex(s,BEGIN),b=U.uniqueIndex(s,END)+END.length;s=s.slice(0,a)+block()+s.slice(b);}else{assert(!s.includes(END));s+='\n'+block()+'\n';}return U.syntax(s,'pr8-compatible195-core.cjs');
}
function unpatchCore(s){if(!s.includes(BEGIN)){assert(!s.includes(END));return s;}const a=U.uniqueIndex(s,BEGIN),b=U.uniqueIndex(s,END)+END.length;assert.equal(s.slice(a,b),block(),'Known PR8 compatibility owner');s=remove(s,BEGIN,END);const pa=U.uniqueIndex(s,PB),pb=U.uniqueIndex(s,PE)+PE.length;assert.equal(s.slice(pa,pb),derived);s=remove(s,PB,PE);s=controlRetarget(s,true);for(const pair of[...C.TUNING,...C.SHARED,C.EW_FOG].reverse())s=replace(s,pair,true);return s;
}
function patchRuntime(s){const r=A.browserCoreRange(s);return U.syntax(s.slice(0,r.bodyStart)+patchCore(s.slice(r.bodyStart,r.bodyEnd))+s.slice(r.bodyEnd),'pr8-compatible195-runtime.js');}
function unpatchRuntime(s){const r=A.browserCoreRange(s);return s.slice(0,r.bodyStart)+unpatchCore(s.slice(r.bodyStart,r.bodyEnd))+s.slice(r.bodyEnd);}
module.exports={HEAD:C.HEAD,BEGIN,END,PB,PE,original,derived,patchCore,patchRuntime,unpatchCore,unpatchRuntime,block,assets:()=>[],TUNING:C.TUNING,SHARED:C.SHARED};
