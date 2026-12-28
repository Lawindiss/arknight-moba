'use strict';
// Rebuild the Windows 4-operator sheets with the released canvas emitters. The
// battle still chooses origin, range, handedness, timestamps and visibility.
const fs=require('node:fs'),path=require('node:path'),hash=require('node:crypto'),assert=require('node:assert/strict');
const root=path.resolve(process.argv[2]),archive=process.argv[3],out=path.resolve(process.argv[4]);
const {chromium}=require(path.join(root,'tools/browser-dependencies.cjs'));
const sha=b=>hash.createHash('sha256').update(b).digest('hex'),read=p=>fs.readFileSync(p,'utf8');
const config=JSON.parse(read(path.join(root,'docs/releases/2.5.4-source.json')));
const game=path.join(root,config.game),rt=read(path.join(game,'assets',config.runtime));
assert.equal(sha(rt),'f600154772715d40c0d3d67545cb4e20c20b3fe701246ce9e851e928a0b4387e');
const block=rt.slice(rt.indexOf('(function fx250(){'));
function select(first,end){
 const a=block.indexOf(first),b=block.indexOf(end,a);
 assert(a>=0 && b>a,first);return block.slice(a,b);
}
const extract=key=>JSON.parse(select('const '+key+'=', ';').split('=').slice(1).join('='));
const bank=extract('fxBank251'),native=extract('native254');
assert.equal(sha(fs.readFileSync(archive)),native.archive);
const images={},sources={};
for(const group of Object.values(bank.textures))for(const [key,p] of Object.entries(group)){
 const b=fs.readFileSync(path.join(game,p));assert.equal(sha(b),path.basename(p,'.png'));
 sources[key]=sha(b);images[key]='data:image/png;base64,'+b.toString('base64');
}
const code=[select('const styles={','let fields='),select('function stroke(','function projection('),
 select('const pending251=', 'function paint()')].join('\n');
