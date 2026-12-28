'use strict';
// Windows HD renders straight from the approved layers. Use --legacy-size for
// the previous sampling grid or ASH_FX_STAGE for an isolated output directory.
const hd=!process.argv.includes('--legacy-size');
// UNITY-MIG-02/R3. Offline rendering of supplied local effect layers into the
// 4x4 RGB + coverage layout consumed by VivianaEffect.shader.
const fs=require('fs'),path=require('path'),crypto=require('crypto'),assert=require('assert/strict');
const root=path.resolve(process.argv[2]||'D:/CodexBuild/ark-moba-sync197'),out=process.env.ASH_FX_STAGE||path.join(__dirname,'../unity/Assets/Resources/SkillFX');
const read=p=>fs.readFileSync(path.join(root,p),'utf8'),json=p=>JSON.parse(read(p));
const base=json('docs/releases/2.5.4-source.json'),config=JSON.parse(fs.readFileSync(path.join(__dirname,'../unity/Assets/Resources/Match/Config.bytes')));
const bank=json('art-source/fx251/playback.json'),native=json('tools/combat254/native.json'),kal=json('art-source/kaltsit201/native-source/runtime-particles.json').tex;
const sources=Object.assign({},...Object.values(bank.textures),json('art-source/trio209/fx.json'),json('art-source/skadi210/fx.json'));
for(const key of ['ray_26','shizi_03','star_18'])sources[key]=kal['kaltsit201operator:'+key];
for(const key of ['token_kalts_05','token_kalts_09','liubianxing_01'])sources[key]=kal['kaltsit201pet:'+key];
for(const key of ['fire_78','flow_363','trail_420','star_294'])sources[key]='assets/talulah202-fx-'+key+'.png';
const data={};
for(const [key,p] of Object.entries(sources)){
 const bytes=fs.readFileSync(path.resolve(root,base.game,p));
 if(/\/[a-f0-9]{64}\.png$/.test(p)) assert.equal(crypto.createHash('sha256').update(bytes).digest('hex'),path.basename(p,'.png'));
 data[key]='data:image/png;base64,'+bytes.toString('base64');
}
// The 2.5.4 release contains the approved 01 / 绯月 II drawing routine.
const runtime=read(path.join(base.game,'assets',base.runtime));
assert.equal(crypto.createHash('sha256').update(runtime).digest('hex'),base.runtimeSHA256);
const crescentStart=runtime.indexOf('function drawCrescent251(');
const crescentEnd=runtime.indexOf('// Live sword,',crescentStart);
assert(crescentStart>0 && crescentEnd>crescentStart);
const crescent=runtime.slice(crescentStart,crescentEnd);
const art=read('tools/op250/fx-client.js'),helper=art.slice(art.indexOf('function stroke('),art.indexOf('function projection('));
const spec={
 talulah:['#ff4c30','self self line dash','trail_420 fire_78 flow_363 star_294 trail_420'],
 kaltsit:['#7cf1af','self summon self','ray_26 shizi_03 token_kalts_05 token_kalts_09'],
 ray:['#feb957','summon dash line','rayFire rayHit rayProjectile raySniper'],
 magallan:['#65defe','self summon line','magallanFire magallanFrost magallanLaser magallanSplash'],
 lee:['#f9bc4c','line dash area','leeSlash leeTalisman leeBurst leeCircle'],
 skadi:['#61e5ff','self cone target','slash channel slashAlt surge'],
 qiubai:['#83d9fa','line dash self',''],
 hellagur:['#efbb72','dash self line',''],
 chongyue:['#f3cf82','line cone line self',''],
 crownslayer:['#cb819a','self area self dash',''],
 duke234:['#bd264d','area self line','']
};
async function init({hd,crescent,data,fxBank251,native254,helper,body,basic,palettes}){
 const images=new Map(), PI=Math.PI,TAU=PI*2,draws={},inc=()=>{},onScreen=()=>true;
 for(const [name,url] of Object.entries(data)){const im=new Image();im.src=url;await im.decode();images.set(name,im);}
 const a=document.createElement('canvas'),c=a.getContext('2d',{willReadFrequently:true});
 const plane=(x,z)=>c.translate(x,z),projection=(k,x,z,h,opacity)=>stamp(k,x,z,h,h,0,opacity);
 function stamp(k,x,z,w,h,rot=0,opacity=1){
   c.save();c.translate(x,z);c.rotate(rot);c.globalAlpha*=opacity;c.drawImage(images.get(k),-w/2,-h/2,w,h);c.restore();
 }
 const moon=eval('('+crescent.trim()+')');
 const drawNative=eval('(()=>{'+palettes+'\n'+helper+'\n'+body+'\n'+basic+'\nreturn (a,t)=>a.action==="attack"?attack254(a,t,0,a.x,1,rate251(({qiubai:"draw",hellagur:"edge",chongyue:"punch",crownslayer:"knife"})[a.hero],t)):draw(a,t)})()');
 window.bake=({hero,key,tint,slot,span,action,directional})=>{
   const n=hd?(slot<0?192:256):(slot<0?96:128);
   a.width=a.height=n;
   const sheet=document.createElement('canvas');sheet.width=n*8;sheet.height=n*4;
   const grid=sheet.getContext('2d'),pixels=grid.createImageData(n*8,n*4);
   let visible=0;
   for(let f=0;f<16;f++){
     const t=(f+.35)/16,v=1-(1-t)**2;
     c.clearRect(0,0,n,n);c.save();c.translate(n/2,n/2);c.scale(n/span,n/span);
     c.globalAlpha=Math.min(1,(1-t)*2.2);
     if(hero==='theresis'){
       c.scale(1/27,1/27);c.translate(-192,-187);
       moon(c,t*16,false,null,null,0,0,-6,false);
     }else if(!key){
       const l=directional?span*.375:0;
       drawNative({hero,action,slot,x:l,z:0,ox:0,oz:0,life:.5,duration:.38,id:1},t);
     }else{
       const r=span*(.21+.21*v);
       const melee=slot===-1 && ['skadi','lee','talulah'].includes(hero);
       if(melee || (hero==='skadi'&&slot===1)){
         c.rotate((v-.6)*1.25);
         stamp(key,r*.63,0,r*1.4,r*1.6,.45-v,.82);
         c.beginPath();c.arc(0,0,r,-1,1);c.strokeStyle=tint;c.lineWidth=.25;c.stroke();c.strokeStyle='white';c.lineWidth=.085;c.stroke();
       }else if(directional){
         const l=span*.43*v;
         stamp(key,l*.53,0,l,span*(hero==='talulah'&&slot===2?.55:.23),0,.93);
         c.beginPath();c.moveTo(0,.1);c.lineTo(l,0);c.lineTo(0,-.1);c.fillStyle=tint;c.fill();
         if(hero==='kaltsit'){
           const x=span*(.1+.26*v);
           stamp('star_18',x,0,3.8,3.8,-t,.95);
           c.strokeStyle='#36ffc1';c.lineWidth=.22;
           c.beginPath();c.moveTo(.25,0);c.lineTo(x,0);c.stroke();
           c.fillStyle='#cfffe3';c.fillRect(x-.65,-.15,1.3,.3);c.fillRect(x-.15,-.65,.3,1.3);
         }
         if(hero==='ray')stamp('raySniperHit',l,0,2,2,t);
         if(hero==='talulah')for(let i=-2;i<=2;i++)stamp('fire_78',l,i*1.9,3,4,v);
       }else{
         if(hero==='kaltsit')stamp('liubianxing_01',0,0,r*2,r*2,-t,.49);
         stamp(key,0,0,r*2,r*2,(hero==='lee'?1.7:.43)*t,.93);
         if(hero==='magallan' || hero==='lee' || hero==='skadi'){
           const count=hero==='lee'?5:hero==='magallan'?6:3;
           for(let i=0;i<count;i++){c.rotate(TAU/count);stamp(hero==='lee'?'leeSword':hero==='magallan'?'magallanProjectile':'hitHeavy',r*.7,0,r*.54,r*.28,t,.79);}
         }
       }
       c.globalCompositeOperation='source-atop';c.fillStyle=tint;c.globalAlpha=.32;c.fillRect(-span,-span,2*span,2*span);
     }
     c.restore();
     const src=c.getImageData(0,0,n,n).data,dst=pixels.data;
     for(let y=0;y<n;y++)for(let x=0;x<n;x++){
       const i=(y*n+x)*4,j=4*((y+(f>>2)*n)*sheet.width+x+(f%4)*n),k=j+n*16;
       const alpha=src[i+3];if(alpha>28)visible++;
       for(let b=0;b<3;b++){dst[j+b]=Math.round(src[i+b]*alpha/255);dst[k+b]=alpha;}
       dst[j+3]=dst[k+3]=255;
     }
   }
   grid.putImageData(pixels,0,0);
   return {png:sheet.toDataURL().split(',')[1],visible};
 };
}
(async()=>{
 const chromium=require(path.resolve(root,'tools/browser-dependencies.cjs')).chromium;
 const browser=await chromium.launch({headless:true,executablePath:process.env.CHROME_PATH||'C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe'});
 try{
 const page=await browser.newPage();
 await page.evaluate(init,{hd,crescent,data,fxBank251:bank,native254:native,body:read('tools/fx251/overlay.js'),basic:read('tools/combat254/basic.js'),helper,palettes:art.slice(art.indexOf('const styles='),art.indexOf('let fields='))});
 const meta=fs.readFileSync(path.join(out,'chen_0_cast.png.meta'),'utf8'),clips=[],styles=[];
 for(const [hero,[tint,families,keys]] of Object.entries({...spec,theresis:['#ff254e','','drawCrescent251']})){
 const list=families?families.split(' '):[];
 for(let slot=-1;slot<list.length;slot++){
 const attack=slot===-1,sk=config.heroes[hero].skills[slot]||{},family=list[slot],directional=attack||['line','cone','dash'].includes(family);
 if(!attack) styles.push({hero,slot,family,shape:sk.shape||family,color:parseInt(tint.slice(1),16),range:sk.range||0,radius:sk.radius||0,width:hero==='talulah'?5:sk.width||0,angle:sk.angle||0,self:family==='self'});
 if(hero==='duke234')continue; // Dedicated Red Court runtime.
 const key=keys.split(' ')[slot+1],action=attack?'attack':hero==='crownslayer'&&slot===1?'land':'cast';
 const span=hero==='theresis'?17:attack?14:hero==='crownslayer'&&slot===2?27:directional?Math.max(15,Math.min(42,(sk.range||7)*2.6)):hero==='lee'&&slot===2?18:14;
 const {png,visible}=await page.evaluate(o=>window.bake(o),{hero,key,tint,slot,span,action,directional});
 const name=hero+'_'+(attack?'basic':slot+'_cast');
 assert(visible>48,name+' invisible');
 clips.push({hero,name,phase:attack?'basic':'cast',slot,duration:hero==='theresis'?16/60:attack?.29:.57,directional,span,visible,effects:[key||'fx251/'+hero+'/'+action]});
 fs.writeFileSync(path.join(out,name+'.png'),Buffer.from(png,'base64'));
 fs.writeFileSync(path.join(out,name+'.png.meta'),meta.replace(/guid: [0-9a-f]+/,'guid: '+crypto.createHash('sha256').update('MIG02/'+name).digest('hex').slice(0,32)));
 }}
 for(const [name,rows] of [['styles',styles],['index',clips.filter(c=>c.phase!=='basic')],['weapons',clips.filter(c=>c.phase==='basic')]]){
 const file=path.join(out,name+'.json'),old=fs.existsSync(file)?JSON.parse(fs.readFileSync(file)).entries:[];
 fs.writeFileSync(file,JSON.stringify({entries:[...old.filter(o=>!spec[o.hero] && !(name==='weapons' && o.hero==='theresis')),...rows]}));
 }
 console.log('MIG02 generated',clips.length,'atlases;',styles.length,'skill mappings');
 } finally {await browser.close();}
})().catch(e=>{console.error(e);process.exitCode=1;});
