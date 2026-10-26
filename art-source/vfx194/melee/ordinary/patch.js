'use strict';
const fs=require('node:fs'),path=require('node:path'),assert=require('node:assert/strict'),U=require('../../../../tools/jian186-patch-utils.cjs'),BEGIN='/* MELEE_ORDINARY_NATIVE194_BEGIN */',END='/* MELEE_ORDINARY_NATIVE194_END */';
function once(s,old,next,label){if(s.includes(next)){assert.equal(s.split(next).length,2,'One '+label);return s;}assert.equal(s.split(old).length,2,'Known '+label);return s.replace(old,next);}
function patchRuntime(source){let s=source;assert(s.includes('/* MELEE_NATIVE_VFX194_BEGIN */'));assert(s.includes('function createNativeCustomMaterials194'));
 s=once(s,'if(!g.systems.length){g.root.removeFromParent();NATIVE10.groups.splice(j,1);continue}', 'if(!g.systems.length&&!g.nativeOrdinaryHolders194?.size){g.root.removeFromParent();NATIVE10.groups.splice(j,1);continue}','base empty native group with explicit ordinary holder');
 s=once(s,"if(!NATIVE10.groups.includes(g)||!g.systems.length)chenStop190(g,'finished');","if(!NATIVE10.groups.includes(g)||!g.systems.length&&!g.nativeOrdinaryHolders194?.size)chenStop190(g,'finished');",'Chen own ordinary holder lifetime');
 const read=f=>fs.readFileSync(path.join(__dirname,f),'utf8'),base=fs.readFileSync(path.resolve(__dirname,'../../mudrock/native-materials.js'),'utf8').replace('function createMudrockMaterials194','function createMeleeOrdinaryBaseMaterials194');
 const block=BEGIN+'\n(()=>{\nconst MELEE_SCENE194='+read('runtime-data.json').trim()+';\n'+base+'\n'+read('materials.js')+'\n'+read('scene.js')+'\n'+read('client.js')+'\n})();\n'+END;
 if(s.includes(BEGIN)){const a=U.uniqueIndex(s,BEGIN),b=U.uniqueIndex(s,END)+END.length;s=s.slice(0,a)+block+s.slice(b);}else{const i=U.uniqueIndex(s,'\ninitClient23();');s=s.slice(0,i)+'\n'+block+'\n'+s.slice(i);}return U.syntax(s,'melee-ordinary-native194.js');}
function assets(){return JSON.parse(fs.readFileSync(path.join(__dirname,'runtime-data.json'),'utf8')).assets.map(a=>{const source=path.resolve(__dirname,a.source);return{file:a.file,source,sha256:a.sha256,bytes:fs.statSync(source).size,mime:'image/png'};});}
module.exports={BEGIN,END,patchRuntime,assets};
