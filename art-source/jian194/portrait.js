'use strict';
// Independent presentation-only registration. Never writes game/ or rewrites
// the 186/193 gameplay, model, animation, availability, or native VFX blocks.
const fs=require('node:fs'),path=require('node:path'),assert=require('node:assert/strict'),U=require('../../tools/jian186-patch-utils.cjs');
const metadata=require('./portrait-assets.json'),BEGIN='/* JIAN194_PORTRAIT_BEGIN */',END='/* JIAN194_PORTRAIT_END */';
const row=role=>{const rows=metadata.files.filter(a=>a.role===role);assert.equal(rows.length,1);return rows[0];},portrait=row('portrait'),avatar=row('avatar');
const BLOCK=BEGIN+'\n'+String.raw`(function installJianPortrait194(){
 const avatar=${JSON.stringify(avatar.url)},portrait=${JSON.stringify(portrait.url)},meta=${JSON.stringify(metadata.avatarMeta)};
 const a=ASSETS_JIAN186.heroes.jian,h=HEROES.jian;
 a.avatar=avatar;a.portrait=portrait;a.portraitMeta={...meta};
 AVATARS.jian=avatar;OFFICIAL_AVATARS1511.jian=avatar;
 PORTRAITS19.jian={...meta,src:avatar};
 const presentation={...(DRAFT_PRESENTATION149V.heroes.jian||{}),portrait,portraitPosition:${JSON.stringify(metadata.draftPortraitPosition)},portraitOpacity:.55,elite:0,skin:null};
 DRAFT_PRESENTATION149V.heroes.jian=presentation;a.presentation=presentation;
 h.avatar='jian';h.portrait=portrait;h.portraitMeta={...meta};h.presentation=presentation;
 DEPLOY_FOCAL164.jian=${JSON.stringify(metadata.deploymentFocal)};
 window.__JIAN_PORTRAIT194=Object.freeze({version:194,avatar,portrait,width:1532,height:1532,crop:${JSON.stringify(metadata.crop.avatarSourcePixels)}});
})();`+'\n'+END+'\n';
function strip(source){const a=source.indexOf(BEGIN);if(a<0){assert(!source.includes(END),'Incomplete Jian portrait marker');return source;}assert.equal(source.split(BEGIN).length,2,'Unique Jian portrait begin');const b=U.uniqueIndex(source,END)+END.length;assert(b>a,'Ordered portrait markers');assert.equal(source.slice(a,b+1),BLOCK,'Unknown existing Jian194 portrait registration');return source.slice(0,a)+source.slice(b+1);}
function patchRuntime(source){assert.equal(typeof source,'string');const present=source.includes(BEGIN),base=strip(source),anchor='\ninitClient23();';U.uniqueIndex(base,anchor,'Client initialization anchor');for(const key of ['var ASSETS_JIAN186=','const PORTRAITS19=','const DRAFT_PRESENTATION149V=','const DEPLOY_FOCAL164='])assert(base.indexOf(key)>=0&&base.indexOf(key)<base.indexOf(anchor),'Jian portrait dependencies initialized before client '+key);if(present){assert(source.indexOf(END)<source.indexOf(anchor),'Portrait registration must precede client initialization');return source;}return U.syntax(base.replace(anchor,'\n'+BLOCK+'initClient23();'),'jian194-portrait-runtime.js');}
function assets(){return metadata.files.map(a=>{const source=path.join(__dirname,a.file),bytes=fs.readFileSync(source);assert.equal(bytes.length,a.bytes);assert.equal(U.sha256(bytes),a.sha256);return {...a,source};});}
module.exports={BEGIN,END,BLOCK,metadata,avatar,portrait,patchRuntime,strip,assets};
