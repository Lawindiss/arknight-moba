'use strict';
const fs=require('node:fs'),path=require('node:path'),U=require('./jian186-patch-utils.cjs'),W=require('./patch-walk-attack188.cjs');
const root=path.resolve(__dirname,'..'),BEGIN='/* ATTACK_TARGETING199_BEGIN */',END='/* ATTACK_TARGETING199_END */';
const OLD_SUMMON="if(s.alive&&valid(this,s)&&u.alive&&u.team!==p.team&&dist(u,s.eyjaSlot159F===1?s:p)<=p.range&&this.visible(p.team,u))this.damage(p,u,s.ad,true,false,s.eyjaSlot159F||0);";
const NEW_SUMMON="if(s.alive&&valid(this,s)&&u.alive&&u.team!==p.team&&!this.schwarzUntargetable149m?.(u))this.damage(p,u,s.ad,true,false,s.eyjaSlot159F||0);";
const OLD_REMOTE='lanApi("command",c).catch(e=>lanNotice(e.message))',NEW_REMOTE='return lanApi("command",c).catch(e=>{lanNotice(e.message);return {accepted:false};})';
const OLD_LOCAL='local23.intent(LAN.id,c);syncLocal23();return;',NEW_LOCAL='const accepted=local23.intent(LAN.id,c);syncLocal23();return accepted;';
// A released targeted shot belongs to this life, not to the next input/skill.
// Apply these exact same substitutions to the server and embedded client core.
const SHARED=[
 [OLD_SUMMON,NEW_SUMMON],
 ['const attackSeq=s.attackSeq||0,proc38=', 'const attackLife199=p.deaths||0,proc38='],
 ['if(!v.alive||!p.alive||(s.attackSeq||0)!==attackSeq)return;', 'if(!v.alive||!p.alive||(p.deaths||0)!==attackLife199)return;'],
 ['const ad=p.ad,seq=this.state23(p).attackSeq||0,empowered=!!p.buffs.ines1', 'const ad=p.ad,attackLife199=p.deaths||0,empowered=!!p.buffs.ines1'],
 ['if(!p.alive||!u.alive||(this.state23(p).attackSeq||0)!==seq)return;const hp=u.hp,shield=u.shield||0;p.basic23=true;', 'if(!p.alive||!u.alive||(p.deaths||0)!==attackLife199)return;const hp=u.hp,shield=u.shield||0;p.basic23=true;'],
 ['if(!p.alive||!u.alive||s.life!==version||(this.state23(p).attackSeq||0)!==seq)return;', 'if(!p.alive||!u.alive||s.life!==version)return;'],
 ['const seq=this.state23(p).attackSeq||0;this.pending13.push({at:this.t+(mode===', 'this.pending13.push({at:this.t+(mode===']
];
function replaceKnown(source,old,next){if(source.includes(old)){U.uniqueIndex(source,old);return source.replace(old,next);}U.uniqueIndex(source,next);return source;}
function shared(source){for(const [old,next] of SHARED)source=replaceKnown(source,old,next);return source;}
function buildRuntime(source,core){
 let out=shared(W.buildRuntime(source,core));out=replaceKnown(out,OLD_REMOTE,NEW_REMOTE);out=replaceKnown(out,OLD_LOCAL,NEW_LOCAL);
 const block=fs.readFileSync(path.join(root,'art-source/combat199/targeting.js'),'utf8').trimEnd();
 if(out.includes(BEGIN)){const a=U.uniqueIndex(out,BEGIN),b=U.uniqueIndex(out,END)+END.length;out=out.slice(0,a)+block+out.slice(b);}else{const anchor='/* TARGETING181_END */',at=U.uniqueIndex(out,anchor)+anchor.length;out=out.slice(0,at)+'\n'+block+out.slice(at);}
 return U.syntax(out,'combat199-runtime.js');
}
function prepare(){const game=path.join(root,'game'),hp=path.join(game,'moba_single.html'),mp=path.join(game,'assets-manifest.json'),html=fs.readFileSync(hp,'utf8'),old=U.linkedRuntime(html),out=buildRuntime(fs.readFileSync(path.join(game,'assets',old),'utf8'),fs.readFileSync(path.join(game,'lan-core.cjs'),'utf8')),hash=U.sha256(out),name='runtime-05-'+hash.slice(0,20)+'.js',manifest=fs.readFileSync(mp,'utf8'),entry=JSON.parse(manifest)[old],before=JSON.stringify(old)+':'+JSON.stringify(entry),after=JSON.stringify(name)+':'+JSON.stringify({...entry,bytes:Buffer.byteLength(out)});if(!manifest.includes(before))throw Error('Manifest entry mismatch');return {runtime:name,hash,changes:[[path.join(game,'assets',name),out],[hp,html.replaceAll(old,name)],[mp,manifest.replace(before,after)]],removals:old===name?[]:[path.join(game,'assets',old)]};}
if(require.main===module){const cp=path.join(root,'game/lan-core.cjs'),core=shared(fs.readFileSync(cp,'utf8'));U.syntax(core,'combat199-core.cjs');const plan=prepare();if(process.argv.includes('--apply'))U.commitFiles([[cp,core],...plan.changes],plan.removals);console.log(JSON.stringify({applied:process.argv.includes('--apply'),runtime:plan.runtime,hash:plan.hash}));}
module.exports={buildRuntime,prepare,BEGIN,END};
