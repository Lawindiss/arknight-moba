'use strict';
// Offline matches and the local configuration editor use the same 194 rules
// as the LAN host. Keep legacy defaults as historical source, adapt entry points.
const assert=require('node:assert/strict'),U=require('../../tools/jian186-patch-utils.cjs'),Combat=require('../combat194/patch.js');
const BEGIN='/* CONFIG194_CLIENT_BEGIN */',END='/* CONFIG194_CLIENT_END */';
const OLD='伤害依次为基础的100%/140%/180%/220%，最多提高120%；',NEW='伤害依次为基础的100%/140%/180%/220%/260%/300%/340%，最多提高240%；完全由护盾吸收的有效命中也会升温；';
function description(s){assert(typeof s==='string');if(s.includes(NEW))return s;assert(s.includes(OLD),'Known tower description');return s.replace(OLD,NEW);}
const BLOCK=BEGIN+'\n'+String.raw`(function installConfig194(){
 const oldPhrase=${JSON.stringify(OLD)},newPhrase=${JSON.stringify(NEW)},feedback=${JSON.stringify({version:194,towerContinuousHeatMax:6,fountain:Combat.FOUNTAIN})};
 function adapt(c){if(!c?.structures154?.tower)throw Error('Combat194 tower configuration unavailable');return{...c,structures154:{...c.structures154,tower:{...c.structures154.tower,maxStacks:6}},structureDescription154:(c.structureDescription154||'').replace(oldPhrase,newPhrase),combatFeedback194:JSON.parse(JSON.stringify(feedback))};}
 const expansion=window.__EXPANSION.config;window.__EXPANSION.config=function(){return adapt(expansion.apply(this,arguments));};
 const rules=window.__STRUCTURES154?.rules;if(rules)window.__STRUCTURES154.rules=function(){const c=rules.apply(this,arguments);return{...c,tower:{...c.tower,maxStacks:6}};};
 window.__COMBAT_CONFIG194=Object.freeze({version:194,towerContinuousHeatMax:6,localConfig:()=>window.__EXPANSION.config().structures154.tower.maxStacks});
})();`+'\n'+END;
function patchRuntime(s){if(s.includes(BEGIN)){const a=U.uniqueIndex(s,BEGIN),b=U.uniqueIndex(s,END)+END.length,prior=s.slice(a,b);assert(prior===BLOCK||U.sha256(prior)==='7f4d86f480d25342771ce5155f61eed195933aa25988ac9f1b5a389097b31e85','Known194 integration block');return s.slice(0,a)+BLOCK+s.slice(b);}assert(!s.includes(END));const anchor='\ninitClient23();';U.uniqueIndex(s,anchor);assert(s.includes('const c=window.__EXPANSION.config();'),'Actual offline entry config');return U.syntax(s.replace(anchor,'\n'+BLOCK+'\n'+anchor),'config194-runtime.js');}
function patchConfig(s){const c=JSON.parse(s);c.structureDescription154=description(c.structureDescription154);return JSON.stringify(c);}
module.exports={BEGIN,END,OLD,NEW,BLOCK,description,patchRuntime,patchConfig,assets:()=>[]};
