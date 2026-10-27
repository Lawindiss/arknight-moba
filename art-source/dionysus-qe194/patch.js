'use strict';
const fs=require('node:fs'),path=require('node:path'),assert=require('node:assert/strict'),U=require('../../tools/jian186-patch-utils.cjs');
const BEGIN='/* DIONYSUS_QER194_BEGIN */',END='/* DIONYSUS_QER194_END */';
function block(){return BEGIN+'\n(function installDionysusQER194(){\nconst DIONYSUS_QER194_SOURCE='+JSON.stringify(require('./compile.cjs').compile())+';\n'+fs.readFileSync(path.join(__dirname,'client.js'),'utf8')+'\n})();\n'+END;}
function patchRuntime(source){
 const prior=source.includes(BEGIN)?source.slice(0,U.uniqueIndex(source,BEGIN))+source.slice(U.uniqueIndex(source,END)+END.length):source;
 assert(prior.includes('/* SUPPORT_VFX194_END */'),'Install the v1.9.4 Support original renderer before the requested slot rollback');
 U.uniqueIndex(prior,'const cullFactory173=nNewSystem10;');U.uniqueIndex(prior,'NATIVE_CULL173.meshes.add(s.mesh);');
 const next=block();let out;if(source.includes(BEGIN)){const a=U.uniqueIndex(source,BEGIN),b=U.uniqueIndex(source,END)+END.length;assert(b>a);out=source.slice(0,a)+next+source.slice(b);}else{assert(!source.includes(END));const at=U.uniqueIndex(source,'\ninitClient23();');out=source.slice(0,at)+'\n'+next+'\n'+source.slice(at);}
 return U.syntax(out,'dionysus-qer194-runtime.js');
}
module.exports={BEGIN,END,block,patchRuntime,assets:()=>[]};
