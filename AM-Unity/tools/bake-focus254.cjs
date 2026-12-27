'use strict';
// UNITY-MIG-15 • load the original frame triplets declared by the 2.5.4
// Q manifest. Use only our desktop sources. Output into an empty staging dir.
// node tools/bake-focus254.cjs <formal repo> <empty stage> [native-frames]
const fs=require('fs'),path=require('path'),crypto=require('crypto'),assert=require('assert/strict');
let png;try{png=require('pngjs')}catch{png=require(path.join(require('os').homedir(),'.cache/codex-runtimes/codex-primary-runtime/dependencies/node/node_modules/pngjs'))}
const {PNG}=png,sha=x=>crypto.createHash('sha256').update(x).digest('hex');
const get=f=>fs.readFileSync(f),json=f=>JSON.parse(get(f));
const repo=process.argv[2],out=process.argv[3];assert(repo&&out);
const src=json(path.join(repo,'art-source/theresis191/q-source.json'));
const frames=process.argv[4]||path.dirname(src.source),manifest={};
const keys=['q-wave','q-release','e-shield','e-orb','shade-wave-right','shade-wave-left','shade-wave-up','shade-wave-down'];
const effects=path.join(__dirname,'../unity/Assets/Resources/SkillFX/Regent');
fs.mkdirSync(out,{recursive:true});assert.equal(fs.readdirSync(out).length,0);
for(const key of keys){
 const dir=path.join(frames,key),meta=json(path.join(dir,'layout.json'));
 const {width:w,height:h,fps}=meta,count=key==='q-wave'?16:meta.frameCount;
 assert.equal(meta.key,key);assert(count%4===0);
 const hashes=[],pixels=[];
 let l=w,t=h,r=0,b=0;
 for(let k=0;k<count;k++){
  const [black,white,add]=[0,1,2].map(pass=>{
    const name=String(k).padStart(3,'0')+'-'+pass+'.png',buf=get(path.join(dir,name)),hash=sha(buf);
    hashes.push(hash);
    if(key==='q-wave')assert.equal(hash,src.sources[k*3+pass].sha256);
    const im=PNG.sync.read(buf);assert(im.width===w&&im.height===h);return im.data;
  });
  const f=Buffer.alloc(w*h*4);
  for(let i=0;i<f.length;i+=4){
    // Black is already premultiplied. A is independent coverage, never
    // multiply the separately authored emission by coverage a second time.
    f[i+3]=255-Math.max(0,white[i]-black[i],white[i+1]-black[i+1],white[i+2]-black[i+2]);
    for(let c=0;c<3;c++)f[i+c]=Math.min(255,black[i+c]+add[i+c]);
    if(f[i]+f[i+1]+f[i+2]+f[i+3]>0){
      const x=i/4%w,y=Math.floor(i/4/w);
      l=Math.min(x,l);r=Math.max(r,x+1);t=Math.min(t,y);b=Math.max(b,y+1);
    }
  }
  pixels.push(f);
 }
 assert(l<r&&t<b);
 if(key.startsWith('shade-')){
  l=Math.max(0,Math.floor((l-3)/4)*4);t=Math.max(0,Math.floor((t-3)/4)*4);
  r=Math.min(w,Math.ceil((r+3)/4)*4);b=Math.min(h,Math.ceil((b+3)/4)*4);
 }else{l=t=0;r=w;b=h}
 const width=r-l,height=b-t,cols=key==='e-shield'?8:4,rows=count/cols;
 const atlas=new PNG({width:width*cols,height:height*rows});
 assert(atlas.width<=4096 && atlas.height<=4096);
 pixels.forEach((f,n)=>{
   for(let y=0;y<height;y++){
    const offset=((t+y)*w+l)*4;
    f.copy(atlas.data,4*((Math.floor(n/cols)*height+y)*atlas.width+(n%cols)*width),offset,offset+width*4);
   }
 });
 const data=PNG.sync.write(atlas,{deflateLevel:6});
 fs.writeFileSync(path.join(out,key+'.png'),data);
 manifest[key]={w,h,count,fps,cols,rows,l,t,width,height,sha256:sha(data),inputSHA256:hashes};
}
fs.writeFileSync(path.join(out,'frames.json'),JSON.stringify(manifest,null,2)+'\n');
for(const [k,d] of Object.entries(manifest)) console.log(k,d.l,d.t,d.width,d.height,d.count);
