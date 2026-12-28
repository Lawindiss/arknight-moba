'use strict';
// UNITY-MIG-09 R1. node tools/bake-legacy-hd254.cjs <external review directory> [id ...]
// Set ASH_ACTORS08 to the frozen 160px reference directory (default ../actors08
// beside output). All colored pixels are rasterized from verified Spine inputs.
// 08 alpha moments over 24 frames determine one camera transform per motion.
// Preserve 08 clip metadata; large contour deviations and cutoffs are rejected.
// Long locomotion loops use the two-cycle intervals matching Preview 08.
// Jian's opening pose in Skill_3_End is hidden at t=0. The 08 first sprite
// is visible, corresponding to 0.875/24 duration; keep frames 1..23 unchanged.
const path=require('node:path'),fs=require('node:fs'),vm=require('node:vm'),assert=require('node:assert/strict'),crypto=require('node:crypto');
const root=path.resolve(process.env.ASH_REPO||'D:/CodexBuild/ark-moba-sync197');
const am=path.resolve(__dirname,'..');
assert(process.argv[2],'Explicit staging folder required');const dest=path.resolve(process.argv[2]);
assert(!dest.toLowerCase().startsWith(am.toLowerCase()),'Stage outside the project');
fs.mkdirSync(dest,{recursive:true});
const sha=b=>crypto.createHash('sha256').update(b).digest('hex');
function read(fn,digest){const data=fs.readFileSync(path.join(root,fn));if(digest)assert.equal(sha(data),digest);return data}
const src=JSON.parse(read('docs/releases/2.5.4-source.json','b73edbce3e73d0ffd2224498aa2d537bfad1d2c213d71600207e2a94275ed368'));
const inventory=JSON.parse(read('docs/releases/2.5.4-files.json',src.fileInventorySHA256)).files;
function asset(fn){assert(Object.hasOwn(inventory,fn)&&/^assets\/[\w.-]+$/.test(fn),fn);return read(path.join(src.game,fn),inventory[fn].sha256)}
const decoder=read('art-source/talulah202/preview/spine-webgl-3.8.js','91ec70eca4973bb944622a24e9a64b37af7f48467fac960218c78909051bce0f').toString();
const folder=path.resolve(process.env.ASH_ACTORS08||path.join(dest,'../actors08'));
assert(!dest.toLowerCase().startsWith(path.join(am,'unity').toLowerCase()) && dest!==folder && fs.existsSync(folder), 'Must use isolated output and an existing 08 reference directory');
const ids=fs.readdirSync(folder).filter(f=>f.endsWith('.json')).map(f=>f.split('.')[0]).filter(id=>!id.startsWith('enemy')&& !['chongyue','hellagur','qiubai','crownslayer','talulah','kaltsit','lee','magallan','ray','skadi'].includes(id));
const actors=Object.fromEntries(ids.map(id=>[id,JSON.parse(fs.readFileSync(path.join(folder,id+'.json')))]));
const specs={};
const ctx=vm.createContext({console,Uint8Array,Uint16Array,Float32Array,ArrayBuffer});
vm.runInContext(decoder,ctx);const {spine}=ctx;
const models=new Map();
for(const file of Object.keys(inventory).filter(k=>/assets\/(?:release2540-.*\.js|.*\.json)$/.test(k))){
 const script=asset(file).toString();if(!script.includes('.skel')&&!script.includes('.bin'))continue;
 for(const match of script.matchAll(/(?:["']?([\w]{1,42})["']?:\s*)?\{[^{}]{0,420}?["']?skel["']?:["']assets\/[\w.-]+["'][^{}]{0,420}?\}/g)){
   const block=match[0], tag=match[1];
   const ref=k=>block.match(new RegExp('["\\x27]?'+k+'["\\x27]?:["\\x27](assets/[\\w.-]+)'))?.[1];
   const skel=ref('skel'),atlas=ref('atlas'),png=ref('png');
   if(!skel||!atlas||!png||models.has(png))continue;
   const bytes=asset(skel);if(!bytes.subarray(0,64).includes(Buffer.from('3.8.')))continue;
   const im=asset(png);const dim={width:im.readUInt32BE(16),height:im.readUInt32BE(20)};
   try{
     const a=new spine.TextureAtlas(asset(atlas).toString(),()=>({getImage:()=>dim,setFilters(){},setWraps(){}}));
     const d=new spine.SkeletonBinary(new spine.AtlasAttachmentLoader(a)).readSkeletonData(new Uint8Array(bytes));
     models.set(png,{tag,skel,atlas,png,clips:Object.fromEntries(d.animations.map(a=>[a.name,a.duration]))});
   }catch(e){console.warn('skip',tag,e.message)}
 }
}

