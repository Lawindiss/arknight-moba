'use strict';
const assert=require('node:assert/strict'),U=require('../../tools/jian186-patch-utils.cjs'),A=require('../../tools/add-theresis.cjs');
const RATIO=.2,BEGIN='/* INES_PICKUP195_BEGIN */',END='/* INES_PICKUP195_END */';
const OLD='s.recharge-=cd*.5;',NEXT='s.recharge-=cd*.2;';
function patchCore(s){if(s.includes(NEXT)){U.uniqueIndex(s,NEXT);assert(!s.includes(OLD));return s;}U.uniqueIndex(s,OLD,'Original Ines shared Q pickup refund');return s.replace(OLD,NEXT);}
function rewrite(s){return typeof s==='string'?s.replaceAll('返还半次 Q 充能','返还20%的Q充能冷却').replaceAll('返还半次充能指扣除当前Q回复周期的一半时间','每次拾取扣除当前Q回复周期20%的时间').replaceAll('影哨生命、拾取回血、充能返还与攻击强化保持原效果。','影哨生命、拾取回血与攻击强化保持原效果；拾取返还20%的Q充能冷却。'):s;}
function adaptHero(h){if(!h?.skills?.[2])throw Error('Ines195 actual hero metadata missing');for(const a of h.skills)a.desc=rewrite(a.desc);for(const a of h.talents||[])a.desc=rewrite(a.desc);if(Array.isArray(h.desc))h.desc=h.desc.map(rewrite);h.mechanics149q={...h.mechanics149q,pickupQCooldownRefund195:.2};h.pickupQCooldownRefund195=.2;return h;}
function patchConfig(s){const c=JSON.parse(s);adaptHero(c.heroes.ines);return JSON.stringify(c);}
function block(){return BEGIN+'\n(()=>{\nconst rewrite='+rewrite.toString()+',adaptHero='+adaptHero.toString()+';\nadaptHero(HEROES.ines);const previous=window.__EXPANSION.config;window.__EXPANSION.config=function(){const c=previous.apply(this,arguments);adaptHero(c.heroes.ines);return c;};\n})();\n'+END;}
function patchRuntime(s){const r=A.browserCoreRange(s);let out=s.slice(0,r.bodyStart)+patchCore(s.slice(r.bodyStart,r.bodyEnd))+s.slice(r.bodyEnd);if(out.includes(BEGIN)){const a=U.uniqueIndex(out,BEGIN),b=U.uniqueIndex(out,END)+END.length;out=out.slice(0,a)+block()+out.slice(b);}else{assert(!out.includes(END));const i=U.uniqueIndex(out,'\ninitClient23();');out=out.slice(0,i)+'\n'+block()+'\n'+out.slice(i);}return U.syntax(out,'ines195-client.js');}
module.exports={RATIO,BEGIN,END,OLD,NEXT,rewrite,adaptHero,block,patchCore,patchConfig,patchRuntime,assets:()=>[]};
