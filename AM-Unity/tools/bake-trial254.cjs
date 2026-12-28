'use strict';
// Convert the verified 2.5.4 trial scene and Spine clips. No network inputs.
const fs=require('node:fs'),path=require('node:path'),vm=require('node:vm'),crypto=require('node:crypto'),assert=require('node:assert/strict');
// node tools/bake-trial254.cjs [repository] [--check] [--mini]
// --check converts again in memory. No Unity project file is written.
// The source scripts run on a blank offline page, not in the game client.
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
const dst=path.resolve(__dirname,'../unity/Assets/Resources');
function save(n,data){const p=path.join(dst,n);if(check){assert(fs.readFileSync(p).equals(Buffer.from(data)),n);return}fs.mkdirSync(path.dirname(p),{recursive:true});fs.writeFileSync(p,data);
 if(n.endsWith('.png')&&!fs.existsSync(p+'.meta'))fs.writeFileSync(p+'.meta',fs.readFileSync(path.join(dst,'Units/meleeE.png.meta'),'utf8').replace(/^guid: .*$/m,'guid: '+crypto.createHash('md5').update(n).digest('hex')).replace(/maxTextureSize: \d+/g,'maxTextureSize: 4096'));}
function fn(n){let i=js.indexOf('function '+n+'(');assert(i>0,n);return js.slice(i,js.indexOf('\n}',i)+2)}
function sceneSetup(){
 function sRGB(v){return new THREE.Color(v).convertSRGBToLinear()}
 function arenaColor161(hex,scale=1){const c=sRGB(hex);return[c.r*scale,c.g*scale,c.b*scale]}
 function arenaLit162(options={}){return new THREE.MeshLambertMaterial({side:THREE.DoubleSide,...options})}
 function duelPoint220(p){return [(p.x+p.z)*Math.SQRT1_2,(p.z-p.x)*Math.SQRT1_2]}
 function mobileDevice149o(){return false}
 const renderer={capabilities:{maxTextureSize:4096}},scene=new THREE.Group();
}
async function main(){
 const {chromium}=require(path.join(root,'tools/browser-dependencies.cjs'));
 const browser=await chromium.launch({channel:'msedge',headless:true,args:['--mute-audio','--disable-background-networking','--use-angle=swiftshader','--enable-unsafe-swiftshader']});
 try{
 const page=await browser.newPage({serviceWorkers:'block'});await page.route('**/*',r=>r.abort());
 async function minimap(){
    const src=fs.readFileSync(path.join(dst,'Court254/Layer0.png')).toString('base64');
    const encoded=await page.evaluate(async ({src,map})=>{
      const lane=new Image();lane.src='data:image/png;base64,'+src;await lane.decode();
      const c=document.createElement('canvas');c.width=c.height=512;
      const ctx=c.getContext('2d');ctx.fillStyle='#1a1120';ctx.fillRect(0,0,512,512);
      ctx.translate(256,256);ctx.scale(256/(map.halfX||map.half),-256/(map.halfZ||map.half));
      ctx.save();ctx.rotate(Math.PI/4);
      ctx.fillStyle='#351323';ctx.fillRect(-128,-35,256,70);
      ctx.fillStyle='#a07450';ctx.fillRect(-127,-32.5,254,65);
      ctx.drawImage(lane,-126.46,-31.62,252.92,63.24);ctx.restore();
      for(const b of map.brushes){ctx.beginPath();ctx.ellipse(b.x,b.z,b.rx,b.rz,b.a,0,Math.PI*2);ctx.fillStyle='#445e49';ctx.fill()}
      return c.toDataURL().split(',')[1];
    },{src,map:MAP});
    save('Court254/Minimap.png',Buffer.from(encoded,'base64'));
 }
 if(process.argv.includes('--mini'))return await minimap();
 await page.addScriptTag({content:three});
 await page.addScriptTag({content:'const MAP='+JSON.stringify(MAP)+';'+sceneSetup.toString().slice(sceneSetup.toString().indexOf('{')+1,-1)+'\n'+['courtSeal231','paving231','court231','reliquaries231','arenaBatch161','bloodFont234'].map(fn).join('\n')});
 const grass=JSON.parse(frozen('assets/android-data1954-290ab83f741f19b37c2c3316ced6f8e6bad220b06522657dccdba4c13cc8f594.json'));
 await page.addScriptTag({content:"const ASSETS147="+JSON.stringify({grass:grass.grass})+",mapDecor=new THREE.Group(),SOLIDS=[],BRUSH_VIEW9={};"+fn("buildReed147").replace("new THREE.TextureLoader().load(ASSETS147.art.grass)","new THREE.Texture()")});
 // Transfer the rendered local map in world X/Z, preserving separate texture groups.
 // Triangle streams use 3 little-endian floats, RGBA8 and 2 little-endian UV floats.
 // Instanced grass is flattened so one mesh covers both brush sites.
 const parts=await page.evaluate(()=>{
 buildReed147();const plants=new THREE.Group();mapDecor.traverse(m=>{if(!m.isInstancedMesh)return;for(let i=0;i<m.count;i++){const q=new THREE.Mesh(m.geometry,m.material);m.getMatrixAt(i,q.matrix);q.matrixAutoUpdate=false;plants.add(q)}});
 const level=new THREE.Group();level.rotation.y=-Math.PI/4;paving231(level);court231(level);reliquaries231(level);const tower=bloodFont234();
 const rows=[];
 for(const root of [level,tower.g,plants]){root.updateMatrixWorld(true);root.traverse(o=>{
 if(!o.isMesh)return;
 const geo=(o.geometry.index?o.geometry.toNonIndexed():o.geometry.clone()).applyMatrix4(o.matrixWorld),a=geo.attributes,n=a.position.count;
 const data=new ArrayBuffer(n*24),v=new DataView(data);
 for(let i=0;i<n;i++){const k=i*24;
 for(let d=0;d<3;d++){v.setFloat32(k+d*4,a.position.array[i*3+d],true);const light=a.normal&&!o.material.map?.image?.width?Math.max(.45,.8+.2*a.normal.getY(i)-.12*a.normal.getX(i)):1;
 v.setUint8(k+12+d,Math.min(255,Math.round(255*Math.pow(Math.max(0,(a.color?.array[i*3+d]??1)*o.material.color.toArray()[d])*light,.45455))))}
 v.setUint8(k+15,255);v.setFloat32(k+16,a.uv?.getX(i)||0,true);v.setFloat32(k+20,a.uv?.getY(i)||0,true)}
 let b='';const bytes=new Uint8Array(data);for(let i=0;i<bytes.length;i+=8192)b+=String.fromCharCode(...bytes.subarray(i,i+8192));
 rows.push({name:o.name,type:root===plants?3:root===level?0:o.parent===tower.crys?2:1,data:btoa(b),texture:o.material.map?.image?.toDataURL().split(',')[1]});
 })}const blades=rows.filter(x=>x.type===3);return rows.filter(x=>x.type!==3).concat({name:"Reeds",type:0,data:btoa(blades.map(x=>atob(x.data)).join(""))})});parts[parts.length-1].texture=frozen(grass.art.grass).toString("base64");
 // Each batch starts with three int32 values: parent group, vertex count, texture index.
 const payload=[];for(let i=0;i<parts.length;i++){const p=parts[i],b=Buffer.from(p.data,'base64'),h=Buffer.alloc(12);h.writeInt32LE(p.type);h.writeInt32LE(b.length/24,4);h.writeInt32LE(p.texture?i:-1,8);payload.push(h,b);console.log(p.name,p.type,b.length/24);if(p.texture)save('Court254/Layer'+i+'.png',Buffer.from(p.texture,'base64'))}save('Court254/Scene.bytes',Buffer.concat(payload));
 await minimap();
 const decoder=read('art-source/talulah202/preview/spine-webgl-3.8.js','91ec70eca4973bb944622a24e9a64b37af7f48467fac960218c78909051bce0f').toString();
 const ctx=vm.createContext({console,Uint8Array,Int16Array,Float32Array,ArrayBuffer});vm.runInContext(decoder,ctx);const {spine}=ctx;
 // The original chest is a static Idle pose with duration zero. Give the sampler
 // a 1-second hold without changing its pose or its original death animation.
 const baker=fs.readFileSync(path.join(__dirname,'bake-actors254.cjs'),'utf8');await page.addScriptTag({content:decoder});await page.addScriptTag({content:baker.slice(baker.indexOf('async function bake('),baker.indexOf('async function main(')).replace('if(!animation||','if(animation&&actor.id==="dukeChest234"&&animation.duration===0)animation.duration=1;if(!animation||')});
 for(const [k,id,height,world]of [['touch','dukeTouch234',193,2.3],['gift','dukeGift234',595,3.7],['chest','dukeChest234',0,3.8]]){
 const paths=JSON.parse(js.match(new RegExp('"'+k+'":(\\{"atlas":[^}]+\\})'))[1]),data=Object.fromEntries(Object.entries(paths).map(([name,p])=>[name,frozen(p).toString(name==='atlas'?'utf8':'base64')]));
 const atlas=new spine.TextureAtlas(data.atlas,()=>({setFilters(){},setWraps(){},getImage(){return {width:1024,height:1024}}}));
 const rig=new spine.SkeletonBinary(new spine.AtlasAttachmentLoader(atlas)).readSkeletonData(new Uint8Array(Buffer.from(data.skel,'base64'))),available=rig.animations.map(a=>a.name);
 console.log(k,available,rig.height);
 const body={bottom:k==='gift'?-10:-5,centerX:0,height:height||rig.height||250},actor={id,battle:body,walk:body,companion:{height:body.height},contact:.16,names:['Idle','Move','Attack','Die'].map(name=>available.includes(name)?name:available.includes('Idle')?'Idle':available[0])};
 const r=await page.evaluate(args=>bake(args),{actor,assets:{battle:data,walk:data}});
 const c=r.meta.clips;c[6]=c[3];c[3]=c[0];r.meta.span=world*1.12;r.meta.bodyHeight=world;
 save('Units/'+id+'.png',Buffer.from(r.png,'base64'));save('Units/'+id+'.json',JSON.stringify(r.meta));
 }
 }finally{await browser.close()}
}
main().catch(e=>{console.error(e);process.exitCode=1});
