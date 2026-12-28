'use strict';
// node tools/bake-skycourt220.cjs REPO [OUTPUT] [--check]
const fs=require('node:fs'),path=require('node:path'),crypto=require('node:crypto'),assert=require('node:assert/strict');
const check=process.argv.includes('--check');
const root=path.resolve(process.argv.slice(2).find(s=>!s.startsWith('--'))||'D:/CodexBuild/ark-moba-sync197');
const read=(name,sha)=>{
  const b=fs.readFileSync(path.join(root,name));
  if(sha)assert.equal(crypto.createHash('sha256').update(b).digest('hex'),sha,name);
  return b;
};
const source=JSON.parse(read('docs/releases/2.5.4-source.json','b73edbce3e73d0ffd2224498aa2d537bfad1d2c213d71600207e2a94275ed368'));
const files=JSON.parse(read('docs/releases/2.5.4-files.json',source.fileInventorySHA256)).files;
function frozen(file){
  assert(file.startsWith('assets/')&&Object.hasOwn(files,file),file);
  return read(path.join(source.game,file),files[file].sha256);
}

const js=frozen('assets/release2540-f600154772715d40.js').toString(),three=frozen('assets/72c8a8302444fb39cb8e04be1f556b2fdca798e606a99b4b37c8cfe3e3ee3272.js').toString();
const MAP=JSON.parse(read(path.join(source.game,'lan-config.json'),files['lan-config.json'].sha256)).maps17['prts-duel149h'].map;

