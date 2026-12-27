'use strict';
// UNITY-MIG-14-R1. Repack the project's own PC alpha and additive channels
// for one premultiplied Unity draw per layer, preserving every source frame.
// node tools/bake-regent254.cjs <formal-repository> <empty-staging-folder>
const fs=require('node:fs'),path=require('node:path'),crypto=require('node:crypto'),assert=require('node:assert/strict');
let png;try{png=require('pngjs')}catch{png=require(path.join(require('node:os').homedir(),'.cache/codex-runtimes/codex-primary-runtime/dependencies/node/node_modules/pngjs'))}
const {PNG}=png,sha=data=>crypto.createHash('sha256').update(data).digest('hex');
const load=file=>fs.readFileSync(file),read=file=>load(file).toString('utf8');
assert(process.argv[2]&&process.argv[3]);
const repo=path.resolve(process.argv[2]),dir=path.resolve(process.argv[3]);
const spec=JSON.parse(read(path.join(repo,'docs/releases/2.5.4-source.json')));
const game=path.resolve(repo,spec.game),js=load(path.join(game,'assets',spec.runtime));
assert.equal(sha(js),spec.runtimeSHA256);
const text=js.toString('utf8'), template=read(path.join(__dirname,'../unity/Assets/Resources/SkillFX/theresis_0_cast.png.meta'));
const keys=['q-cast','q-ground','q-release','q-wave','e-orb','e-orb-buff','e-shield','shade-cast','shade-range','shade-release','shade-release-up','shade-wave-right','shade-wave-left','shade-wave-up','shade-wave-down'];
const records=[];
fs.mkdirSync(dir,{recursive:true});assert.equal(fs.readdirSync(dir).length,0);
for(const key of keys){
  const at=text.indexOf('"'+key+'":{"key":"'+key+'"');assert(at>=0,key);
  const start=at+key.length+3;let end=start,level=0;
  do{if(text[end]==='{')level++;if(text[end]==='}')level--;end++;assert(end<=text.length)}while(level);
  const source=JSON.parse(text.slice(start,end)),v=source.variants.pc;
  const {frameCount:frames,fps}=source,{width:w,height:h}=v;
  const cols=frames>32?8:4,rows=frames/cols;
  assert(Number.isInteger(rows)&&w*cols*2<=4096&&h*rows<=2048);
  function channel(id){
    const data=load(path.join(game,v[id]));assert.equal(sha(data),path.basename(v[id],'.png'));
    const im=PNG.sync.read(data);
    assert.equal(im.width,v.atlasWidth);assert.equal(im.height,v.atlasHeight);return im.data;
  }
  const alpha=channel('alpha'),add=channel('additive');
  const atlas=new PNG({width:w*cols*2,height:h*rows}),pixels=atlas.data;
  let visible=0;
  for(let f=0;f<frames;f++){
    const ox=(f%v.columns)*v.tileWidth+v.padding,oy=Math.floor(f/v.columns)*v.tileHeight+v.padding;
    assert(ox+w<=v.atlasWidth && oy+h<=v.atlasHeight);
    let lit=0;
    for(let y=0;y<h;y++) for(let x=0;x<w;x++){
      const i=((oy+y)*v.atlasWidth+ox+x)*4;
      const j=((Math.floor(f/cols)*h+y)*atlas.width+(f%cols)*w+x)*4;
      const m=j+4*cols*w;
      for(let c=0;c<3;c++){
        pixels[j+c]=Math.min(255,Math.round((alpha[i+c]*alpha[i+3]+add[i+c]*add[i+3])/255));
        pixels[m+c]=alpha[i+3];
      }
      pixels[m+3]=pixels[j+3]=255;
      if(pixels[j]+pixels[j+1]+pixels[j+2]>12||pixels[m]>10)lit++;
    }
    if(lit)visible++;
  }
  assert(visible>0,key);
  const file=path.join(dir,key+'.png'),enc=PNG.sync.write(atlas,{deflateLevel:5});
  fs.writeFileSync(file,enc);
  fs.writeFileSync(file+'.meta',template.replace(/^guid: .*$/m,'guid: '+sha('PC/Regent/'+key).slice(0,32)).replaceAll('maxTextureSize: 2048','maxTextureSize: 4096'));
  records.push({key,frames,fps,cols,rows,w,h,visible,sha256:sha(enc),alpha:v.alpha,additive:v.additive});
}
console.log(JSON.stringify({runtime:spec.runtimeSHA256,records},null,2));
