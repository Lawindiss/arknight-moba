'use strict';
// Windows HD renders straight from the approved layers. Use --legacy-size for
// the previous sampling grid or ASH_FX_STAGE for an isolated output directory.
const hd=!process.argv.includes('--legacy-size');
// Run after tools/bake-skills254.cjs. Limit this fix to the three reviewed layers.
const fs=require('node:fs'),path=require('node:path'),crypto=require('node:crypto'),assert=require('node:assert/strict');
const root=path.resolve(process.argv[2]||'D:/CodexBuild/ark-moba-sync197'),fx=process.env.ASH_FX_STAGE||path.resolve(__dirname,'../unity/Assets/Resources/SkillFX');
const source=JSON.parse(fs.readFileSync(path.join(root,'docs/releases/2.5.4-source.json')));
const tex={};
function load(key,asset){
 const bytes=fs.readFileSync(path.join(root,source.game,'assets',asset+'.png'));
 if(asset.length===64)assert.equal(crypto.createHash('sha256').update(bytes).digest('hex'),asset);
 tex[key]='data:image/png;base64,'+bytes.toString('base64');
}
for(const key of ['fire_78','flow_363','star_294'])load(key,'talulah202-fx-'+key);
// shwaz_skill_01_start has two star_51 layers, two trails, and a central flash.
load('trail_68','0506a8fba93b3707ebae47e0f20d958b2a0a6946da6eb9e26c2798ca5b0da845');
load('trail_08','c3d27b0165fb0e84fc74c4c4d2cf1ccf67e9d056fd2474e4ab70314f37c74484');
load('star_51','08d3ef3a71cabb228e02993a39ef09263184e6f6402daef46206f118996a5050');
load('star_02','f74fe25ec860fd1893d58227f19ee76b6edd827f53f60f8f84801c934c5e71bc');
async function bake({tex,hd}){
 const images={};
 for(const [k,url] of Object.entries(tex)){
   const im=new Image();im.src=url;await im.decode();images[k]=im;
 }
 function draw(name){
 const dst=document.createElement('canvas'),tile=document.createElement('canvas');
 const n=hd?256:128;dst.width=n*8;dst.height=n*4;tile.width=tile.height=n;
 const g=dst.getContext('2d'),pixels=g.createImageData(dst.width,dst.height),c=tile.getContext('2d',{willReadFrequently:true});
 const T=Math.PI*2;
 function stamp(key,x,y,w,h,angle,alpha=1,frame){
   c.save();c.translate(x,y);c.rotate(angle);c.globalAlpha*=alpha;
   const im=images[key];
   if(frame==null)c.drawImage(im,-w/2,-h/2,w,h);
   else{
     const size=im.width/4;
     c.drawImage(im,frame%4*size+1,Math.floor(frame/4)*size+1,size-2,size-2,-w/2,-h/2,w,h);
   }
   c.restore();
 }
 let active=0,visible=0;
 for(let i=0;i<16;i++){
   const t=(i+.32)/16,v=1-(1-t)**2;
   c.clearRect(0,0,n,n);c.save();c.translate(n/2,n/2);c.scale(n/128,n/128);
   if(name==='talulah_1_cast'){
     // Use the scrolling plasma as the shield surface, with a feathered hollow centre.
     const r=28+20*v;
     stamp('flow_363',0,0,r*2.35,r*2.35,t*1.35,.91);
     const mask=c.createRadialGradient(0,0,0,0,0,r);
     mask.addColorStop(0,'#fff0');mask.addColorStop(.54,'#ffffff1a');mask.addColorStop(.85,'#ffffffe0');mask.addColorStop(1,'#fff0');
     c.globalCompositeOperation='destination-in';c.fillStyle=mask;c.fillRect(-64,-64,128,128);
     c.globalCompositeOperation='source-over';
     c.shadowColor='#ff3311';c.shadowBlur=4*n/128;
     for(let j=0;j<3;j++){
       const start=j*T/3+t*1.9;c.beginPath();c.arc(0,0,r*.88,start,start+1.75);
       c.lineWidth=1.8;c.strokeStyle='#ffb467';c.stroke();
     }
   }else if(name==='talulah_2_cast'){
     const x=54*v;
     stamp('star_294',x*.53,0,x*1.02,34,0,.83);
     for(let j=-2;j<=2;j++){
       const s=1-Math.abs(j)*.16;
       stamp('fire_78',x*.86-Math.abs(j)*2.7,j*6.5,15*s,19*s,1.35+j*.18,.91,(i+Math.abs(j)*3)%16);
     }
     c.globalCompositeOperation='source-atop';c.fillStyle='#ff592947';c.fillRect(-64,-64,128,128);
   }else{
     // The muzzle flash is aligned with the actual direction of fire by the renderer.
     // Feather the clipped bright hemisphere into a narrow central spark.
     const age=t*.76;
     stamp('star_51',16,0,28,23,0,Math.max(0,1-age/.25)*.46);
     stamp('star_51',16,0,43,12,0,Math.max(0,1-age/.3)*.62);
     stamp('trail_68',21,0,59,8,0,Math.max(0,1-age/.25));
     for(let j=-2;j<=2;j++)stamp('trail_08',17-age*41,j*4,43-j*j*4,2.3,.067*j,Math.max(0,1-age/.55));
     stamp('star_02',16,0,23,23,.58,Math.max(0,1-age/.15));
     c.globalCompositeOperation='source-atop';c.fillStyle='#ff742dc5';c.fillRect(-64,-64,128,128);
     c.globalCompositeOperation='source-over'; c.globalAlpha=Math.max(0,1-age/.32);
     c.fillStyle='#fff4ba';c.beginPath();c.moveTo(-12,0);c.lineTo(16,2.3);c.lineTo(58,0);c.lineTo(16,-2.3);c.fill();
   }
   c.restore();
   const data=c.getImageData(0,0,n,n).data,prev=visible;
   for(let y=0;y<n;y++)for(let x=0;x<n;x++){
      const src=(y*n+x)*4,d=4*((y+(i>>2)*n)*dst.width+x+(i%4)*n),a=d+n*16;
      const alpha=Math.round(data[src+3]*Math.min(1,2.34*(1-t)));
      if(alpha>28)visible++;
      for(let ch=0;ch<3;ch++){pixels.data[d+ch]=Math.round(data[src+ch]*alpha/255);pixels.data[a+ch]=alpha;}
      pixels.data[d+3]=pixels.data[a+3]=255;
   }
   if(visible>prev)active++;
 }
 g.putImageData(pixels,0,0);return {name,visible,active,image:dst.toDataURL().split(',')[1]};
 }
 return ['talulah_1_cast','talulah_2_cast','schwarz_0_cast'].map(draw);
}
(async()=>{
 const chromium=require(path.resolve(root,'tools/browser-dependencies.cjs')).chromium;
 const browser=await chromium.launch({headless:true,executablePath:process.env.CHROME_PATH||'C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe'});
 try{
  const page=await browser.newPage(),changes=await page.evaluate(bake,{tex,hd}),index=path.join(fx,'index.json'),data=JSON.parse(fs.readFileSync(index));
  for(const {name,visible,active,image} of changes){
    const clip=data.entries.find(c=>c.name===name);
    assert(clip&&active>=7&&visible>=400,name);clip.visible=visible;clip.active=active;
    fs.writeFileSync(path.join(fx,name+'.png'),Buffer.from(image,'base64'));console.log(name,visible,active);
  }
  fs.writeFileSync(index,JSON.stringify(data));
 }finally{await browser.close();}
})().catch(e=>{console.error(e);process.exitCode=1});

