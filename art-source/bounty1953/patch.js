'use strict';
const assert=require('node:assert/strict'),U=require('../../tools/jian186-patch-utils.cjs'),A=require('../../tools/add-theresis.cjs'),{installBounty1953}=require('./core.js');
const RULES=Object.freeze({base:300,levelStart:6,levelGrowth:10,baseCap:420,minimum:60,assistRatio:.5,assistWindow:10,combatDivisor:3.5,farmDivisor:17.5,freePotential:100,bonusCap:700,deathDebt:.4,debtRecovery:.2,suppressionAt:360,leadPerPlayer:100,leadRatio:.05,displayMinimum:150,displayStep:50});
const BEGIN='/* BOUNTY1953_CORE_BEGIN */',END='/* BOUNTY1953_CORE_END */';
const ANCHORS=[
 ["if(u.kind!=='minion'&&u.epic163!=='baron')this.credit(h,h===killer170?(u.kind==='hero'?Math.max(90,230-35*((u.deathStreak||1)-1)):(u.gold||(u.kind==='tower'?200:24))):8,u);","this.bountyBaseDeathCredit1953(h,killer170,u);",1],
 ["this.credit(killer170,u.gold||24,u);this.emit({type:'lastHit'","this.bountyCredit1953(killer170,u.gold||24,u,'farm');this.emit({type:'lastHit'",1],
 ["if(owner.kind==='hero')this.credit(owner,100,u);","if(owner.kind==='hero')this.bountyCredit1953(owner,100,u,'farm');",1],
 ['shutdown:victimRun>=3','shutdown:e.bounty1953?e.bounty1953.bonus>=150:victimRun>=3',2]
];
function block(){return BEGIN+'\n('+installBounty1953.toString()+')(Match,'+JSON.stringify(RULES)+');\n'+END;}
function stripCore(s){if(s.includes(BEGIN)){const a=U.uniqueIndex(s,BEGIN),z=U.uniqueIndex(s,END)+END.length;assert.equal(s[a-1],'\n');assert.equal(s[z],'\n');s=s.slice(0,a-1)+s.slice(z+1);}for(const[a,b,n]of [...ANCHORS].reverse())if(s.includes(b)){assert.equal(s.split(b).length-1,n);s=s.split(b).join(a);}return s;}
function patchCore(source){let s=stripCore(source);for(const[a,b,n]of ANCHORS){assert.equal(s.split(a).length-1,n,'Bounty1953 exact known anchor '+a.slice(0,65));s=s.split(a).join(b);}return s+'\n'+block()+'\n';}
function patchRuntime(source){const r=A.browserCoreRange(source);return U.syntax(source.slice(0,r.bodyStart)+patchCore(source.slice(r.bodyStart,r.bodyEnd))+source.slice(r.bodyEnd),'bounty1953-runtime.js');}
function stripRuntime(source){const r=A.browserCoreRange(source);return source.slice(0,r.bodyStart)+stripCore(source.slice(r.bodyStart,r.bodyEnd))+source.slice(r.bodyEnd);}
module.exports={RULES,BEGIN,END,ANCHORS,block,blockCore:block,patchCore,stripCore,normalizeCore:stripCore,unpatchCore:stripCore,patchRuntime,stripRuntime,assets:()=>[]};
