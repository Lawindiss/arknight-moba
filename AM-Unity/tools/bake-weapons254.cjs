'use strict';
// Windows HD renders straight from the approved layers. Use --legacy-size for
// the previous sampling grid or ASH_FX_STAGE for an isolated output directory.
const hd=!process.argv.includes('--legacy-size');
// UNITY-MIG-03-R3. The release stores the first 10 weapon entries inline. Read
// only that verified literal and the phase dictionaries in the manifest.
const fs=require('node:fs'),path=require('node:path'),crypto=require('node:crypto'),assert=require('node:assert/strict');
const root=path.resolve(process.argv[2]||'D:/CodexBuild/ark-moba-sync197'),base=process.env.ASH_FX_STAGE||path.resolve(__dirname,'../unity/Assets/Resources/SkillFX');
const read=p=>fs.readFileSync(p,'utf8'),json=p=>JSON.parse(read(p)),sha=b=>crypto.createHash('sha256').update(b).digest('hex');
const meta=json(path.join(root,'docs/releases/2.5.4-source.json')),game=path.join(root,meta.game);
const f=read(path.join(game,'assets',meta.runtime));
assert.equal(sha(f),'f600154772715d40c0d3d67545cb4e20c20b3fe701246ce9e851e928a0b4387e');
// Legacy nPlay10 maps negative slot to data[3] (Q/E/R occupy 0..2).
assert(f.includes("const index=c.slot<0?3:c.slot,cfg=ORIGINAL_FX10.data"));
const profiles={};
function define(id,name,bank,phases){
 profiles[id]={name,texture:bank.tex,phases};
}
const start=f.indexOf('ORIGINAL_FX10=')+'ORIGINAL_FX10='.length,end=f.indexOf(';',start);
const data=require('vm').runInNewContext('('+f.slice(start,end)+')',{});
for(const [hero,attacks] of Object.entries(data.data))define(hero,'ORIGINAL_FX10',data,attacks[3].phases);
const scripts=read(path.join(game,'assets/release2540-bootstrap-c747e92c21ff1e9e.js'));
const objects=[...scripts.matchAll(/\{"id":"[^"]+","name":"[^"]+","url":"[^"]+","bytes":\d+\}/g)].map(m=>JSON.parse(m[0]));
const bankNames=['ASSETS_SWIRE158','ASSETS_CHEN152','ASSETS_DUO149Y','ASSETS_CEOBE149W','ASSETS_SCHWARZ149M','ASSETS_INES149','ASSETS_SILENCE1512','ASSETS_MUDROCK1512','ASSETS_CQBW1514','ASSETS_GDGLOW1516','ASSETS_DUSK1517','ASSETS23','ASSETS147'];
for(const key of [...bankNames,'NATIVE167','GLADIIA_FX171','JIAN_NATIVE193','TEXAS_NATIVE193','ASSETS_VIVIANA196']){
 const o=objects.find(o=>o.name===key),bytes=fs.readFileSync(path.join(game,o.url));
 assert(o.url.includes(sha(bytes).slice(0,20)),o.url);
 const a=JSON.parse(bytes),bank=a.fx||a,extra=bank.extra||bank.effects;
 function one(id,cast,hit){define(id,key,bank,{cast:extra[cast],hit:extra[hit]});}
 switch(key){
 case 'NATIVE167':one('nearl2','normal','normalHit');break;
 case 'GLADIIA_FX171':one('gladiia','attackCast','attackHit');break;
 case 'JIAN_NATIVE193':one('jian','attack_start_01','attack_hit_1');break;
 case 'TEXAS_NATIVE193':one('texas2','slash','attackHit');break;
 case 'ASSETS_VIVIANA196':one('viviana','vvana_attack_01_start','vvana_attack_01_hit');break;
 default:
  for(const x of a.heroes?Object.values(a.heroes):[a]){
   const t=x.fx||x;
   for(const [hero,attacks] of Object.entries(t.data))define(hero,key,t,attacks[3].phases);
  }
 }
}
const recipes={
 // Tint, attack window, accent source, unique contour.
 texas2:['ab88ff',.195,'daoguang_26','scissors'],
 jian:['93d7ff',.202,'slash','fracture'],
 ulpian:['29c2ee',.274,'daoguang_02','anchor'],
 wisdel:['ff7434',.195,'flow_78','bombard'],
 eyja:['ff6336',.204,'fire_01','ember'],
 saria:['ffc95b',.22,'ray_01','calcify'],
 ascln:['ec4275',.202,'flow_132','thorn'],
 hsguma:['73e8a1',.223,'daoguang_03','triangle'],
 typhon:['a681ff',.189,'trail_02','rune'],
 logos:['ac89ff',.22,'star_02','script'],
 surtr:['ff5016',.27,'fire_28','lava'],
 zuole:['7fe3ff',.198,'zuole_04','blueEdge'],
 mlynar:['ffcd39',.26,'daoguang_41','dawn'],
 mon3tr:['6cf8cd',.185,'flow_65','core'],
 exusiai:['ffd650',.15,'star_227','salvo'],
 dionysus:['d98bf9',.216,'star_118','mask'],
 wang:['bbffff',.23,'trail_08','stone'],
 ines:['db78fa',.19,'char_ines_01','needle'],
 schwarz:['ff693d',.164,'trail_68','bolt'],
 ceobe:['f79d48',.196,'haak_03','axe'],
 bagpipe:['fb8e24',.195,'fire_01','lance'],
 haruka:['52efef',.222,'haruka_02','bubble'],
 chen:['ff3822',.194,'daoguang_24','redEdge'],
 swire2:['ffcf63',.19,'trail_08','coin'],
 silence2:['81f799',.218,'ray_31','feather'],
 mudrock:['be98a4',.275,'liubianxing','hammer'],
 cqbw:['ff4f2f',.194,'trail_48','grenade'],
 gdglow:['f292fd',.187,'shangdian','current'],
 dusk:['35edd1',.225,'blood_11','ink'],
 nearl2:['ffe085',.216,'nearl2','radiance'],
 gladiia:['53e0ff',.18,'water_27','harpoon'],
 viviana:['ffddac',.194,'trail_76','candle']
};
const homing=new Set('eyja typhon logos exusiai dionysus wang schwarz ceobe haruka cqbw gdglow dusk'.split(' '));
const existing=new Set('hsguma typhon wang gdglow eyja nearl2 gladiia mon3tr'.split(' '));
const images={},jobs=[];
for(const [hero,[color,duration,accent,style]] of Object.entries(recipes)){
 const p=profiles[hero],get=(k,part)=>p.phases[k]?.find(o=>o.tex?.includes(part)&&p.texture[o.tex]);
 for(const phase of ['basic','contact','flight']){
  if(phase==='contact'&&existing.has(hero)||phase==='flight'&&!homing.has(hero))continue;
  const source=phase==='basic'?'cast':phase==='contact'?'hit':'loop';
  const layer=get(source,accent)||get(source,'')||get('cast',accent)||get('cast','');
  assert(layer,hero+'/'+phase);
  const asset=p.texture[layer.tex],bytes=fs.readFileSync(path.join(game,asset));
  const key=sha(bytes);assert(asset.includes(key.slice(0,16)),asset);
  images[key]='data:image/png;base64,'+bytes.toString('base64');
  jobs.push({name:hero+'_'+phase,hero,phase,slot:-1,color:'#'+color,style,key,source:p.name,effects:[layer.effect||layer.name||layer.path,layer.tex],
   asset,layerPhase:(p.phases[source]||[]).includes(layer)?source:'cast',span:phase==='contact'?7.3:phase==='flight'?6.6:16,
   directional:phase!=='contact',duration:phase==='contact'?.23:phase==='flight'?.28:duration});
 }
}
assert.equal(jobs.length,68);

async function install({images,hd}){
 const textures={};
 for(const [key,data] of Object.entries(images)){
  const im=new Image();im.src=data;await im.decode();
  // Most source materials were authored for additive blending over UV meshes.
  // Apply a smooth edge to projected stamps instead of drawing the texture border.
  if(key.startsWith('d0d722ecb0223e59')){textures[key]=im;continue;} // W uses a flipbook
  const tex=document.createElement('canvas');tex.width=tex.height=256;
  const d=tex.getContext('2d');d.drawImage(im,0,0,256,256);
  d.globalCompositeOperation='destination-in';
  const mask=d.createRadialGradient(128,128,36,128,128,126);
  mask.addColorStop(0,'#fff');mask.addColorStop(.38,'#ffffffde');mask.addColorStop(1,'#ffffff00');
  d.fillStyle=mask;d.fillRect(0,0,256,256);textures[key]=tex;
 }
 window.paint=({hero,phase,color,style,key})=>{
 const size=(phase==='basic'?96:64)*(hd?2:1);
 const a=document.createElement('canvas'),dst=document.createElement('canvas');
 a.width=a.height=size;dst.width=size*8;dst.height=size*4;
 const c=a.getContext('2d',{willReadFrequently:true}),g=dst.getContext('2d'),pixels=g.createImageData(dst.width,dst.height);
 const PI=Math.PI,T=2*PI,w='#fff9df',image=textures[key],seed=[...hero].reduce((n,a)=>n+a.charCodeAt(0),0);
 function line(p,width=.045,tone=color){
   c.beginPath();c.moveTo(...p[0]);for(const q of p.slice(1))c.lineTo(...q);
   c.strokeStyle=tone;c.lineWidth=width;c.stroke();
 }
 function arc(x,y,r,start,end,weight=.065,tone=color){
   c.beginPath();c.arc(x,y,r,start,end);c.lineWidth=weight;c.strokeStyle=tone;c.stroke();
 }
 function polygon(x,y,r,n,angle=0){
   const p=[];for(let i=0;i<=n;i++)p.push([x+r*Math.cos(angle+T*i/n),y+r*Math.sin(angle+T*i/n)]);
   line(p,.062);line(p,.016,w);
 }
 function lance(x,y,length,slope=0,height=.11){
  c.save();c.translate(x,y);c.rotate(slope);
  c.fillStyle=color;c.beginPath();c.moveTo(-length,0);c.lineTo(-length*.3,-height);c.lineTo(0,0);c.lineTo(-length*.3,height);c.fill();
  line([[-length*.75,0],[0,0]],.027,w);c.restore();
 }
 function slash(x,y,r,start,end,strength=.16){
   const p=[];
   for(let i=0;i<=19;i++){const ang=start+(end-start)*i/19;p.push([x+r*Math.cos(ang),y+r*Math.sin(ang)]);}
   for(let i=0;i<19;i++){const q=p.slice(i,i+2);line(q,.016+strength*Math.sin(PI*i/19),color);line(q,.022,w);}
 }
 function star(x,y,r,n=4,angle=0){
   for(let i=0;i<n;i++){const dir=angle+i*T/n;lance(x+Math.cos(dir)*r,y+Math.sin(dir)*r,r,dir,.05);}
 }
 function stamp(x,y,width,height,angle,alpha=.75){
   c.save();c.translate(x,y);c.rotate(angle);c.globalAlpha*=alpha;c.drawImage(image,-width*.5,-height*.5,width,height);c.restore();
 }
 function wing(x,y,r,d){
   for(let j=0;j<3;j++)lance(x-j*.14,y-d*j*.09,r-j*.14,d*(.77-j*.18),.06);
 }
 let visible=0;
 for(let i=0;i<16;i++){
  const t=(i+.25)/16,v=1-(1-t)**3,x=.48+.72*v,b=.37+v*.56,pulse=1+.13*Math.sin(T*t),signed=(seed%2?1:-1);
  c.clearRect(0,0,size,size);c.save();c.translate(size*.5,size*.5);c.scale(size/4,size/4);
  c.globalAlpha=phase==='flight'?.98:Math.min(1,(1-t)*1.9);
  c.lineJoin=c.lineCap='round';c.shadowColor=color;c.shadowBlur=size*.045;
  if(phase==='contact'){
    const ang=seed*.102;
    if(hero==='cqbw'){
     const frame=Math.floor(t*39),fw=image.width/8,fh=image.height/5;
     c.drawImage(image,(frame%8)*fw,Math.floor(frame/8)*fh,fw,fh,-.86,-1.76,1.72,2.67);
    }else stamp(0,0,b*2.7,b*2.7,ang+signed*t,.88);
    const count=4+seed%5;
    for(let j=0;j<count;j++){
     const r=(.32+1.3*v)*(.69+.29*Math.sin(j*16+seed)),a=ang+j*T/count+.13*Math.cos(j);
     lance(r*Math.cos(a),r*Math.sin(a),.52*(1-t)+.13,a,.053);
    }
    star(0,0,.61*(1-t),4,ang);arc(0,0,b*.84,ang,ang+PI*.8,.038);
  }else if(phase==='flight'){
    c.scale(pulse,pulse); stamp(-.45,0,1.6,1.1,t*.15,.83);
    const tail=1.28+.23*Math.cos(t*T);
    switch(hero){
     case 'eyja':arc(0,0,.28,0,T,.15);for(let i=-1;i<=1;i++)lance(-.02,i*.13,tail-i*i*.42,i*.12);break;
     case 'typhon':polygon(0,0,.33,4);lance(.26,0,tail,0,.16);line([[-1.3,.22],[-.3,.1]],.05,w);break;
     case 'logos':polygon(0,0,.35,4,t*T);for(let d of [-1,1])line([[-tail,.19*d],[-.6,d*.04],[0,d*.25]],.065);break;
     case 'exusiai':for(let d of [-1,0,1])lance(-.16*d*d,d*.16,tail,.03*d,.076);break;
     case 'dionysus':polygon(0,0,.34,5,PI+t);arc(-.4,0,.42,0,PI,.08,w);break;
     case 'wang':arc(0,0,.32,0,T,.07,w);arc(-.28,0,.44,1.6,4.7,.13);break;
     case 'schwarz':lance(.31,0,tail,0,.087);line([[-.22,-.3],[.1,0],[-.22,.3]],.092);break;
     case 'ceobe':lance(.13,0,1.12,t*T);slash(0,0,.47,t*T-1,t*T+1,.21);break;
     case 'haruka':arc(0,0,.41,0,T);arc(-.8,.27,.14,0,T,.045,w);arc(-.1,-.12,.16,PI,4.8,.057,w);break;
     case 'cqbw':polygon(0,0,.31,6,t*3);lance(-.3,0,1.08,0,.21);star(0,0,.21);break;
     case 'gdglow':line([[-tail,0],[-.91,.17],[-.69,-.16],[-.46,.15],[0,0]],.1);star(0,0,.31,4,t);break;
     case 'dusk':slash(-.31,0,.37,-1.6,1.7,.19);for(let j=1;j<5;j++)arc(-.28*j,.12*Math.sin(j+t*T),.16/j,0,T,.093);break;
    }
  }else{
    stamp(x*.77,0,b*1.5,b*1.8,signed*(t*.4-.21),.78);
    switch(style){
      case 'scissors':slash(.49,.03,.91,-1.3,.5+v);slash(.25,-.31,.91,-.75,1.26,.088);break;
      case 'fracture':for(let d of [-1,1]){lance(x+.38,-d*.41,1.42,-.49*d);polygon(x-.16,.21*d,.16,4,d*v);}break;
      case 'anchor':slash(.32,-.48,1.22,.11,1.09+.65*v,.27);lance(x+.41,-.22,1.13,-.51,.18);arc(x,.34,.23,0,PI,.075,w);break;
      case 'bombard':star(x,0,b*.75,6,t);for(let j=0;j<3;j++)polygon(.75+j*.21,0,.51-.1*j,4,v*.7);break;
      case 'ember':for(let j=-1;j<=1;j++)lance(x+.43-.21*j*j,j*.39,.84,.28*j,.18);arc(x-.24,0,b*.36,0,T,.12,w);break;
      case 'calcify':polygon(x,0,.43,6,.53);polygon(x,0,.31,6,.53);line([[.25,0],[x,0]],.12,w);break;
      case 'thorn':for(let j=-1;j<=1;j++){lance(x+.32-.23*j*j,.38*j,.88,j*.44,.09);lance(x-.18,.29*j,.45,j*.79,.047);}break;
      case 'triangle':polygon(x-.23,0,.76,3,t*1.48);slash(.47,.1,.83,-1.4,.57+v,.21);break;
      case 'rune':for(let d of [-1,1])line([[.35,d*.55],[x,0],[.53,d*.19]],.07);lance(x+.4,0,1.29);break;
      case 'script':polygon(.83,0,b*.59,4,v);polygon(.83,0,b*.34,4,-v);star(x,0,.41,6,-t);break;
      case 'lava':slash(.37,.22,1.01,-1.7,.4+v,.25);for(let j=0;j<5;j++)lance(.45+j*.22,-.38-.29*Math.sin(j*.9),.42+.14*v,-1.32,.075);break;
      case 'blueEdge':slash(.16,.45,1.27,-1.5,.08+.63*v);slash(.03,.41,1.26,-1.34,.43,.06);break;
      case 'dawn':lance(x+.56,0,1.56,0,.23);for(let j of [-1,1])lance(x,j*.34,.86,j*.23,.042);star(x+.03,0,.41,4);break;
      case 'core':for(let j=0;j<3;j++)polygon(.83,.02,.26+.18*j,3,v+j*.48);break;
      case 'salvo':for(let j=-1;j<=1;j++){lance(x+.53-j*j*.25,j*.3,1.1,.21*j,.093);star(x+.06,j*.26,.23,4,t);}break;
      case 'mask':for(let j of [-1,1]){arc(x-.22,j*.16,b*.41,j*.52,j*.52+4.3);lance(x+.34,j*.36,.82,j*.39);}break;
      case 'stone':for(let j=0;j<3;j++)arc(x,0,.17+j*.21,b+j,b+j+4.9,.056,j===0?w:color);break;
      case 'needle':lance(x+.56,-.13,1.54,-.19,.063);line([[.42,.62],[x,-.05],[x-.13,.3]],.051);break;
      case 'bolt':for(let j of [-1,1])lance(x,-j*.19,1.26,-j*.28,.06);lance(x+.5,0,1.78,0,.086);break;
      case 'axe':slash(.77,0,b*.69,-.96+t,.98+t,.2);lance(1.25,.21,.98,.61,.089);break;
      case 'lance':lance(x+.52,.02,1.54,.03,.18);star(x+.07,0,.51,7,v);arc(.81,0,.54,-1,1,.058);break;
      case 'bubble':for(let j=0;j<3;j++){arc(x-.35*j,.23*Math.sin(j*4),b*(.47-.12*j),0,T);star(x-.25*j,-.13,.18);}break;
      case 'redEdge':slash(.09,-.45,1.39,-.46,1.37*v,.141);lance(x+.18,.24,.73,-.42,.072);break;
      case 'coin':for(let j=0;j<3;j++){arc(x-.32*j,.26*Math.cos(j+t),.24,0,T,.085);polygon(x-.32*j,.26*Math.cos(j+t),.11,4);}break;
      case 'feather':for(let d of [-1,1])wing(x+.26,d*.43,.88,d);lance(x+.32,0,1);break;
      case 'hammer':for(let j=0;j<3;j++)polygon(x-.12,.48,.19+.26*j,6,j*.14);lance(x,.43,1.13,.97,.21);break;
      case 'grenade':star(x,0,b*.71,5,.21);polygon(x,0,.36,5,v);line([[.23,0],[x,0]],.088,w);break;
      case 'current':for(let j of [-1,1])line([[.42,0],[.63,j*.33],[.92,j*.16],[1,j*.39],[x+.46,0]],.076);star(x+.2,0,.29);break;
      case 'ink':slash(.46,.01,.86,-.99,1.1,.27);for(let j=0;j<6;j++)arc(x-.18*j,.63*Math.sin(j),.02+j*.017,0,T,.072);break;
      case 'radiance':lance(x+.54,0,1.38,0,.14);for(let j of [-1,1])wing(x+.08,j*.39,.66,j);star(x,0,.56,4);break;
      case 'harpoon':lance(x+.56,0,1.62,0,.076);for(let j of [-1,1])slash(.86,j*.09,.66,j-.61,j+.61,.09);break;
      case 'candle':lance(x+.24,-.58,.93,-1.27,.19);arc(.91,0,.52,1.22,5.41,.055);star(x-.02,-.25,.32,5,t);break;
      default:throw Error(style);
    }
  }
  c.restore();
  const src=c.getImageData(0,0,size,size).data,dst=pixels.data;
  for(let y=0;y<size;y++)for(let x=0;x<size;x++){
   const k=(y*size+x)*4,j=4*((y+(i>>2)*size)*pixels.width+x+(i%4)*size),r=j+size*16;
   const alpha=src[k+3];if(alpha>28)visible++;
   for(let b=0;b<3;b++){dst[j+b]=Math.round(src[k+b]*alpha/255);dst[r+b]=alpha;}
   dst[j+3]=dst[r+3]=255;
  }
 }
 g.putImageData(pixels,0,0);return {visible,png:dst.toDataURL().split(',')[1]};
 };
}
(async()=>{
 const engine=require(path.resolve(root,'tools/browser-dependencies.cjs')).chromium;
 const browser=await engine.launch({headless:true,executablePath:process.env.CHROME_PATH||'C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe'});
 const write=(file,bytes)=>fs.writeFileSync(path.join(base,file),bytes);
 try{
 const page=await browser.newPage();await page.evaluate(install,{images,hd});
 const template=read(path.join(base,'chen_0_cast.png.meta'));
 for(const job of jobs){
  const {visible,png}=await page.evaluate(j=>window.paint(j),job);
  assert(visible>150,job.name);job.visible=visible;
  write(job.name+'.png',Buffer.from(png,'base64'));
  write(job.name+'.png.meta',template.replace(/guid: [0-9a-f]+/,'guid: '+sha('MIG03/'+job.name).slice(0,32)));
 }
 const original=json(path.join(base,'weapons.json')).entries.filter(c=>!recipes[c.hero]);
 assert.equal(original.length,11);
 write('weapons.json',JSON.stringify({entries:original.concat(jobs.filter(c=>c.phase==='basic'))}));
 write('weaponDetails.json',JSON.stringify({entries:jobs.filter(c=>c.phase!=='basic')}));
 write('weaponDetails.json.meta',read(path.join(base,'weapons.json.meta')).replace(/guid: [0-9a-f]+/,'guid: '+sha('MIG03/details').slice(0,32)));
 console.log('WEAPONS_03',jobs.length);
 }finally{await browser.close();}
})().catch(e=>{console.error(e);process.exitCode=1});