const valid=(m,c)=>Math.abs(m.clips[c.name]-c.duration)<.00001;
const selected={};
for(const [id,spec] of Object.entries(actors)){
 const entries=spec.clips.map(c=>[...models.values()].filter(m=>valid(m,c)));
 const all=entries[0].filter(m=>entries.every((row,i)=>i===1||row.includes(m)));
 const b=all.length===1?all[0]:all.find(m=>m.tag===id);
 let w=entries[1].find(m=>m.tag===id+'Build'||m.tag===id+'186Walk'||id==='viviana'&&m.tag==='walk'||id==='ulpian'&&m.tag==='build'||id==='theresis'&&m===b||id==='texas2'&&m.skel.startsWith('assets/9a9b42'));
 if(!b||!w){console.log('missing',id,b?.tag,w?.tag);continue}
 selected[id]={battle:b,walk:w}
}
const srcBaker=fs.readFileSync(path.join(__dirname,'bake-actors254.cjs'));
assert.equal(sha(srcBaker),'d2c4bd061f9a6db371de556e8223c41e0e18ae43803e6245d11d95b30fc4dced');
let baker=srcBaker.toString().split('async function main(')[0];
baker=baker.slice(baker.indexOf('async function bake(')).replace('cell=160,N=24','cell=256,N=24')
.replace('f*animation.duration/N','(row===1&&actor.id==="dusk"?14.25+f/4:row===1&&actor.id==="wisdel"?6.25+f/3:row===1&&actor.id==="haruka"?0.375+f/3:actor.id==="jian"&&row===5&&f===0 ? 0.875 : f)*animation.duration/N')
.replace('const clips=[],audit=[];', "const clips=[],audit=[];const old=new Image();old.src='data:image/png;base64,'+actor.reference;await old.decode();const ref=canvas(24*160,160).getContext('2d',{willReadFrequently:true});")
.replace('const cx=rig.centerX,cy=rig.bottom;', 'const cx=0,cy=0;')
.replace(/if\(row===1&&!compact\)for.+?\n      for\(const slot/s,'for(const slot')
.replace('if(row===7&&name===actor.names[0]){','const dup=actor.names.findIndex((n,i)=>i<row && n===name && i!==1);if(dup>=0){').replace('drawImage(target,0,0,W','drawImage(target,0,dup*cell,W').replace('clips[0]});audit.push({...audit[0]','clips[dup]});audit.push({...audit[dup]')
.replace(/const size=Math.max\(right-left.+?dst\.imageSmoothingQuality/s, '('+align.toString()+')\nPLACEHOLDER')
.replace('('+align.toString()+')\nPLACEHOLDER',align.toString().split('{').slice(1).join('{').slice(0,-1)+'\n    dst.imageSmoothingQuality')
.replace('audit.push({name,occupied,border});','audit.push({name,occupied,border,meanError,maxError,sourceSpan:size});')
.replace('const attackPoint=compact&&clips[2]?.name!==\'Attack\' ? .35 : actor.contact/clips[2].duration;', 'const attackPoint=actor.spec.attackPoint||.35;')
.replace('const meta={clips,attackPoint};','const meta=actor.spec;')
.replace('const heightRatio=1.12;', 'const heightRatio=1.12;');
function align(){
    ref.clearRect(0,0,3840,160);ref.drawImage(old,0,160*row,3840,160,0,0,3840,160);
    const legacy=ref.getImageData(0,0,3840,160).data;
    function moments(bytes,n){
      const d=[];for(let f=0;f<N;f++){
        let sx=0,sy=0,S=0,q=0;
        for(let j=0;j<n;j++)for(let i=0,off=4*((j*N+f)*n)+3;i<n;i++,off+=4){
          const a=bytes[off];if(a<=3)continue;
          sx+=a*i;sy+=a*j;S+=a;q+=(i*i+j*j)*a;
        }
        if(!S){d.push(null);continue;}
        d.push({x:sx/S+.5,y:sy/S+.5,sigma:Math.sqrt(q/S-(sx*sx+sy*sy)/(S*S)),S})
      }return d
    }
    const base=moments(legacy,160),raws=moments(rgba,side);
    const used=raws.map((a,i)=>[a,base[i]]).filter(([a,b])=>a&&b&&a.S>60000&&b.S>30000);
    const med=vs=>vs.sort((a,b)=>a-b)[vs.length>>1];
    const ratio=med(used.map(([a,b])=>a.sigma/b.sigma));
    const size=ratio*160, x0=med(used.map(([a,b])=>a.x-b.x*ratio)),y0=med(used.map(([a,b])=>a.y-b.y*ratio));
    const errors=used.map(([a,b])=>Math.hypot((a.x-x0)/ratio-b.x,(a.y-y0)/ratio-b.y,a.sigma/ratio-b.sigma));
    const meanError=errors.reduce((a,b)=>a+b,0)/errors.length,maxError=Math.max(...errors);
    const clip=actor.spec.clips[row];
    if(!Number.isFinite(meanError))throw Error('Invisible '+name);
}
function pack(m){return {png:asset(m.png).toString('base64'),atlas:asset(m.atlas).toString(),skel:asset(m.skel).toString('base64')}}
async function main(){
 const {chromium}=require(path.join(root,'tools/browser-dependencies.cjs'));
 const browser=await chromium.launch({channel:'msedge',headless:true,args:['--mute-audio','--disable-background-networking','--use-angle=swiftshader','--enable-unsafe-swiftshader']});
 const order=process.argv.slice(3).length?process.argv.slice(3):Object.keys(selected);
 for(const name of ['Actors','Review'])fs.mkdirSync(path.join(dest,name),{recursive:true});
 try{
 async function worker(){
  for(let id;id=order.shift();){
   const page=await browser.newPage({serviceWorkers:'block'});
   try{
    await page.route('**/*',r=>r.abort());
    await page.addScriptTag({content:decoder});await page.addScriptTag({content:baker});
    const spec=actors[id],models=selected[id],old=fs.readFileSync(path.join(folder,id+'.png'));
    const result=await page.evaluate(arg=>bake(arg),{actor:{id,spec,reference:old.toString('base64'),battle:{height:1},walk:{height:1},names:spec.clips.map(c=>c.name)},assets:{battle:pack(models.battle),walk:pack(models.walk)}});
    const png=Buffer.from(result.png,'base64');
    const base=path.join(dest,'Review',id);
    const mean=Math.max(...result.audit.map(c=>c.meanError)),worst=Math.max(...result.audit.map(c=>c.maxError));
    const parity=mean<1&&worst<4;
    fs.writeFileSync(base+'.json',JSON.stringify({id,models,sourceSha:sha(old),outputSha:sha(png),parity,mean,worst,checks:result.audit},null,2));
    fs.writeFileSync(base+'.png',Buffer.from(result.preview,'base64'));
    if(!parity)continue;const output=path.join(dest,'Actors',id);
    fs.writeFileSync(output+'.png',png);if(parity)fs.copyFileSync(path.join(folder,id+'.json'),output+'.json');
    console.log('done',id,mean.toFixed(2),worst.toFixed(2),parity);
   }catch(e){console.error('ERROR',id,e.message.slice(0,230))}finally{await page.close()}
  }
 }
 await Promise.all([worker(),worker(),worker()]);
 }finally{await browser.close()}
}
main().catch(e=>{console.error(e);process.exitCode=1});
