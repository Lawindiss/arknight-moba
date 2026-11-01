'use strict';
const fs=require('node:fs'),path=require('node:path'),assert=require('node:assert/strict');
const U=require('../../tools/jian186-patch-utils.cjs'),A=require('../../tools/add-theresis.cjs');
const SPEC=JSON.parse(fs.readFileSync(path.join(__dirname,'spec.json'),'utf8'));
const BEGIN='/* VIVIANA196_CORE_BEGIN */',END='/* VIVIANA196_CORE_END */';
const ANCHORS=[
 ["top:['gladiia','ulpian','hsguma','mudrock','surtr','zuole','chen','nearl2']","top:['gladiia','ulpian','hsguma','mudrock','surtr','zuole','chen','nearl2','viviana']"],
 ["jungle:['texas2','gladiia','ines','mlynar','ascln','bagpipe','zuole','chen']","jungle:['texas2','gladiia','ines','mlynar','ascln','bagpipe','zuole','chen','viviana']"],
 ["if(p.hero==='surtr')return this.surtrCast170(p,i,point);","if(p.hero==='viviana'&&this.vivianaSkill196)return this.vivianaSkill196(p,i,point);if(p.hero==='surtr')return this.surtrCast170(p,i,point);"],
 ["if(p.hero==='wisdel'&&this.ewAttack195)return this.ewAttack195(p,u);","if(p.hero==='viviana'&&this.vivianaEActive196?.(p,u))return this.vivianaEAttack196(p,u);if(p.hero==='wisdel'&&this.ewAttack195)return this.ewAttack195(p,u);","if(p.hero==='viviana'&&this.vivianaEActive196?.(p))return this.vivianaEAttack196(p,u);if(p.hero==='wisdel'&&this.ewAttack195)return this.ewAttack195(p,u);"],
 ["absorbed171+=theresisAbsorbed;if(u.shield>0)","absorbed171+=theresisAbsorbed;const vivianaAbsorbed196=this.vivianaAbsorb196?.(p,u,dmg)||0;dmg-=vivianaAbsorbed196;absorbed171+=vivianaAbsorbed196;if(u.shield>0)"]
];
function stripCore(source){let s=source;if(s.includes(BEGIN)||s.includes(END)){const a=U.uniqueIndex(s,BEGIN),b=U.uniqueIndex(s,END)+END.length;assert(s[a-1]==='\n'&&s[b]==='\n','Known Viviana block boundary');s=s.slice(0,a-1)+s.slice(b+1);}for(const[old,next,previous]of ANCHORS){if(previous&&s.includes(previous)){U.uniqueIndex(s,previous);s=s.replace(previous,old);}if(s.includes(next)){U.uniqueIndex(s,next);s=s.replace(next,old);}else U.uniqueIndex(s,old);}return s;}
function blockCore(){const{installViviana196}=require('./core.js');return BEGIN+'\n('+installViviana196.toString()+')(Match,'+JSON.stringify(SPEC)+',SYSTEMS);\n'+END;}
function patchCore(source){let s=stripCore(source);for(const[old,next]of ANCHORS){U.uniqueIndex(s,old);s=s.replace(old,next);}s+='\n'+blockCore()+'\n';return U.syntax(s,'viviana196-core.cjs');}
function mapBody(source,transform){const r=A.browserCoreRange(source);return source.slice(0,r.bodyStart)+transform(source.slice(r.bodyStart,r.bodyEnd))+source.slice(r.bodyEnd);}
function patchRuntime(source){return mapBody(source,patchCore);}
function stripRuntime(source){return mapBody(source,stripCore);}
module.exports={SPEC,BEGIN,END,ANCHORS,blockCore,patchCore,stripCore,patchRuntime,stripRuntime};
