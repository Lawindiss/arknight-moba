'use strict';
const fs=require('node:fs'),path=require('node:path'),assert=require('node:assert/strict'),U=require('../../tools/jian186-patch-utils.cjs');
const BEGIN='/* AMMO_HUD1951_BEGIN */',END='/* AMMO_HUD1951_END */';
function stripRuntime(s){if(!s.includes(BEGIN)){assert(!s.includes(END));return s;}const a=U.uniqueIndex(s,BEGIN),b=U.uniqueIndex(s,END)+END.length;assert.equal(s[a-1],'\n');assert.equal(s[b],'\n');return s.slice(0,a-1)+s.slice(b+1);}
function patchRuntime(s){s=stripRuntime(s);const anchor='\ninitClient23();',at=U.uniqueIndex(s,anchor),body=BEGIN+'\n(function(){\n'+fs.readFileSync(path.join(__dirname,'client.js'),'utf8')+'\n})();\n'+END;assert(s.indexOf('/* LOGOS195_UI_END */')<at&&s.includes('/* LOGOS195_UI_END */'),'Install after final player HUD owners');return U.syntax(s.slice(0,at)+'\n'+body+'\n'+s.slice(at),'ammo-hud1951-runtime.js');}
module.exports={BEGIN,END,patchRuntime,stripRuntime,assets:()=>[]};
