'use strict';
const fs=require('node:fs'),path=require('node:path'),assert=require('node:assert/strict'),U=require('../../../tools/jian186-patch-utils.cjs'),A=require('../../../tools/add-theresis.cjs'),S=require('../../minions194/separation.js');
const HEAD='eb25978e59416a2064f6ac17eedd14866fa5f555',BEGIN='/* UPSTREAM_PR6_ADAPTER_BEGIN */',END='/* UPSTREAM_PR6_ADAPTER_END */',read=n=>fs.readFileSync(path.join(__dirname,n),'utf8'),anchors=JSON.parse(read('anchors.json')),body=read('minion-bodies189.js'),meta=`${BEGIN}\nmodule.exports.UpstreamPR6=Object.freeze({head:'${HEAD}',source:'origin/pr-6',scope:'original minion body, target and lane navigation code',bodyCorrectionBudget:4,bodyCorrectionMaxDelta:.1});\n${END}`;
function exact(source,old,next,label){if(source.includes(next)){U.uniqueIndex(source,next,label+' installed');return source;}U.uniqueIndex(source,old,label+' original');return source.replace(old,next);}
function stripMeta(s){if(!s.includes(BEGIN)){assert(!s.includes(END));return s;}const a=U.uniqueIndex(s,BEGIN),b=U.uniqueIndex(s,END)+END.length;assert.equal(s.slice(a,b),meta);assert.equal(s[a-1],'\n');assert.equal(s[b],'\n');return s.slice(0,a-1)+s.slice(b+1);}
function originalLane(s){return Object.values(anchors).find(v=>s.includes(v.laneOld));}
function originalTick(s){return Object.values(anchors).find(v=>s.includes(v.tickOld));}
function patchCore(source){if(source.includes(BEGIN)){
 // An already installed owner may be followed by unrelated 195 modules.
 // Validate its complete retained source and metadata in place, without moving
 // either installed block to the end of the file.
 stripMeta(source);const a=U.uniqueIndex(source,S.PR6),b=U.uniqueIndex(source,'/* MINION_BODIES189_END */')+'/* MINION_BODIES189_END */'.length;assert.equal(source.slice(a,b),body,'Original upstream body solver preserved');assert(Object.values(anchors).some(v=>source.includes(v.tickNew)),'Original upstream minion targeting preserved');assert(Object.values(anchors).some(v=>source.includes(v.laneNew)),'Original upstream lane solver preserved');assert.equal(S.patchCore(source),source,'Exact installed PR6 compatibility block required');return U.syntax(source,'upstream-pr6-installed-core.cjs');
 }let s=stripMeta(source);if(s.includes(S.BEGIN))s=S.unpatchCore(s);if(!s.includes(S.PR6)){
 const t=originalTick(s);assert(t,'Exact PR6 pre-update minionTick170 anchor');s=exact(s,t.tickOld,t.tickNew,'minion target body');const l=originalLane(s);assert(l,'Exact PR6 pre-update lane navigation anchor');s=exact(s,l.laneOld,l.laneNew,'lane navigation');const at=U.uniqueIndex(s,'/* LANE_NAVIGATION176_BEGIN */');s=s.slice(0,at)+body+'\n\n'+s.slice(at);
 }else{const a=U.uniqueIndex(s,S.PR6),b=U.uniqueIndex(s,'/* MINION_BODIES189_END */')+'/* MINION_BODIES189_END */'.length;assert.equal(s.slice(a,b),body,'Original upstream body solver preserved');assert(Object.values(anchors).some(v=>s.includes(v.tickNew)),'Original upstream minion targeting preserved');assert(Object.values(anchors).some(v=>s.includes(v.laneNew)),'Original upstream lane solver preserved');}
 s=S.patchCore(s);return U.syntax(s+'\n'+meta+'\n','upstream-pr6-core.cjs');}
function patchRuntime(source){const r=A.browserCoreRange(source);return U.syntax(source.slice(0,r.bodyStart)+patchCore(source.slice(r.bodyStart,r.bodyEnd))+source.slice(r.bodyEnd),'upstream-pr6-runtime.js');}
// Independent references use this explicit inverse. It removes the PR6 owner,
// never restores 194 steering implicitly, and preserves unrelated adapters.
function unpatchCore(source){let s=stripMeta(source);if(s.includes(S.BEGIN))s=S.unpatchCore(s);const a=U.uniqueIndex(s,S.PR6),end='/* MINION_BODIES189_END */',b=U.uniqueIndex(s,end)+end.length;assert.equal(s.slice(a,b),body);assert.equal(s.slice(b,b+2),'\n\n');s=s.slice(0,a)+s.slice(b+2);const v=anchors.server;s=exact(s,v.laneNew,v.laneOld,'PR6 lane inverse');s=exact(s,v.tickNew,v.tickOld,'PR6 target inverse');return U.syntax(s,'upstream-pr6-original-reference.cjs');}
module.exports={HEAD,BEGIN,END,patchCore,patchRuntime,unpatchCore,assets:()=>[],body,anchors};
