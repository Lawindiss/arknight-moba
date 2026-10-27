'use strict';
const fs=require('node:fs'),path=require('node:path'),assert=require('node:assert/strict'),U=require('../../../tools/jian186-patch-utils.cjs'),{compile}=require('./compile.cjs');
const BEGIN='/* MUDROCK_OBSIDIAN194_BEGIN */',END='/* MUDROCK_OBSIDIAN194_END */';
function block(){const {db}=compile();return BEGIN+'\n(function installMudrockObsidian194(){\nconst MUDROCK_NATIVE194='+JSON.stringify(db)+';\n'+['native-materials.js','native-scene.js','native-birth.js','client.js'].map(n=>fs.readFileSync(path.join(__dirname,n),'utf8')).join('\n')+'\n})();\n'+END;}
function patchRuntime(source){assert(source.includes('const mudrockSyncBase1512=lanSync;'),'Original body/audio middleware required');assert(source.includes('window.__NATIVE_FOREGROUND193='),'Native foreground service required');const next=block();let out;if(source.includes(BEGIN)){const a=U.uniqueIndex(source,BEGIN),b=U.uniqueIndex(source,END)+END.length;assert(b>a);out=source.slice(0,a)+next+source.slice(b);}else{assert(!source.includes(END));const i=U.uniqueIndex(source,'\ninitClient23();');out=source.slice(0,i)+'\n'+next+'\n'+source.slice(i);}return U.syntax(out,'mudrock194-runtime.js');}
function assets(){return compile().assets.map(a=>({...a,mime:'image/png',source:path.resolve(__dirname,'../../..',a.path)}));}
module.exports={BEGIN,END,block,patchRuntime,assets,data:()=>compile().db};
