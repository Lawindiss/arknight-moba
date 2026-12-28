'use strict';
// UNITY-MIG-09 R2: isolated re-pack of the six supplied PC alpha + emission pairs.
// No upsampling. Q uses weighted area bins (384x240 -> 256x160), all others native.
const fs=require('node:fs'),path=require('node:path'),crypto=require('node:crypto'),assert=require('node:assert/strict');
let png;try{png=require('pngjs')}catch{png=require(path.join(require('node:os').homedir(),'.cache/codex-runtimes/codex-primary-runtime/dependencies/node/node_modules/pngjs'))}
const {PNG}=png,sha=b=>crypto.createHash('sha256').update(b).digest('hex');
const repo=path.resolve(process.argv[2]||'D:/CodexBuild/ark-moba-sync197'), load=p=>fs.readFileSync(p),json=p=>JSON.parse(load(p));
const baseline=json(path.join(repo,'docs/releases/2.5.4-source.json')),game=path.resolve(repo,baseline.game);
const rt=load(path.join(game,'assets',baseline.runtime));assert.equal(sha(rt),baseline.runtimeSHA256);const text=rt.toString('utf8');
// node bake-theresis-hd254.cjs <repo> <original-128px-dir> <review-output-dir>
assert(process.argv[3]&&process.argv[4],'Pass the 128px reference and a separate output directory');
const src=path.resolve(process.argv[3]),out=path.resolve(process.argv[4]);
assert(src!==out&&!out.toLowerCase().startsWith(path.resolve(__dirname,'../unity').toLowerCase()));
fs.mkdirSync(out,{recursive:true}); const records=[];
const entries=json(path.join(src,'index.json')).entries.filter(x=>x.source==='pc'&&x.hero==='theresis');assert.equal(entries.length,6);
for(const x of entries){
 const name=x.name+'.png', key=x.effects[0],mark='"'+key+'":{"key":"'+key+'"', at=text.indexOf(mark); assert.ok(at>=0);
 const start=at+key.length+3;let i=start, depth=0;
 do{if(text[i]==='{')depth++;if(text[i]==='}')depth--;i++}while(depth&&i<text.length);
 const spec=JSON.parse(text.slice(start,i)),v=spec.variants.pc; assert.equal(spec.key,key);
 const sources={};
 const readChannel=tag=>{const b=load(path.join(game,v[tag]));assert.equal(sha(b),path.basename(v[tag],'.png'));sources[tag]=v[tag];const im=PNG.sync.read(b);assert.equal(im.width,v.atlasWidth);assert.equal(im.height,v.atlasHeight);return im.data};
 const A=readChannel('alpha'),B=readChannel('additive'),raw=load(path.join(src,name)),prior=PNG.sync.read(raw);assert(prior.width===1024&&prior.height===512);
 const atlas=new PNG({width:2048,height:1024});atlas.data.fill(0);for(let j=3;j<atlas.data.length;j+=4)atlas.data[j]=255;
 const frames=[];assert.ok(v.width===256||v.width===384);assert.equal(v.padding,2);
 const height=v.height*256/v.width,pad=(256-height)/2;assert.ok(Number.isInteger(pad));
 for(let f=0;f<16;f++){
  const t=Math.floor(f*spec.frameCount/16); frames.push(t);
  const sx=(t%v.columns)*v.tileWidth+v.padding, sy=Math.floor(t/v.columns)*v.tileHeight+v.padding;
  for(let y=0;y<height;y++)for(let u=0;u<256;u++){
   let r=0,g=0,b=0,a=0;
   const full=v.width===256, xx=full?u:Math.floor(1.5*u),yy=full?y:Math.floor(1.5*y);
   for(let dy=0;dy<=(full?0:1);dy++)for(let dx=0;dx<=(full?0:1);dx++){
    const j=((sy+yy+dy)*v.atlasWidth+sx+xx+dx)*4;
    const w=full?1:((u%2===dx)?2:1)*((y%2===dy)?2:1)/9;
    a+=A[j+3]*w;
    r+=(A[j]*A[j+3]+B[j]*B[j+3])*w/255;
    g+=(A[j+1]*A[j+3]+B[j+1]*B[j+3])*w/255;
    b+=(A[j+2]*A[j+3]+B[j+2]*B[j+3])*w/255;
   }
   const k=((Math.floor(f/4)*256+y+pad)*2048+(f%4)*256+u)*4;
   atlas.data[k]=Math.min(255,Math.round(r));atlas.data[k+1]=Math.min(255,Math.round(g));atlas.data[k+2]=Math.min(255,Math.round(b));
   atlas.data[k+4096]=atlas.data[k+4097]=atlas.data[k+4098]=Math.round(a);
  }
 }
 const enc=PNG.sync.write(atlas); const file=path.join(out,name);
 const errors=[0,0],totals=[0,0],sums=[0,0],energyMin=[2,2],energyMax=[0,0];let maxCenter=0,maxMaskDelta=0;
 for(let f=0;f<16;f++){
  let px=0,py=0,ph=0,nx=0,ny=0,nh=0,old=[0,0],next=[0,0];
  for(let y=0;y<128;y++)for(let u=0;u<128;u++){
   const x0=f%4*128+u,y0=Math.floor(f/4)*128+y;
   for(let n=0;n<4;n++){
    const channel=n===3?1:0,shift=channel?512:0;
    const k0=(y0*1024+x0+shift)*4+n%3,k1=(2*y0*2048+2*(x0+shift))*4+n%3;
    const p=prior.data[k0],q=(atlas.data[k1]+atlas.data[k1+4]+atlas.data[k1+8192]+atlas.data[k1+8196])/4;
    errors[channel]+=Math.abs(p-q);totals[channel]+=p;sums[channel]+=q;old[channel]+=p;next[channel]+=q;
    if(channel){px+=p*u;py+=p*y;ph+=p;nx+=q*u;ny+=q*y;nh+=q;maxMaskDelta=Math.max(maxMaskDelta,Math.abs(p-q))}
   }
  }
  if(ph>=2550&&nh>0)maxCenter=Math.max(maxCenter,Math.hypot(px/ph-nx/nh,py/ph-ny/nh));
  for(let c=0;c<2;c++)if(old[c]>2550){const ratio=next[c]/old[c];energyMin[c]=Math.min(energyMin[c],ratio);energyMax[c]=Math.max(energyMax[c],ratio)}
 }
 const error=errors.map((e,i)=>e/totals[i]),ratio=sums.map((q,i)=>q/totals[i]);console.log(name,'old-cell centroid',maxCenter.toFixed(3),'max mask delta',maxMaskDelta,'abs errors',error.map(t=>t.toFixed(3)),'ratios',ratio.map(t=>t.toFixed(3)));
 fs.writeFileSync(file,enc);
 records.push({name,key,sources,frames,rawSize:[v.width,v.height],duration:x.duration,span:x.span,prior:sha(raw),candidate:sha(enc),error,ratio,energyMin,energyMax,maxCenter,maxMaskDelta});
}
fs.writeFileSync(path.join(out,'check.json'),JSON.stringify({runtime:sha(rt),scope:'Source pairs at native size or Q binned to 256x160. Left RGB=clamp(alpha.rgb*alpha.a+emission.rgb*emission.a); right mask=alpha.a. Compare 2x2 reductions to prior 128 cells; all ratios/errors are [premul RGB,mask]; centers in old pixels, frames over 10 mask pixels.',records},null,2)+'\n');