// Canvas local X is the cast direction. Offset records the cell centre in
// that frame. Perspective projections and connecting strokes are separate.
const jobs=[];
function clip(hero,id,slot,length,w,h,cx,cy,action='cast',side=1,size=320,frames=20){
 const life=slot===-1?.32:action==='slash'?.32:action==='hit'?.21:hero==='hellagur'&&slot===0?.661:.49;
 const width=size,height=Math.ceil(size*h/w/4)*4;
 jobs.push({hero,name:hero+'-'+id,slot,action,length,w,h,cx,cy,side,width,height,life,frames});
}
for(const hero of Object.keys(bank.textures)){
 const r=hero==='qiubai'?8:5;
 for(const side of [1,-1]){
  clip(hero,'swing'+(side>0?'A':'B'),-1,r,r*1.85,r*2.20,r*.46,0,'attack',side,272,16);
  if(hero==='qiubai')clip(hero,'close'+(side>0?'A':'B'),-1,4,8,8,1.65,0,'attack',side,224,16);
 }
 clip(hero,'contact',-1,0,6,6,0,0,'hit',1,160,16);
 clip(hero,'impact',0,0,6,6,0,0,'hit',1,160,16);
}
const [q,h,y,c]=['qiubai','hellagur','chongyue','crownslayer'];
clip(q,'thrust',0,16,20,6,8,0,'cast',1,512);
clip(q,'dash',1,8,12,6,4,0,'cast',1,352);
clip(q,'sheath',1,0,10,10,0,0,'sheath');
clip(q,'bloom',2,0,11,11,0,0);
clip(q,'final',2,0,23,23,0,0,'snow',1,512);
clip(h,'dash',0,9.5,15,8,4,0,'cast',1,384);
clip(h,'guard',1,0,12,12,0,0);
clip(h,'block',1,0,12,12,0,0,'block');
clip(h,'windup',2,11,16,8,4,0,'cast',1,384);
for(let side of [1,-1])clip(h,'slash'+(side>0?'A':'B'),2,11,16,8,5,0,'slash',side,416,16);
clip(y,'punch',0,0,11,8,1.5,0);
clip(y,'lift',1,7,10,15,3,0);
clip(y,'sealburst',3,0,10,10,0,0);
clip(y,'finish',3,8,11,16,3,0,'finish');
clip(y,'grab',2,9,17,8,4.5,0,'grab',1,416);
clip(y,'slam',2,0,14,14,0,0,'slam',1,384);
clip(c,'ready',0,0,11,11,0,0);
clip(c,'cut',0,10,15,6,5,0,'cut',1,384);
clip(c,'leap',1,8,13,6,4,0);
clip(c,'land',1,0,12,12,0,0,'land');
clip(c,'dash',3,7,13,6,3.5,0);
clip(c,'smoke',2,0,26,26,0,0,'smoke',1,512);
clip(c,'explode',2,0,26,26,0,0,'explode',1,512);
for(const [hero,ids] of [[q,['mark','snow','blade','qiubai_01']],[h,['crescent']],[y,['mark','seal','chyue_01','chyue_02','chyue_03']],[c,['fog','veil','wisp','stock','crosly_01','crosly_02','crosly_03']]]){
 for(const id of ids){
  const w=({mark:hero===q?4.4:4.8,snow:7.5,blade:12,crescent:6.6,seal:6,fog:1,veil:1,wisp:1,stock:5.4})[id]||1;
  const dim=['fog','veil','wisp'].includes(id)?640:id==='blade'?512:256;
  clip(hero,id,0,0,w,id==='blade'?4:w,0,0,id,1,dim,1);
 }
}
async function initialize({images:encoded,fxBank251,code}){
 const images=new Map(),PI=Math.PI,TAU=2*PI,draws={},inc=()=>{},onScreen=()=>true;
 for(const [name,url] of Object.entries(encoded)){const im=new Image();im.src=url;await im.decode();images.set(name,im)}
 const a=document.createElement('canvas'),c=a.getContext('2d',{willReadFrequently:true});
 const plane=(x,z)=>c.translate(x,z),projection=()=>{};
 const {styles,ring,burst,draw,stamp251,frost251,crescent}=eval('(()=>{'+code+'\nreturn {styles,ring,burst,draw,stamp251,frost251,crescent}})()');
 window.render=job=>{
  const {hero,name,slot,action,length,w,h,cx,cy,side,width,height,life,frames}=job;
  const isStatic=frames===1,cols=isStatic?1:frames/4,rows=isStatic?1:4;
  const sheet=document.createElement('canvas');sheet.width=width*cols;sheet.height=height*rows;
  const dst=sheet.getContext('2d',{willReadFrequently:true});a.width=width;a.height=height;
  const p=styles[hero],ev={hero,slot,action,x:length,z:0,ox:0,oz:0,dx:1,dz:0,r:length,id:side===1?1:2,life,duration:.470588,slashes:[]};
  for(let frame=0;frame<frames;frame++){
   const t=(frame+.44)/frames;
   c.clearRect(0,0,width,height);c.save();c.lineJoin='round';
   c.translate(width*.5,height*.5);c.scale(width/w,-height/h);c.translate(-cx,-cy);
   if(!isStatic)draw(ev,t);
   else switch(action){
    case 'mark':
     if(hero==='qiubai')for(let j=0;j<5;j++){c.rotate(TAU/5);crescent(1.9,.55,p,0,.43)}
     else ring(2.2,p,.13,0);break;
    case 'snow':for(let j=0;j<3;j++)ring(2.4,p,.24,j*TAU/3);burst(3.2,p,.72,6);break;
    case 'blade':c.translate(-6,0);frost251(12,1,p);break;
    case 'crescent':for(let j=0;j<2;j++)crescent(3,.46,p,j*PI,1.38);break;
    case 'seal':stamp251('char_chyue_huan',0,0,6,6);break;
    case 'stock':ring(2.45,p,.17,0);break;
    case 'fog':case 'veil':case 'wisp':{
     c.scale(1/24,1/24);c.beginPath();c.arc(0,0,12,0,TAU);c.clip();
     if(action==='fog'){
      const g=c.createRadialGradient(0,0,0,0,0,12);g.addColorStop(0,'#190e202e');g.addColorStop(.83,'#180c215d');g.addColorStop(1,'#39091822');
      c.fillStyle=g;c.fill();stamp251('crosly_09',0,0,24,24,0,.26);
     }else if(action==='veil')stamp251('crosly_06',0,0,24,24,0,.48);
     else for(let j=0;j<4;j++){c.rotate(PI/2);stamp251('crosly_11',8.16,0,10.8,7.8,0,.32);ring(11.88,p,.165,0)}
     break;
    }
    default:c.scale(1,-1);stamp251(action,0,0,1,1);
   }
   c.restore();dst.drawImage(a,(frame%cols)*width,Math.floor(frame/cols)*height);
  }
  // UNITY: premultiply in the texture's UNorm colour space for the shared
  // One / OneMinusSrcAlpha shader. Coverage is preserved in the alpha channel.
  const img=dst.getImageData(0,0,sheet.width,sheet.height),data=img.data;let visible=0;
  for(let i=0;i<data.length;i+=4){
   let a=data[i+3]/255;
   if(a>.06)visible++;
   data[i]*=a;data[i+1]*=a;data[i+2]*=a;
  }
  dst.putImageData(img,0,0);
  return {png:sheet.toDataURL().split(',')[1],visible,cols,rows};
 };
}
(async()=>{
 const browser=await chromium.launch({channel:'msedge',headless:true,args:['--mute-audio','--disable-background-networking']});
 try{
  const page=await browser.newPage();
  await page.evaluate(initialize,{images,fxBank251:bank,code});
  fs.mkdirSync(out,{recursive:true});
  const record={runtime:sha(rt),archive:native.archive,sources,clips:[]};
  for(const job of jobs){
   const {png,visible,cols,rows}=await page.evaluate(job=>window.render(job),job);
   const bytes=Buffer.from(png,'base64');assert(visible>80,job.name);
   fs.writeFileSync(path.join(out,job.name+'.png'),bytes);
   record.clips.push({...job,visible,cols,rows,sha256:sha(bytes)});
  }
  fs.writeFileSync(path.join(out,'index.json'),JSON.stringify(record,null,2)+'\n');
  console.log('FOUR_BAKE_PASS',jobs.length,record.clips.reduce((n,j)=>n+j.frames,0));
 }finally{await browser.close()}
})().catch(e=>{console.error(e);process.exitCode=1});
