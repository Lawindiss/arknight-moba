'use strict';
const fs=require('node:fs'),assert=require('node:assert/strict'),U=require('../../tools/jian186-patch-utils.cjs');
const BEGIN='/* REWORK_AUDIO195_BEGIN */',END='/* REWORK_AUDIO195_END */';
function block(){return BEGIN+'\n(()=>{\n'+fs.readFileSync(__dirname+'/client.js','utf8')+'\n})();\n'+END;}
function patchRuntime(s){for(const name of ['const SOUND_MAP37=','function audio37(','function routeSound37(','function updateLoops37(','function stopLoop37(','function resetAudio37('])assert(s.includes(name),'Actual original native audio route required '+name);const b=block();let out;if(s.includes(BEGIN)){const a=U.uniqueIndex(s,BEGIN),z=U.uniqueIndex(s,END)+END.length;out=s.slice(0,a)+b+s.slice(z);}else{assert(!s.includes(END));const a=U.uniqueIndex(s,'\ninitClient23();');out=s.slice(0,a)+'\n'+b+'\n'+s.slice(a);}return U.syntax(out,'rework-audio195.js');}
module.exports={BEGIN,END,MARK_BEGIN:BEGIN,MARK_END:END,block,patchRuntime,assets:()=>[]};
