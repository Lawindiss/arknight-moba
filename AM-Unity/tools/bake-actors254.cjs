'use strict';
// Offline conversion of operator Spine 3.8 frames supplied with the verified 2.5.4 project.
// node tools/bake-actors254.cjs [--root=...] [--out=...] [--spec=...] [--check] [id ...]
// --check re-renders in memory and compares all staged files without writing.
// --spec accepts {actors:[{id,battle:{skel,atlas,png,height,bottom,centerX},walk:{...},
//   names:[Idle,Move,Attack,Q,secondary,R,Die,Pose],contact:<attack time in seconds>}]}
// Paths must be present in the frozen inventory. Output is staged outside Unity.
const fs=require('node:fs'),path=require('node:path'),crypto=require('node:crypto'),assert=require('node:assert/strict');
const args=process.argv.slice(2),option=k=>args.find(a=>a.startsWith('--'+k+'='))?.slice(k.length+3);
const root=path.resolve(option('root')||'D:/CodexBuild/ark-moba-sync197');
const out=path.resolve(option('out')||path.join(__dirname,'../../../actors-stage'));
const sha=b=>crypto.createHash('sha256').update(b).digest('hex');
function verified(file,hash){
  const bytes=fs.readFileSync(file);
  assert.equal(sha(bytes),hash,'Source fingerprint '+file);
  return bytes;
}
const read=(relative,hash)=>verified(path.join(root,relative),hash);
const source=JSON.parse(read('docs/releases/2.5.4-source.json','b73edbce3e73d0ffd2224498aa2d537bfad1d2c213d71600207e2a94275ed368'));
const inventory=JSON.parse(read('docs/releases/2.5.4-files.json',source.fileInventorySHA256)).files;
const decoder=read('art-source/talulah202/preview/spine-webgl-3.8.js','91ec70eca4973bb944622a24e9a64b37af7f48467fac960218c78909051bce0f').toString();
function op250(){
  const meta=JSON.parse(read('art-source/op250/metadata.json','12c0f2f18acca458d7afbee8cd63ca45c8cee18e356d2df3cbcb0ce588f91652'));
  const origins=JSON.parse(read('art-source/op250/provenance.json','39c8f4d8536668a63dbc8fdd63913ed905d2a585ef7abc88145d82cbb0477dc5'));
  for(const model of Object.values(meta.models))for(const name of Object.values(model)){
    const inputs=origins.files[path.basename(name)];
    assert(inputs?.length&&inputs.every(row=>Object.hasOwn(origins.archives,row.archive)),'Unattributed asset: '+name);
  }
  const model=k=>({...meta.models[k],...meta.rigs[k]});
  return {archives:origins.archives,actors:Object.entries(meta.heroes).map(([id,hero])=>{
    const battle=model(id+'250'),walk=model(id+'Walk250');
    const [q,s,third,fourth]=hero.motions;
    // OP250_CLIENT.slotOrder is [0,1,3,2] for four-slot operators.
    return {id,battle,walk,contact:battle.contact,names:['Idle','Move',battle.attack,q,s,fourth||third,'Die',fourth?third:'Idle']};
  })};
}
const spec=option('spec')?JSON.parse(fs.readFileSync(option('spec'))):op250();
const ids=args.filter(a=>!a.startsWith('--'));
const actors=spec.actors.filter(a=>!ids.length||ids.includes(a.id));
assert(actors.length&&ids.every(id=>actors.some(a=>a.id===id)));
function load(rig){
  const data={};
  for(const key of ['atlas','skel','png']){
    const name=rig[key];
    assert(/^assets\/[\w.-]+$/.test(name)&&Object.hasOwn(inventory,name),name);
    const b=read(path.join(source.game,name),inventory[name].sha256);
    if(key==='skel')assert(b.subarray(0,64).includes(Buffer.from('3.8.')),name);
    data[key]=b.toString(key==='atlas'?'utf8':'base64');
  }
  return data;
}
async function bake({actor,assets}){
  const cell=160,N=24,W=N*cell,H=8*cell;
  const compact=!!actor.companion,rows=compact?actor.names.length:8;
  function canvas(w,h){const c=document.createElement('canvas');c.width=w;c.height=h;return c}
  const target=canvas(W,H),dst=target.getContext('2d',{willReadFrequently:true});
  const proof=canvas(6*cell,H),proofCtx=proof.getContext('2d');
  const raw=canvas(400,400);
  const gl=raw.getContext('webgl',{alpha:true,antialias:true,premultipliedAlpha:true,preserveDrawingBuffer:true});
  if(!gl)throw Error('WebGL unavailable');
  // Preserve straight-alpha source RGB and composite coverage once for export to transparent PNG.
  gl.blendFunc=(src,dst)=>gl.blendFuncSeparate(src,dst,gl.ONE,gl.ONE_MINUS_SRC_ALPHA);
  const scene=new spine.webgl.SceneRenderer(raw,gl,false);
  scene.camera.setViewport(raw.width,raw.height);
  gl.viewport(0,0,raw.width,raw.height);
  const models={};
  for(const [which,data] of Object.entries(assets)){
    const img=new Image();
    img.src='data:image/png;base64,'+data.png;await img.decode();
    let page=img;
    if(actor.companion?.premultiplied){
      // Convert the project's premultiplied trap atlas to the straight-alpha
      // convention of this renderer. Clamp compression residue at transparent edges.
      const ctx=canvas(img.width,img.height).getContext('2d');
      ctx.drawImage(img,0,0);
      page=ctx.getImageData(0,0,img.width,img.height);
      for(let i=0;i<page.data.length;i+=4)for(let k=0;k<3;k++){
        const a=page.data[i+3];
        page.data[i+k]=a?Math.min(a,page.data[i+k])*255/a:0;
      }
    }
    const atlas=new spine.TextureAtlas(data.atlas,()=>new spine.webgl.GLTexture(gl,page));
    if(atlas.pages.length!==1)throw Error('Expected one atlas page');
    const bytes=Uint8Array.from(atob(data.skel),c=>c.charCodeAt(0));
    models[which]=new spine.SkeletonBinary(new spine.AtlasAttachmentLoader(atlas)).readSkeletonData(bytes);
  }
  const clips=[],audit=[];
  const heightRatio=1.12; // 89% nominal standing height at the existing 7.5-unit actor span
  for(let row=0;row<rows;row++){
    const key=row===1?'walk':'battle',name=actor.names[row],rig=actor[key],data=models[key];
    if(row===7&&name===actor.names[0]){
      dst.drawImage(target,0,0,W,cell,0,row*cell,W,cell);
      clips.push({...clips[0]});audit.push({...audit[0]});continue;
    }
    const animation=data.findAnimation(name);
    if(!animation||!(animation.duration>0||compact&&animation.duration===0))throw Error(actor.id+' missing '+key+' '+name);
    const sk=new spine.Skeleton(data);
    const pose=f=>{
      sk.setToSetupPose();
      animation.apply(sk,0,f*animation.duration/N,false,[],1,spine.MixBlend.setup,spine.MixDirection.mixIn);
      sk.updateWorldTransform();
    };
    // A single camera per clip avoids per-frame jumps. Measure geometry, then fit visible pixels.
    const cx=rig.centerX,cy=rig.bottom;
    if(!Number.isFinite(cx+cy+rig.height)||!(rig.height>0))throw Error('Missing reference body '+key);
    let l=cx,r=cx,b=cy,t=cy;
    const feet=[[],[]];
    for(let f=0;f<N;f++){
      pose(f);
      if(row===1&&!compact)for(const [i,side]of ['L','R'].entries()){
        const bone=rig.feet?.[i]?sk.findBone(rig.feet[i]):sk.findBone('F_'+side+'_Foot')||
          sk.findBone('F_Shoes_'+side)||sk.findBone('F_Foot_'+side);
        if(bone)feet[i].push(bone.worldX);
      }
      for(const slot of sk.drawOrder){
        const a=slot.attachment;
        if(!a||!slot.bone.active||slot.color.a*(a.color?.a??1)<.001)continue;
        let v;
        if(a instanceof spine.MeshAttachment){
          v=new Float32Array(a.worldVerticesLength);a.computeWorldVertices(slot,0,v.length,v,0,2);
        }else if(a instanceof spine.RegionAttachment){
          v=new Float32Array(8);a.computeWorldVertices(slot.bone,v,0,2);
        }else continue;
        for(let i=0;i<v.length;i+=2){l=Math.min(l,v[i]);r=Math.max(r,v[i]);b=Math.min(b,v[i+1]);t=Math.max(t,v[i+1]);}
      }
    }
    const span=Math.max(r-l,t-b)*1.035,side=raw.width;
    if(!Number.isFinite(span)||span<=0)throw Error('Invalid bounds '+name);
    const x=(r+l)/2,y=(b+t)/2;
    scene.camera.position.x=x;scene.camera.position.y=y;scene.camera.zoom=span/side;
    const ax=side*(.5+(cx-x)/span),ay=side*(.5-(cy-y)/span);
    let left=ax,right=ax,top=ay,bottom=ay;
    const strip=canvas(N*side,side),buf=strip.getContext('2d',{willReadFrequently:true});
    for(let f=0;f<N;f++){
      pose(f);
      gl.clearColor(0,0,0,0);gl.clear(gl.COLOR_BUFFER_BIT);
      scene.begin();scene.drawSkeleton(sk,false);scene.end();
      buf.drawImage(raw,f*side,0);
    }
    const rgba=buf.getImageData(0,0,strip.width,side).data;
    for(let j=0;j<side;j++)for(let i=0;i<strip.width;i++){
      if(rgba[(j*strip.width+i)*4+3]<3)continue;
      left=Math.min(left,i%side);right=Math.max(right,i%side+1);
      top=Math.min(top,j);bottom=Math.max(bottom,j+1);
    }
    const size=Math.max(right-left,bottom-top)*1.08;
    if(!(size>10))throw Error('Invisible clip '+name);
    const x0=(left+right-size)/2,y0=(top+bottom-size)/2;
    const clip={name,duration:animation.duration||1,pivotX:(ax-x0)/size,pivotY:1-(ay-y0)/size,
      scale:size*span/side/(heightRatio*rig.height)};
    if(row===1&&!compact){
      const [a,b]=feet;
      if(a.length!==N||b.length!==N)throw Error(actor.id+' requires walk.feet = [leftBone,rightBone]');
      const dif=a.map((v,i)=>v-b[i]),mid=(Math.max(...dif)+Math.min(...dif))/2;
      clip.cycles=Math.max(1,dif.filter((v,i)=>v>mid&&dif[(i+N-1)%N]<=mid).length);
      clip.stride=(Math.max(...a)-Math.min(...a)+Math.max(...b)-Math.min(...b))*7.5/(heightRatio*rig.height);
    }
    dst.imageSmoothingQuality='high';
    const w=cell*side/size;
    for(let f=0;f<N;f++){
      dst.save();dst.beginPath();dst.rect(f*cell,row*cell,cell,cell);dst.clip();
      dst.drawImage(strip,f*side,0,side,side,f*cell-x0*w/side,row*cell-y0*w/side,w,w);
      dst.restore();
    }
    let occupied=0,border=0;
    const pixels=dst.getImageData(0,row*cell,W,cell).data;
    for(let f=0;f<N;f++){
      let count=0;
      for(let j=0;j<cell;j++)for(let i=0;i<cell;i++){
        const a=pixels[4*(j*W+f*cell+i)+3];if(a<=5)continue;
        count++;if(i===0||j===0||i===cell-1||j===cell-1)border++;
      }
      if(count>10)occupied++;
    }
    if(border||occupied<((compact?name==='Die'||name==='Start'||name==='End':row===6)?1:N))throw Error(actor.id+' '+name+' edge='+border+' visible='+occupied);
    clips.push(clip);audit.push({name,occupied,border});
  }
  for(let row=0;row<8;row++)for(let col=0;col<6;col++){
    const f=[0,5,9,13,18,23][col];
    proofCtx.drawImage(target,cell*f,row*cell,cell,cell,cell*col,row*cell,cell,cell);
  }
  const attackPoint=compact&&clips[2]?.name!=='Attack' ? .35 : actor.contact/clips[2].duration;
  if(!(attackPoint>0&&attackPoint<1))throw Error('Invalid contact time');
  if(gl.isContextLost()||gl.getError()!==gl.NO_ERROR)throw Error('WebGL export error');
  const meta={clips,attackPoint};
  if(compact){
    const span=actor.companion.span||7.5;
    Object.assign(meta,{rows,columns:N,cellSize:cell,span,bodyHeight:actor.companion.height*span/(heightRatio*actor.battle.height)});
    for(let i=0;i<rows;i++)clips[i].sourceRow=i;
    while(clips.length<8)clips.push({...clips[0]});
  }
  function exportImage(c){
    if(!compact)return c.toDataURL().split(',')[1];
    const cut=canvas(c.width,rows*cell);cut.getContext('2d').drawImage(c,0,0);
    return cut.toDataURL().split(',')[1];
  }
  return {meta,audit,png:exportImage(target),preview:exportImage(proof)};
}
async function main(){
  const {chromium}=require(path.join(root,'tools/browser-dependencies.cjs'));
  const browser=await chromium.launch({channel:'msedge',headless:true,args:['--mute-audio','--disable-background-networking','--use-angle=swiftshader','--enable-unsafe-swiftshader']});
  try{
    for(const actor of actors){
      assert(/^[a-z0-9_]+$/.test(actor.id)&&(actor.companion?actor.names.length>=2&&actor.names.length<=8:actor.names.length===8));
      const page=await browser.newPage({serviceWorkers:'block'});
      await page.route('**/*',r=>r.abort());
      await page.addScriptTag({content:decoder});
      const result=await page.evaluate(bake,{actor,assets:{battle:load(actor.battle),walk:load(actor.walk)}});
      await page.close();
      const png=Buffer.from(result.png,'base64'),meta=JSON.stringify(result.meta);
      assert.equal(png.readUInt32BE(16),3840);assert.equal(png.readUInt32BE(20),actor.companion?actor.names.length*160:1280);
      const check=args.includes('--check');
      if(!check)for(const folder of ['Actors','Review'])fs.mkdirSync(path.join(out,folder),{recursive:true});
      const save=(folder,ext,data)=>{
        const file=path.join(out,folder,actor.id+'.'+ext);
        if(check)verified(file,sha(data));else fs.writeFileSync(file,data);
      };
      save('Actors','png',png);save('Actors','json',meta);save('Review','png',Buffer.from(result.preview,'base64'));
      const inputs=[actor.battle,actor.walk].flatMap(m=>['atlas','skel','png'].map(k=>({file:m[k],sha256:inventory[m[k]].sha256})));
      save('Review','json',JSON.stringify({id:actor.id,version:source.version,inputs,archives:spec.archives,
        png:sha(png),metadata:sha(meta),clipChecks:result.audit},null,2));
      console.log(actor.id,png.length,result.meta.clips.map(c=>c.scale.toFixed(2)),result.meta.clips[1]);
    }
  }finally{await browser.close()}
}
main().catch(e=>{console.error(e);process.exitCode=1});
