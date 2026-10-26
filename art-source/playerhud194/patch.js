'use strict';
const fs=require('fs'),path=require('path'),assert=require('assert/strict'),U=require('../../tools/jian186-patch-utils.cjs');
const BEGIN='/* PLAYERHUD194_BEGIN */',END='/* PLAYERHUD194_END */';
const OLD='champMana,stats.maxMp,shieldHp,0,0,null,skillRows10());if(MAP.layout!=="ark-three-lane")';
const NEW='champMana,stats.maxMp,shieldHp,0,0,null,window.__PLAYERHUD194.overhead(skillRows10()));if(MAP.layout!=="ark-three-lane")';
function patchRuntime(source){let out=source;const old=out.split(OLD).length-1,installed=out.split(NEW).length-1;assert(old===1&&installed===0||old===0&&installed===1,'Exactly the local player skill-row argument must match');if(old)out=out.replace(OLD,NEW);const css=fs.readFileSync(path.join(__dirname,'style.css'),'utf8'),client=fs.readFileSync(path.join(__dirname,'client.js'),'utf8'),block=BEGIN+'\n(function(){\nconst playerHudCSS194='+JSON.stringify(css)+';\n'+client+'\n})();\n'+END;if(out.includes(BEGIN)){const a=U.uniqueIndex(out,BEGIN),b=U.uniqueIndex(out,END)+END.length;assert(b>a);out=out.slice(0,a)+block+out.slice(b);}else{assert(!out.includes(END));const anchor='\ninitClient23();';U.uniqueIndex(out,anchor);out=out.replace(anchor,'\n'+block+'\n'+anchor);}return U.syntax(out,'playerhud194-runtime.js');}
module.exports={BEGIN,END,OLD,NEW,patchRuntime,assets:()=>[]};