// Restore the deck, city, garden, fountains, both chapels and the original brushes
// from a pinned Windows release. This exports the actual geometry, not a screenshot.
// Offline only. No game process, remote assets or scene edits are required.
const dst=path.resolve(process.argv[3] && !process.argv[3].startsWith('--')?process.argv[3]:path.join(__dirname,'../unity/Assets/Resources/SkyCourt220'));
function save(name,data){
 const p=path.join(dst,name);
 if(check)assert(fs.readFileSync(p).equals(Buffer.from(data)),name);
 else {fs.mkdirSync(dst,{recursive:true});fs.writeFileSync(p,data);}
}
function fn(n){
 let i=js.indexOf('function '+n+'(');assert(i>0,n);
 return js.slice(i,js.indexOf('\n}',i)+2);
}
async function convert(){
 const {chromium}=require(path.join(root,'tools/browser-dependencies.cjs'));
 const browser=await chromium.launch({channel:'msedge',headless:true,args:['--mute-audio','--disable-background-networking','--disable-gpu']});
 try{
 const page=await browser.newPage({serviceWorkers:'block'});await page.route('**/*',r=>r.abort());
 await page.addScriptTag({content:three});
 const leafPath=js.match(/functionalBrushImage162=await loadImage\("(assets\/[0-9a-f]+\.png)"\)/)[1];
 const leaves=frozen(leafPath);
 const brushStart=js.indexOf('buildReed147=function(){');
 assert(brushStart>0 && !MAP.layout185);
 const brush='function buildReed147()'+js.slice(brushStart+'buildReed147=function()'.length,js.indexOf('\n};',brushStart)+2);
 const edge=js.match(/ edge\(b,t\)\{const c=Math\.cos\(b\.a\|\|0\).*?\};\}/)[0];
 const terrain=js.slice(js.indexOf('const Arena160=(()=>{'));
 const helpers=['inside','segment'].map(n=>terrain.split('function '+n+'(')[1].split('\n')[0]).map((tail,i)=>'function '+(i?'segment':'inside')+'('+tail);
 const names=['arenaBatch161','lateranoRose216','duelFont220','duelPaving220','duelGardens220','duelSkycity220','duelChapels220','cloudSea216','fountainOutline166','fountainPoint166','fountainGeometry166','buildTerracedFountains166'];
 const prelude=[
  'const MAP='+JSON.stringify(MAP)+',functionalBrushImage162={width:1024};',
  ...helpers,'const Arena160={inside,segment},BRUSH9={'+edge+'};',
  'const mapDecor=new THREE.Group(),scene=new THREE.Group(),SOLIDS=MAP.solids23,BRUSH_VIEW9={},STRUCTURES18={fountains:[]},LAN={active:false};',
  'const renderer={capabilities:{maxTextureSize:8192,getMaxAnisotropy:()=>8}},mobileDevice149o=()=>false,duelActive220=()=>true,sanguineActive231=()=>false;',
  'const FOUNTAIN18={source28:(m,t)=>m.fountains28.find(q=>q.team===t)},arenaReleaseFountains161=()=>{},fountainTeam18=()=>{};',
  'const identity=x=>x,arenaFountainOwner179=()=>({geometry:identity,material:identity,texture:identity});',
  'function sRGB(v){return new THREE.Color(v).convertSRGBToLinear()}',
  ...['arenaColor161','arenaLit162','duelPoint220','fountainPolygon166'].map(n=>fn(n).split('\n')[0]),
  ...names.map(fn),
  brush
 ].join('\n');
 await page.evaluate(src=>{(0,eval)(src+'\nObject.assign(window,{MAP,mapDecor,scene,renderer,buildReed147,duelPaving220,duelGardens220,duelSkycity220,duelChapels220,cloudSea216,buildTerracedFountains166});')},prelude);
 const report=await page.evaluate(()=>{
   const root=new THREE.Group();root.rotation.y=-Math.PI/4;mapDecor.add(root);
   const floor=duelPaving220(root),gardens=duelGardens220(root),city=duelSkycity220(root),chapels=duelChapels220(root);
   const sky=cloudSea216(root);
   buildReed147();buildTerracedFountains166();
   mapDecor.updateMatrixWorld(true);
   const paving=root.children[0].material.map.image;
   const charts=document.createElement('canvas');charts.width=charts.height=512;
   const c=charts.getContext('2d');
   c.fillStyle='#37575d';c.fillRect(0,0,512,512);
   c.translate(256,256);c.scale(256/(MAP.halfX||MAP.half),-256/(MAP.halfZ||MAP.half));
   c.save();c.rotate(Math.PI/4);c.fillStyle='#e7ca8b';c.fillRect(-127.2,-32.1,254.4,64.2);
   c.drawImage(paving,-126.46,-31.62,252.92,63.24);c.restore();
   for(const b of MAP.brushes){c.beginPath();c.ellipse(b.x,b.z,b.rx,b.rz,b.a,0,Math.PI*2);c.fillStyle='#376447';c.fill()}
   const textures={Deck:paving,Sky:scene.background.image,Minimap:charts};
   const groups=new Map(), objects=[];
   function append(o,world,instanceLight=1){
     const mat=o.material;
     if(!o.isMesh||mat.transparent)return;
     const g=o.geometry.clone().applyMatrix4(world),a=g.attributes;
     const canvas=mat.map?.image;
     let layer=4;
     if(o.isInstancedMesh)layer=1;
     else if(canvas===paving)layer=0;
     else if(canvas){let side=o.parent.userData.fountain18; if(!side)throw Error(o.name);textures['Terrace'+side]=canvas;layer=side==='A'?2:3;}
     else if(mat.userData.cliff216)layer=5;
     // A common atlas-free buffer for each material family. UVs are needed
     // only for the deck, cutout grass and terraces; diffuse colours are linear.
     if(!groups.has(layer))groups.set(layer,{verts:[],idx:[],stride:layer<=3?28:20});
     const row=groups.get(layer),start=row.verts.length/row.stride;
     const count=a.position.count,block=new Uint8Array(count*row.stride),buf=new DataView(block.buffer);
     const tint=mat.color.toArray();
     for(let i=0;i<count;i++){
       let k=i*row.stride;
       for(let d=0;d<3;d++){
          const pos=a.position.array[i*3+d];if(!Number.isFinite(pos))throw Error('Non-finite position');
          buf.setFloat32(k+4*d,pos,true);
          let rgb=instanceLight*tint[d]*(mat.vertexColors&&a.color?a.color.array[3*i+d]:1);
          // Preserve precision in dark stone and foliage using gamma-encoded RGB.
          block[k+12+d]=Math.min(255,Math.round(255*Math.sqrt(Math.max(0,rgb))));
          buf.setInt8(k+16+d,Math.round(127*(a.normal?.array[i*3+d]||0)));
       }
       block[k+15]=mat.isMeshBasicMaterial?0:255;block[k+19]=0;
       if(row.stride===28){buf.setFloat32(k+20,a.uv.getX(i),true);buf.setFloat32(k+24,a.uv.getY(i),true)}
     }
     for(let i=0;i<block.length;i++)row.verts.push(block[i]);
     for(let i=0;i<(g.index?g.index.count:count);i++)row.idx.push(start+(g.index?g.index.getX(i):i));
     g.computeBoundingBox();
     if(o.name&&!o.isInstancedMesh)objects.push({name:o.name,bounds:g.boundingBox,layer});
     g.dispose();
   }
   mapDecor.traverse(o=>{
     if(!o.isMesh)return;
     if(!o.isInstancedMesh)return append(o,o.matrixWorld);
     let inst=new THREE.Matrix4();
     for(let i=0;i<o.count;i++){o.getMatrixAt(i,inst);append(o,inst.premultiply(o.matrixWorld),o.instanceColor.getX(i))}
   });
   function encode(bytes){let s='';for(let i=0;i<bytes.length;i+=8192)s+=String.fromCharCode(...bytes.subarray(i,i+8192));return btoa(s)}
   const batches=[];
   window.skyLayers=[];
   for(const [layer,row] of [...groups].sort(([a],[b])=>a-b)){
      const vertices=row.verts.length/row.stride;
      const indices=row.idx.length;
      const payload=new Uint8Array(12+row.verts.length+indices*4),v=new DataView(payload.buffer);
      v.setUint32(0,layer,true);v.setUint32(4,vertices,true);v.setUint32(8,indices,true);
      payload.set(row.verts,12);
      for(let i=0;i<indices;i++)v.setUint32(12+row.verts.length+i*4,row.idx[i],true);
      window.skyLayers.push(encode(payload));
      batches.push({layer,vertices,indices,bytes:payload.length});
   }
   window.skyTexture=n=>textures[n].toDataURL().split(',')[1];
   return {revision:THREE.REVISION,map:MAP.id,floor,gardens,city,chapels,sky,grass:buildReed147.count,objects,batches,textures:Object.keys(textures)};
 });
 console.log(JSON.stringify({...report,objects:undefined}));
 assert.deepEqual(report.floor,[8192,2048]);assert.equal(report.chapels.chapels,2);
 assert.deepEqual(report.batches.map(x=>x.layer),[0,1,2,3,4,5]);
 assert(report.grass>0);
 const payload=[];
 for(let i=0;i<report.batches.length;i++){
    const b=Buffer.from(await page.evaluate(i=>window.skyLayers[i],i),'base64');
    assert.equal(b.length,report.batches[i].bytes);payload.push(b);
 }
 save('Scene.bytes',Buffer.concat(payload));
 for(const name of report.textures){
    const data=Buffer.from(await page.evaluate(name=>window.skyTexture(name),name),'base64');
    save(name+'.png',data);
 }
 save('Reeds.png',leaves);
 report.grassTexture=crypto.createHash('sha256').update(leaves).digest('hex');
 console.log('SKYCOURT_OFFLINE_OK '+report.grassTexture);
 if(process.argv.includes('--report'))fs.writeFileSync(path.join(dst,'../sky-report.json'),JSON.stringify(report,null,2));
 }finally{await browser.close()}
}
convert().catch(err=>{console.error(err);process.exitCode=1});
