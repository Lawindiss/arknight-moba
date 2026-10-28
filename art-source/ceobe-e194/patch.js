'use strict';
const assert=require('node:assert/strict'),U=require('../../tools/jian186-patch-utils.cjs'),A=require('../../tools/add-theresis.cjs');
const BEGIN='/* CEOBE_E194_BEGIN */',END='/* CEOBE_E194_END */',CORE_BEGIN='/* CEOBE_E194_CORE_BEGIN */',CORE_END='/* CEOBE_E194_CORE_END */';
const DESCRIPTION='进入8秒投刀状态，施放时按当前攻速倍率装填弹药：floor(10×当前攻速/基础攻速)，至少10发、最多20发；+50%攻速15发，+100%攻速20发。弹匣上限施放时锁定，期间攻速变化仅影响射速，不补弹。移速提高15%，本人直接伤害提高15%；基础攻击间隔0.20秒，受攻速影响但不低于0.12秒。实际发射才耗弹，空挥不消耗。持续结束或弹药耗尽后开始冷却22/21/20/19/18秒；炎国字汇仅返还一次、最多6发，剩余弹药不超过本次弹匣上限、时间不延长。法力65。每发飞刀造成100%攻击力+35%源石技艺强度的源石技艺伤害，再乘15%直接伤害增益。';
const helper=CORE_BEGIN+`
 // The existing hot-knife cadence uses exactly this live AS / level-1 base AS basis.
 P.ceobeAmmo194=function(p){const base=Number(this.base149k(p).as)||.76,ratio=Math.max(0,Number(p.as)||0)/Math.max(.05,base);return Math.max(10,Math.min(20,Math.floor(10*ratio+1e-9)));};
`+CORE_END;
function patchCore(source){
 const start=U.uniqueIndex(source,'function installCeobe149w(Match){'),tail=U.uniqueIndex(source,'installCeobe149w(Match);')+'installCeobe149w(Match);'.length;
 let body=source.slice(start,tail);
 if(body.includes(CORE_BEGIN)){assert(body.includes(helper),'Unexpected Ceobe E194 helper');assert(body.includes('charges:castMax,maxCharges:castMax,castMax194:castMax'));assert(body.includes('maxAmmo:active?.maxCharges??p.ceobeLastMax194??this.ceobeAmmo194(p)'));return source;}
 function once(a,b){assert.equal(body.split(a).length,2,'Ceobe E source anchor '+a);body=body.replace(a,b);}
 once(" const rank=(p,i)=>",helper+"\n const rank=(p,i)=>");
 once("P.endCeobe149w=function(p,reason='cancel'){if(!p.buffs.ceobe1)return false;delete p.buffs.ceobe1;","P.endCeobe149w=function(p,reason='cancel'){if(!p.buffs.ceobe1)return false;const castMax=p.buffs.ceobe1.maxCharges;delete p.buffs.ceobe1;");
 once('active:false,ammo:0,max:spec(this).e.ammo,duration:0','active:false,ammo:0,max:castMax,duration:0');
 once('if(i===1){const b=p.buffs.ceobe1={t:s.e.duration,duration:s.e.duration,slot:1,charges:s.e.ammo,maxCharges:s.e.ammo};this.beginAmmo149m(p,1,b,s.e.ammo);',
  'if(i===1){const castMax=this.ceobeAmmo194(p);p.ceobeLastMax194=castMax;const b=p.buffs.ceobe1={t:s.e.duration,duration:s.e.duration,slot:1,charges:castMax,maxCharges:castMax,castMax194:castMax};this.beginAmmo149m(p,1,b,castMax);');
 once('active:true,ammo:s.e.ammo,max:s.e.ammo,duration:s.e.duration','active:true,ammo:castMax,max:castMax,duration:s.e.duration');
 once('flight,ammo,max:s.e.ammo,width:1','flight,ammo,max:b?.maxCharges??p.ceobeLastMax194??this.ceobeAmmo194(p),width:1');
 once('ammo:active?.charges||0,maxAmmo:spec(this).e.ammo,active:!!active','ammo:active?.charges||0,maxAmmo:active?.maxCharges??p.ceobeLastMax194??this.ceobeAmmo194(p),active:!!active');
 return U.syntax(source.slice(0,start)+body+source.slice(tail),'ceobe-e194-core.cjs');
}
function updateHero(h){if(!(h?.mechanics149w?.e&&h.skills?.[1]))throw Error('Ceobe E194 hero metadata missing');h.mechanics149w.e.ammo=10;h.mechanics149w.e.ammoCap194=20;h.mechanics149w.e.ammoByCastAttackSpeed194=true;h.skills[1].desc=DESCRIPTION;if(Array.isArray(h.desc))h.desc[2]=DESCRIPTION;return h;}
function patchConfig(input){const string=typeof input==='string',c=string?JSON.parse(input):structuredClone(input);updateHero(c.heroes.ceobe);return string?JSON.stringify(c):c;}
function block(){return BEGIN+'\n(()=>{\nconst updateCeobeE194='+updateHero.toString().replaceAll('DESCRIPTION',JSON.stringify(DESCRIPTION))+';\nupdateCeobeE194(HEROES.ceobe);\nconst priorExpansion194=window.__EXPANSION.config;window.__EXPANSION.config=function(){const c=priorExpansion194.apply(this,arguments);if(c.heroes?.ceobe)updateCeobeE194(c.heroes.ceobe);return c;};\n})();\n'+END;}
function patchRuntime(source){const r=A.browserCoreRange(source),core=patchCore(source.slice(r.bodyStart,r.bodyEnd));let out=source.slice(0,r.bodyStart)+core+source.slice(r.bodyEnd);const next=block();if(out.includes(BEGIN)){const a=U.uniqueIndex(out,BEGIN),b=U.uniqueIndex(out,END)+END.length;out=out.slice(0,a)+next+out.slice(b);}else{assert(!out.includes(END));const at=U.uniqueIndex(out,'\ninitClient23();');out=out.slice(0,at)+'\n'+next+'\n'+out.slice(at);}return U.syntax(out,'ceobe-e194-runtime.js');}
module.exports={BEGIN,END,MARK_BEGIN:BEGIN,MARK_END:END,CORE_BEGIN,CORE_END,DESCRIPTION,block,patchCore,patchRuntime,patchConfig,assets:()=>[]};
