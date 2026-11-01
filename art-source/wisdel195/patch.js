'use strict';
const assert=require('node:assert/strict'),U=require('../../tools/jian186-patch-utils.cjs'),A=require('../../tools/add-theresis.cjs');
const BEGIN='/* WISDEL195_BEGIN */',END='/* WISDEL195_END */',CORE_BEGIN='/* WISDEL195_CORE_BEGIN */',CORE_END='/* WISDEL195_CORE_END */';
const RATIOS={q:[1.8,1.95,2.1,2.25,2.4],e:[1.35,1.45,1.55,1.65,1.75],r:[2.8,3.2,3.6]};
const DESCRIPTIONS=[
 '持续8秒，强化下一次普攻，伤害乘1.8/1.95/2.1/2.25/2.4；主目标再受好礼15%增伤。可与E或R按各自等级乘算叠加，各技能倍率只结算一次；再按Q可提前结束。冷却8/7.6/7.2/6.8/6.4秒，法力35。',
 '持续10秒，普攻伤害乘1.35/1.45/1.55/1.65/1.75，攻击间隔乘0.8；开启时结束R，再按E可提前结束。冷却22/20.9/19.8/18.7/17.6秒，法力70。',
 '持续至6发弹药耗尽或22秒到期；普攻伤害乘2.8/3.2/3.6，主目标再受好礼15%增伤，命中点半径4.5溅射，攻击间隔另加1.5秒。开启时结束E并补1只魂影，最多2只；魂影、余震与装备返弹沿用原规则。再按R可提前结束。冷却48/45.6/43.2秒，法力110。'
];
const old="if(b.wisdel0){n*=1.8;delete b.wisdel0;}if(b.wisdel1){n*=1.35;cd*=.8;}if(b.wisdel2){n*=2.8;cd+=1.5;if(this.consumeAmmo149m(p,2,1,b.wisdel2)<=0)delete b.wisdel2;}";
const ratio=(slot,key)=>JSON.stringify(RATIOS[key])+`[Math.max(0,Math.min(${RATIOS[key].length-1},Math.floor(Number(p.skillLv?.[${slot}])||1)-1))]`;
const replacement=CORE_BEGIN+"if(b.wisdel0){n*="+ratio(0,'q')+";delete b.wisdel0;}if(b.wisdel1){n*="+ratio(1,'e')+";cd*=.8;}if(b.wisdel2){n*="+ratio(2,'r')+";cd+=1.5;if(this.consumeAmmo149m(p,2,1,b.wisdel2)<=0)delete b.wisdel2;}"+CORE_END;
function patchCore(source){if(source.includes(CORE_BEGIN)){U.uniqueIndex(source,CORE_BEGIN);U.uniqueIndex(source,CORE_END);assert(source.includes(replacement),'Unexpected installed W rank source');return source;}const at=U.uniqueIndex(source,old,'Original W attack multipliers');return U.syntax(source.slice(0,at)+replacement+source.slice(at+old.length),'wisdel195-core.cjs');}
function updateHero(h){if(!h?.skills?.[2])throw Error('Actual W skill metadata is required');h.rankDamage195={q:[1.8,1.95,2.1,2.25,2.4],e:[1.35,1.45,1.55,1.65,1.75],r:[2.8,3.2,3.6]};for(let i=0;i<3;i++){h.skills[i].desc=DESCRIPTIONS[i];if(Array.isArray(h.desc))h.desc[i+1]=DESCRIPTIONS[i];}return h;}
function patchConfig(input){const string=typeof input==='string',config=string?JSON.parse(input):structuredClone(input);updateHero(config.heroes.wisdel);return string?JSON.stringify(config):config;}
function block(){return BEGIN+'\n(()=>{\nconst DESCRIPTIONS='+JSON.stringify(DESCRIPTIONS)+';\nconst updateWisdel195='+updateHero.toString()+';\nupdateWisdel195(HEROES.wisdel);\nconst originalExpansion195=window.__EXPANSION.config;window.__EXPANSION.config=function(){const c=originalExpansion195.apply(this,arguments);if(c.heroes?.wisdel)updateWisdel195(c.heroes.wisdel);return c;};\n})();\n'+END;}
function patchRuntime(source){const r=A.browserCoreRange(source);let out=source.slice(0,r.bodyStart)+patchCore(source.slice(r.bodyStart,r.bodyEnd))+source.slice(r.bodyEnd);const client=block();if(out.includes(BEGIN)){const a=U.uniqueIndex(out,BEGIN),b=U.uniqueIndex(out,END)+END.length;out=out.slice(0,a)+client+out.slice(b);}else{assert(!out.includes(END));const a=U.uniqueIndex(out,'\ninitClient23();');out=out.slice(0,a)+'\n'+client+'\n'+out.slice(a);}return U.syntax(out,'wisdel195-runtime.js');}
module.exports={BEGIN,END,MARK_BEGIN:BEGIN,MARK_END:END,CORE_BEGIN,CORE_END,RATIOS,DESCRIPTIONS,block,patchCore,patchConfig,patchRuntime,assets:()=>[]};
