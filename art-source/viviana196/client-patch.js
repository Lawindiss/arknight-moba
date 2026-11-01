'use strict';
const fs=require('node:fs'),path=require('node:path'),vm=require('node:vm'),assert=require('node:assert/strict');
const MARKERS=['REGISTER','MODELS','CLIENT'].map(n=>({begin:'/* VIVIANA196_'+n+'_BEGIN */',end:'/* VIVIANA196_'+n+'_END */'}));
const read=name=>fs.readFileSync(path.join(__dirname,name),'utf8');
function unique(source,needle){const at=source.indexOf(needle);assert(at>=0&&source.indexOf(needle,at+needle.length)<0,'Missing/duplicate client anchor '+needle);return at;}
function stripRuntime(source){let out=source;for(const {begin,end}of MARKERS){if(!out.includes(begin)){assert(!out.includes(end),'Orphan '+end);continue;}const a=unique(out,begin),b=unique(out,end)+end.length;assert(out[a-1]==='\n'&&out[b]==='\n','Client block delimiter changed');out=out.slice(0,a-1)+out.slice(b+1);}return out;}
function inject(source,n,code,anchor){const {begin,end}=MARKERS[n],at=unique(source,anchor);return source.slice(0,at)+'\n'+begin+'\n'+code+'\n'+end+'\n'+source.slice(at);}
function url(entry){if(typeof entry==='string')return entry;if(entry?.url)return entry.url;assert(entry?.sha256&&entry?.file,'Missing Viviana asset url/hash');return'assets/'+entry.sha256+path.extname(entry.file).toLowerCase();}
function normalizeAssets(assets){
 const models=Object.fromEntries(['battle','walk'].map(role=>{assert(assets.models?.[role],'Original Viviana '+role+' model required');return[role,Object.fromEntries(['atlas','skel','png'].map(k=>[k,url(assets.models[role][k])]))];}));
 const images=assets.images||{},avatar=assets.avatar||images['avatar/char_4098_vvana_2']||images['avatar/char_4098_vvana'],portrait=assets.portrait||assets.chosenPortrait||images['portrait/char_4098_vvana_2'];
 assert(assets.fx?.effects&&assets.audio?.clips,'Viviana original FX/audio assets required');
 const portraitFraming=assets.portraitFraming||((portrait?.eye&&portrait?.face)?{eye:portrait.eye,face:portrait.face,w:portrait.width,h:portrait.height,deploy:[55.3,24.3,1.05]}:{eye:[94,129],face:90,w:180,h:360,deploy:[51,34,1.02]});
 return{version:196,models,icons:['Q','E','R'].map(k=>url(assets.icons[k])),avatar:url(avatar),portrait:url(portrait),portraitFraming,fx:assets.fx,audio:{...assets.audio,clips:Object.fromEntries(Object.entries(assets.audio.clips).map(([k,v])=>[k,{...v,url:url(v)}]))}};
}
function loadAssets(){return normalizeAssets({...JSON.parse(read('assets/model.json')),...JSON.parse(read('assets/icons.json')),fx:JSON.parse(read('assets/fx.json')),audio:JSON.parse(read('assets/audio.json'))});}
function patchRuntime(source,{hero,assets,externalAssets=false}={}){
 assert(hero?.key==='viviana'&&hero.skills?.length===3&&hero.base,'Authoritative Viviana hero config required');
 const meta=assets?.version===196&&assets?.avatar&&assets?.models?.battle?.atlas?assets:normalizeAssets(assets||loadAssets());
 const h={...hero,key:'viviana',avatar:'viviana',title:hero.title||'烛骑士',battleModel:'viviana196',walkModel:'viviana196Walk',atkAnim:'Attack',atkEnd:1.26666665,atkScale:1,sizeMul:1,barY:8.2,icons:meta.icons,desc:Array.isArray(hero.desc)?hero.desc:[hero.desc||'光影迅捷剑，烛燃影息，微光之触。']};
 let out=stripRuntime(source);
 const assetsSource=externalAssets?'globalThis.__ARK_DATA1954.take("05:ASSETS_VIVIANA196")':JSON.stringify(meta);
 out=inject(out,0,'var ASSETS_VIVIANA196='+assetsSource+';\nHEROES.viviana='+JSON.stringify(h)+';\nAVATARS.viviana=ASSETS_VIVIANA196.avatar;','const MAP_CATALOG17=');
 out=inject(out,1,read('client-models.js'),'const MODEL_HEIGHT153=');
 const block=read('client-state.js')+'\nconst vivianaStyle196=document.createElement("style");vivianaStyle196.id="vivianaStyle196";vivianaStyle196.textContent='+JSON.stringify(read('client-style.css'))+';document.head.append(vivianaStyle196);\nregisterVivianaUi196();\n'+['client-input.js','client-ui.js','client-fx.js','client-audio.js'].map(read).join('\n');
 out=inject(out,2,block,'\ninitClient23();');new vm.Script(out,{filename:'viviana196-client-runtime.js'});
 assert.equal(stripRuntime(out),stripRuntime(source),'Client patch must be exactly reversible');return out;
}
module.exports={patchRuntime,stripRuntime,normalizeAssets,loadAssets,MARKERS};
