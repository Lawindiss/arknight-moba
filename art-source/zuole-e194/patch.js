'use strict';
const assert=require('node:assert/strict'),U=require('../../tools/jian186-patch-utils.cjs'),A=require('../../tools/add-theresis.cjs');
const RATIOS=Object.freeze([.3,.3375,.375,.4125,.45]),BEGIN='/* ZUOLE_E_BALANCE194_BEGIN */',END='/* ZUOLE_E_BALANCE194_END */';
const OLD='this.shield23(p,p,p.maxHp*.9,8,1);this.stats(p);';
const NEXT='this.shield23(p,p,p.maxHp*'+JSON.stringify(RATIOS)+'[Math.max(0,Math.min(4,(p.skillLv?.[1]||1)-1))],8,1);this.stats(p);';
const description='消耗当前生命的50%，获得最大生命值30%/33.75%/37.5%/41.25%/45%的护盾，随E技能等级成长，持续8秒；期间攻击力额外提高140%（总攻击力为原来的240%），普攻命中后对主目标周围4.5范围内最多3名有效敌人造成物理伤害（含主目标）。冷却21/19.95/18.9/17.85/16.8秒，法力60。';
function patchCore(s){if(s.includes(NEXT)){U.uniqueIndex(s,NEXT);assert(!s.includes(OLD));return s;}U.uniqueIndex(s,OLD,'Known Zuole E shield grant');return s.replace(OLD,NEXT);}
function adapt(c){assert(c?.heroes?.zuole?.mechanicsE154&&c.heroes.zuole.skills?.[1]);const h=c.heroes.zuole;h.mechanicsE154={...h.mechanicsE154,shieldRatio:RATIOS[0],shieldRatios:[...RATIOS]};h.skills[1].desc=description;if(h.desc)h.desc[2]=description;return c;}
function patchConfig(s){return JSON.stringify(adapt(JSON.parse(s)));}
function block(){return BEGIN+'\n(function(){\nconst ratios='+JSON.stringify(RATIOS)+',description='+JSON.stringify(description)+';\nconst h=HEROES.zuole;h.mechanicsE154={...h.mechanicsE154,shieldRatio:ratios[0],shieldRatios:ratios.slice()};h.desc[2]="E "+description;if(h.skills?.[1])h.skills[1].desc=description;\nconst previous=window.__EXPANSION.config;window.__EXPANSION.config=function(){const c=previous.apply(this,arguments),h=c.heroes.zuole;h.mechanicsE154={...h.mechanicsE154,shieldRatio:ratios[0],shieldRatios:ratios.slice()};h.skills[1].desc=description;if(h.desc)h.desc[2]=description;return c;};\n})();\n'+END;}
function patchRuntime(s){const r=A.browserCoreRange(s);let out=s.slice(0,r.bodyStart)+patchCore(s.slice(r.bodyStart,r.bodyEnd))+s.slice(r.bodyEnd);if(out.includes(BEGIN)){const a=U.uniqueIndex(out,BEGIN),b=U.uniqueIndex(out,END)+END.length;out=out.slice(0,a)+block()+out.slice(b);}else{assert(!out.includes(END));const i=U.uniqueIndex(out,'\ninitClient23();');out=out.slice(0,i)+'\n'+block()+'\n'+out.slice(i);}return U.syntax(out,'zuole-e-balance194.js');}
module.exports={RATIOS,BEGIN,END,OLD,NEXT,description,patchCore,patchConfig,patchRuntime,block,assets:()=>[]};
