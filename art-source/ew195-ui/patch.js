'use strict';
const fs=require('node:fs'),path=require('node:path'),assert=require('node:assert/strict'),U=require('../../tools/jian186-patch-utils.cjs'),A=require('../../tools/add-theresis.cjs');
const BEGIN='/* EW195_UI_BEGIN */',END='/* EW195_UI_END */',FORMAT_BEGIN='/* EW195_UI_FORMAT_BEGIN */',FORMAT_END='/* EW195_UI_FORMAT_END */';
const read=f=>fs.readFileSync(path.join(__dirname,f),'utf8');
const hud=fs.readFileSync(path.join(__dirname,'../playerhud194/client.js'),'utf8'),NORMAL=hud.match(/function normalized\(rows\)\{[^\r\n]+/)[0];
const FORMATTED=NORMAL.replace("text=r.kind==='ammo'","text=r.compact195===true&&typeof r.text==='string'?r.text:r.kind==='ammo'").replace("infinite:!!r.infinite};","infinite:!!r.infinite,...(r.compact195===true?{description:String(r.description||r.label||'')}:{})};");
assert.notEqual(FORMATTED,NORMAL);
const OLD_ROWS='function skillRows10(unit){',NEW_ROWS=OLD_ROWS+'if(window.__EW195_UI&&window.__EW195_UI.owns(unit))return window.__EW195_UI.rows(unit);';
const OLD_DESCRIPTION="description=r.label+' '+r.text",NEW_DESCRIPTION="description=r.description||r.label+' '+r.text";
function block(){return BEGIN+'\n(function(){\n'+read('model.js')+'\nconst css=document.createElement("style");css.id="ew195UIStyle";css.textContent='+JSON.stringify(read('style.css'))+';document.head.append(css);\n'+read('client.js')+'\n})();\n'+END;}
function replace(s,old,next){assert.equal(s.split(old).length,2,'Exact EW UI anchor '+old.slice(0,70));return s.replace(old,next);}
function stripRuntime(source){let out=source;if(out.includes(BEGIN)){const a=U.uniqueIndex(out,BEGIN),b=U.uniqueIndex(out,END)+END.length;assert.equal(out[a-1],'\n');assert.equal(out[b],'\n');out=out.slice(0,a-1)+out.slice(b+1);out=replace(out,NEW_ROWS,OLD_ROWS);if(out.includes(NEW_DESCRIPTION))out=replace(out,NEW_DESCRIPTION,OLD_DESCRIPTION);else U.uniqueIndex(out,OLD_DESCRIPTION,'Parent HUD may have been freshly rebuilt');if(out.includes(FORMAT_BEGIN)){const c=U.uniqueIndex(out,FORMAT_BEGIN),d=U.uniqueIndex(out,FORMAT_END)+FORMAT_END.length;out=out.slice(0,c)+NORMAL+out.slice(d);}else U.uniqueIndex(out,NORMAL,'Parent HUD may have restored its original formatter');}return out;}
function patchRuntime(source){const range=A.browserCoreRange(source),core=source.slice(range.bodyStart,range.bodyEnd);let out=source;const own=block();
 if(out.includes(BEGIN)){const a=U.uniqueIndex(out,BEGIN),b=U.uniqueIndex(out,END)+END.length;out=out.slice(0,a)+own+out.slice(b);}else{const at=U.uniqueIndex(out,'\ninitClient23();');out=out.slice(0,at)+'\n'+own+'\n'+out.slice(at);}
 if(out.includes(NEW_ROWS))U.uniqueIndex(out,NEW_ROWS);else out=replace(out,OLD_ROWS,NEW_ROWS);
 if(out.includes(NEW_DESCRIPTION))U.uniqueIndex(out,NEW_DESCRIPTION);else out=replace(out,OLD_DESCRIPTION,NEW_DESCRIPTION);
 if(out.includes(FORMAT_BEGIN)){const a=U.uniqueIndex(out,FORMAT_BEGIN),b=U.uniqueIndex(out,FORMAT_END)+FORMAT_END.length;out=out.slice(0,a)+FORMAT_BEGIN+FORMATTED+FORMAT_END+out.slice(b);}else out=replace(out,NORMAL,FORMAT_BEGIN+FORMATTED+FORMAT_END);
 const next=A.browserCoreRange(out);assert.equal(out.slice(next.bodyStart,next.bodyEnd),core,'EW UI must never change embedded combat rules');return U.syntax(out,'ew195-ui-runtime.js');} 
module.exports={BEGIN,END,FORMAT_BEGIN,FORMAT_END,NORMAL,FORMATTED,block,stripRuntime,patchRuntime,assets:()=>[]};
