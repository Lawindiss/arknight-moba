'use strict';
// Native vector art, authored for the existing square skill-image system.
// No external raster, font, filter, script, or image dependency is embedded.
const fs=require('fs'),path=require('path'),crypto=require('crypto');
const dir=__dirname,sha=b=>crypto.createHash('sha256').update(b).digest('hex');
const names={flash:'闪现',ignite:'引燃',heal:'治疗',ghost:'疾跑',barrier:'屏障',exhaust:'虚弱',smite:'惩戒',restore:'恢复',recall:'回城'};
const palette={flash:['#fff4c3','#eabb50','#a36324'],ignite:['#ffe8b1','#f27535','#952a25'],heal:['#d7fff0','#62d3ac','#23776b'],ghost:['#d0f5ff','#5bbfd9','#22587d'],barrier:['#dbeeff','#729ecf','#294775'],exhaust:['#eee0ff','#a98bd5','#51416e'],smite:['#fff5dc','#d5bb7a','#756044'],restore:['#e3f1d8','#a1caa1','#416e5d'],recall:['#dff8f6','#80c5cd','#35626c']};
const art={
flash:`<path d="M77 12 30 69h27l-9 47 53-66H74Z" fill="#030d12" stroke="#030d12" stroke-width="9" transform="translate(0 4)"/>
<path d="M77 12 30 69h27l-9 47 53-66H74Z" fill="url(#metal)" stroke="#bfa15d" stroke-width="2"/>
<path d="m77 12-9 43H40l-10 14h27l-9 47 18-50 35-16H74Z" fill="url(#facet)"/>
<path d="m77 15-8 38H42M58 69l-7 37" fill="none" stroke="#fff8db" stroke-width="2.5"/>
<path d="m18 51 22-5-13 13H13Zm73 34 22-6-16 15H85Z" fill="#d5a84d"/><path d="m17 71 18-1m55-38 19-3" stroke="#e6cf92" stroke-width="2"/>
<path d="m87 19 4-7 2 7 6 3-7 2-3 6-1-7-6-1Z" fill="#f7e8bc"/>`,
ignite:`<path d="M68 12c-2 24 24 33 32 53 12 30-8 49-34 50-27 0-46-17-42-41 2-14 11-28 22-39-2 18 0 26 7 30 11-14 15-33 15-53Z" fill="#070d12" stroke="#070d12" stroke-width="8" transform="translate(0 3)"/>
<path d="M68 12c-2 24 24 33 32 53 12 30-8 49-34 50-27 0-46-17-42-41 2-14 11-28 22-39-2 18 0 26 7 30 11-14 15-33 15-53Z" fill="url(#metal)" stroke="#e4aa6d" stroke-width="2"/>
<path d="M69 25c8 27 26 32 25 56-1 14-11 25-22 28 9-16 4-26-3-35-4 12-15 20-12 33-18-7-25-20-17-38 3 12 10 15 16 12 1-16 17-27 13-56Z" fill="#ea6335"/>
<path d="M68 61c2 15 17 21 15 34-2 11-10 17-19 17-12-2-19-10-17-20 1-7 7-14 12-20-2 9-1 15 3 18 7-7 7-17 6-29Z" fill="url(#core)"/>
<path d="m31 35 3-8 3 8-3 7Zm64 9 4-8 2 8-3 5Z" fill="#edb56a"/>`,
heal:`<path d="M51 20h27v28h28v29H78v30H50V77H22V49h29Z" fill="#041014" stroke="#041014" stroke-width="9" transform="translate(0 3)"/>
<path d="M51 20h27v28h28v29H78v30H50V77H22V49h29Z" fill="url(#metal)" stroke="#8ebfa4" stroke-width="2"/>
<path d="M57 26h15v29h28v15H71v31H57V70H28V55h29Z" fill="url(#core)"/>
<path d="M51 20h27l-6 6H57v29H28l-6-6h29Zm-1 57 7-7v31l-7 6Z" fill="#e9fff1" opacity=".9"/>
<path d="M14 81c0 17 13 29 30 31-6-13-17-15-30-31Zm100 0c0 17-13 29-30 31 6-13 17-15 30-31Z" fill="#598f79"/><path d="m25 92 12 12m66-12-12 12" stroke="#abc2a1" stroke-width="2"/>
<path d="m29 25 3-7 3 7-3 7Zm65 0 3-7 3 7-3 7Z" fill="#d4eed5"/>`,
ghost:`<path d="m62 25 30 6-13 24-1 20 24 13-1 15H48L31 91l9-21 16-18Z" fill="#040f16" stroke="#040f16" stroke-width="9" transform="translate(0 3)"/>
<path d="m62 25 30 6-13 24-1 20 24 13-1 15H48L31 91l9-21 16-18Z" fill="url(#metal)" stroke="#9abac1" stroke-width="2"/>
<path d="m63 28 21 6-17 27-4 21 28 11H49l-8-7 10-19Z" fill="url(#facet)"/>
<path d="m75 39 7 2-10 17-8-2Zm-12 25 10 2-2 9-10-2ZM40 91l12 7h48v6H48l-17-13Z" fill="#dce9d9"/>
<path d="m12 49 31-4-12 13H9Zm2 20 23-3-8 11H10Zm-1 20 12-1 5 9H11Z" fill="#58b8cf"/>
<path d="m95 16 12 11-12 10 3-10Z" fill="#c7a869"/><path d="M54 113h48" stroke="#6aa7b5" stroke-width="2"/>`,
barrier:`<path d="m64 13 40 16v34c0 25-18 42-40 54-22-12-40-29-40-54V29Z" fill="#040f16" stroke="#040f16" stroke-width="9" transform="translate(0 2)"/>
<path d="m64 13 40 16v34c0 25-18 42-40 54-22-12-40-29-40-54V29Z" fill="url(#rim)" stroke="#cab581" stroke-width="2"/>
<path d="m64 23 31 12v28c0 20-14 35-31 45-17-10-31-25-31-45V35Z" fill="url(#metal)" stroke="#122f44" stroke-width="3"/>
<path d="m64 25-2 78c-14-9-25-23-25-40V39Z" fill="#abd4e4" opacity=".4"/>
<path d="m64 37 14 24-14 34-14-34Z" fill="#d4bc7c" stroke="#e4d9b4" stroke-width="1.5"/><path d="m64 40 2 22-2 28-8-28Z" fill="#f7f0d9"/><path d="m49 61 15-5 15 5-15 5Z" fill="#f0dfb6"/>
<path d="m33 34 31-12 30 12M28 62c1 21 16 39 35 50" fill="none" stroke="#f0e0b6" stroke-width="2"/>`,
exhaust:`<path d="M27 25 47 14l19 18-12 20-10-1-7-13-9 5 8 17 13 6-5 17-20-9-13-28Zm73 77L80 114 61 96l12-20 10 1 7 13 9-5-8-17-13-6 5-17 20 9 13 28Z" fill="#070c15" stroke="#070c15" stroke-width="8"/>
<path d="M27 25 47 14l19 18-12 20-10-1-7-13-9 5 8 17 13 6-5 17-20-9-13-28Zm73 77L80 114 61 96l12-20 10 1 7 13 9-5-8-17-13-6 5-17 20 9 13 28Z" fill="url(#metal)" stroke="#b7a7cb" stroke-width="2"/>
<path d="m47 17 15 16-8 14-6-2 7-11-12-12-16 9-11 16-3-1 14-19Zm33 94-15-16 8-14 6 2-7 11 12 12 16-9 11-16 3 1-14 19Z" fill="#eadff1"/>
<path d="m61 39 13 16-3 14 10 13-19 17-11-18 3-14-11-11Z" fill="#151a28" stroke="#8a739e" stroke-width="2"/><path d="m62 47 5 13-4 9 7 12-7 7-6-10 4-12-8-10Z" fill="#ae8cd3"/>
<path d="m17 91 14-4-5 12Zm80-72 14 1-10 9Z" fill="#a88ac6"/>`,
smite:`<path d="M61 12H69L72 32L91 40L87 49L77 46L73 94L64 117L53 94L52 46L41 49L37 40L57 32Z" fill="#060e13" stroke="#060e13" stroke-width="9" transform="translate(0 2)"/>
<path d="M61 12H69L72 32L91 40L87 49L77 46L73 94L64 117L53 94L52 46L41 49L37 40L57 32Z" fill="url(#rim)" stroke="#a99464" stroke-width="2"/>
<path d="M53 46H77L73 94L64 117L53 94Z" fill="url(#metal)"/><path d="M64 47H74L69 94L64 110L58 94Z" fill="#fff8e6"/><path d="m58 35 12-1 2 5-16 1Z" fill="#efe5c7"/>
<path d="m27 65 9 20-16-4 22 18-1 11 18-10-6-8-13-2Zm71-3-8 19 16-4-22 20 2 11-17-8 6-9 12-4Z" fill="#b59b60"/>
<path d="m22 54 15 8m64-10-14 9" stroke="#e0d4ad" stroke-width="2"/>`,
restore:`<path d="M48 16h32v16l-5 7v11l17 23v29c0 10-14 13-28 13s-28-3-28-13V73l17-23V39l-5-7Z" fill="#041015" stroke="#041015" stroke-width="9" transform="translate(0 2)"/>
<path d="M48 16h32v16l-5 7v11l17 23v29c0 10-14 13-28 13s-28-3-28-13V73l17-23V39l-5-7Z" fill="url(#metal)" stroke="#8eac96" stroke-width="2"/>
<path d="M53 40h22v12l12 23v26c0 6-11 9-23 9s-23-3-23-9V75l12-23Z" fill="#173b3e"/>
<path d="M42 76c15-7 30 7 44 0v24c0 5-10 7-22 7s-22-2-22-7Z" fill="url(#core)"/><path d="M43 76c14-6 29 6 42 0" fill="none" stroke="#d0e6b7" stroke-width="2"/>
<path d="M48 16h32v12H48Z" fill="url(#rim)"/><path d="M52 19h24M53 33h22M59 45l-9 25" fill="none" stroke="#eaf3df" stroke-width="2"/>
<path d="M59 84h10v7h7v10h-7v6H59v-6h-7V91h7Z" fill="#e1ead3"/><path d="M81 52 86 62" stroke="#cfdfcc" stroke-width="2"/>`,
recall:`<path d="M35 109V45l29-29 29 29v64Z" fill="#040e15" stroke="#040e15" stroke-width="9" transform="translate(0 2)"/>
<path d="M35 106V45l29-29 29 29v61Z" fill="url(#metal)" stroke="#a9c0bc" stroke-width="2"/>
<path d="M47 101V51l17-17 17 17v50Z" fill="#102b34" stroke="#cbb880" stroke-width="3"/>
<path d="M55 100V57l9-10 9 10v43Z" fill="url(#portal)"/><path d="M38 46 64 20l26 26M40 49v42" fill="none" stroke="#f0f5df" stroke-width="2"/>
<path d="m28 104 36-8 36 8-8 11H36Z" fill="url(#rim)"/><path d="m36 107 28-6 28 6M45 114h38" fill="none" stroke="#e0d8b5" stroke-width="2"/>
<path d="M22 79C9 51 27 27 45 25l-8-10 26 6-15 21-1-11C31 33 22 50 28 65Z" fill="#70becb" stroke="#a8d9d7" stroke-width="1.5"/>
<path d="m102 71 7-8 2 10-4 8Z" fill="#a7c3bb"/>`
};
function svg(key){const [light,mid,dark]=palette[key];return `<svg xmlns="http://www.w3.org/2000/svg" width="128" height="128" viewBox="0 0 128 128"><title>${names[key]}</title><defs><linearGradient id="bg" x2=".8" y2="1"><stop stop-color="#19353d"/><stop offset=".48" stop-color="#10252e"/><stop offset="1" stop-color="#061219"/></linearGradient><radialGradient id="aura"><stop stop-color="${mid}" stop-opacity=".23"/><stop offset="1" stop-color="${mid}" stop-opacity="0"/></radialGradient><linearGradient id="metal" x1=".15" y1="0" x2=".8" y2="1"><stop stop-color="${light}"/><stop offset=".33" stop-color="${mid}"/><stop offset="1" stop-color="${dark}"/></linearGradient><linearGradient id="facet" x2=".6" y2="1"><stop stop-color="${mid}"/><stop offset="1" stop-color="${dark}"/></linearGradient><linearGradient id="rim" x2=".4" y2="1"><stop stop-color="#f0dfb0"/><stop offset=".42" stop-color="#bba36c"/><stop offset="1" stop-color="#655438"/></linearGradient><linearGradient id="core" x2=".5" y2="1"><stop stop-color="${light}"/><stop offset=".52" stop-color="${mid}"/><stop offset="1" stop-color="${dark}"/></linearGradient><linearGradient id="portal" x2="0" y2="1"><stop stop-color="#102d3e"/><stop offset=".7" stop-color="#3f8f9b"/><stop offset="1" stop-color="#d2f4e3"/></linearGradient></defs><rect width="128" height="128" fill="url(#bg)"/><ellipse cx="64" cy="64" rx="63" ry="64" fill="url(#aura)"/><path d="m0 108 108-108M20 128 128 20" stroke="#aabdc0" stroke-opacity=".035" stroke-width="6"/><path d="M10 26V12h14M104 116h14v-14" fill="none" stroke="#c5ad76" stroke-opacity=".3" stroke-width="1.5"/><g stroke-linejoin="round" stroke-linecap="round">${art[key]}</g></svg>\n`;}
function build(){const files=[];for(const key of Object.keys(names)){const data=Buffer.from(svg(key)),hash=sha(data),file=hash+'.svg';fs.writeFileSync(path.join(dir,file),data);files.push({key,name:names[key],file,url:'assets/'+file,mime:'image/svg+xml',sha256:hash,bytes:data.length});}const metadata={schemaVersion:194,kind:'native-summoner-vector-icons',viewBox:[0,0,128,128],keys:Object.keys(names),files};fs.writeFileSync(path.join(dir,'assets.json'),JSON.stringify(metadata,null,2)+'\n');return metadata;}
if(require.main===module)console.log(JSON.stringify({files:build().files.length}));
module.exports={build,svg,names,palette};
