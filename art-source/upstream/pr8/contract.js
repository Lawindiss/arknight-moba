'use strict';
const assert=require('node:assert/strict');
const HEAD='65b0fb0f042ceec50f251e93376fe514b87c98ec',BEGIN='/* UPSTREAM_PR8_COMPAT195_BEGIN */',END='/* UPSTREAM_PR8_COMPAT195_END */';
const TUNING=[
 ["const CELL=6.4,MAX_RADIUS=2.4,ALLY_GAP=1.6,PUSH_SPEED=4,PASSES=3", "const CELL=6.4,MAX_RADIUS=2.15,ALLY_GAP=1,PUSH_SPEED=4,PASSES=3"],
 ["const radius=u=>u.role==='harvester'||u.role==='harvester171'||u.harvester171?2.4:u.role==='siege'||u.costElite?2:1.9;", "const radius=u=>u.role==='harvester'||u.role==='harvester171'||u.harvester171?2.15:u.role==='siege'||u.costElite?1.85:1.7;"],
 ["version:'1.9.5-forward-crowd-motion-1',normalRadius:1.9,siegeRadius:2", "version:'2.0.1-compact-lane-bodies-1',normalRadius:1.7,siegeRadius:1.85"]
];
const SHARED=[
 ["if(s.alive&&valid(this,s)&&u.alive&&u.team!==p.team&&dist(u,s.eyjaSlot159F===1?s:p)<=p.range&&this.visible(p.team,u))this.damage(p,u,s.ad,true,false,s.eyjaSlot159F||0);", "if(s.alive&&valid(this,s)&&u.alive&&u.team!==p.team&&!this.schwarzUntargetable149m?.(u))this.damage(p,u,s.ad,true,false,s.eyjaSlot159F||0);"],
 ['const attackSeq=s.attackSeq||0,proc38=', 'const attackLife199=p.deaths||0,proc38='],
 ['if(!v.alive||!p.alive||(s.attackSeq||0)!==attackSeq)return;', 'if(!v.alive||!p.alive||(p.deaths||0)!==attackLife199)return;'],
 ['const ad=p.ad,seq=this.state23(p).attackSeq||0,empowered=!!p.buffs.ines1', 'const ad=p.ad,attackLife199=p.deaths||0,empowered=!!p.buffs.ines1'],
 ['if(!p.alive||!u.alive||(this.state23(p).attackSeq||0)!==seq)return;const hp=u.hp,shield=u.shield||0;p.basic23=true;', 'if(!p.alive||!u.alive||(p.deaths||0)!==attackLife199)return;const hp=u.hp,shield=u.shield||0;p.basic23=true;'],
 ['if(!p.alive||!u.alive||s.life!==version||(this.state23(p).attackSeq||0)!==seq)return;', 'if(!p.alive||!u.alive||s.life!==version)return;'],
 ['const seq=this.state23(p).attackSeq||0;this.pending13.push({at:this.t+(mode===', 'this.pending13.push({at:this.t+(mode===']
];
const EW_FOG=["if(!alive(m,p,q.life)||q.source!==p&&!shadowValid(m,q.source)||!u.alive||!m.visible(p.team,u)){q.alive=false;continue;}","if(!alive(m,p,q.life)||q.source!==p&&!shadowValid(m,q.source)||!u.alive){q.alive=false;continue;}/* PR8_RELEASED_EW_BASIC195 */"];
const count=(s,x)=>s.split(x).length-1;
function compact(source){return source.includes(BEGIN)&&source.includes(END)&&source.includes("head:'"+HEAD+"'");}
function restoreBody(body,source){if(!body.includes(TUNING[0][1]))return body;assert(compact(source),'Compact body requires explicit PR8 source identity');for(const[old,next]of TUNING){assert.equal(count(body,next),1,'Exact PR8 body tuning');assert.equal(count(body,old),0,'No mixed PR6/PR8 body');body=body.replace(next,old);}return body;}
function knownCompact(source){if(!compact(source))return false;const a=source.indexOf('/* MINION_BODIES189_BEGIN */'),b=source.indexOf('/* MINION_BODIES189_END */')+'/* MINION_BODIES189_END */'.length;assert(a>=0&&b>a);restoreBody(source.slice(a,b),source);return true;}
module.exports={HEAD,BEGIN,END,TUNING,SHARED,EW_FOG,compact,restoreBody,knownCompact};
