'use strict';
// Bake actual skeletal poses on the same fixed camera as the shipped actors.
// Other rows are copied byte for byte (uncompressed RGBA check).
const fs=require('node:fs'),path=require('node:path'),crypto=require('node:crypto'),assert=require('node:assert/strict');
const {PNG}=require('pngjs');
// Usage: node tools/art/calcium-poses.cjs <art repository> <actor directory>
//   <supplied rig directory, saria.{skel,atlas,png}> <separate bake directory>.
// Keep the closed rig and runtime outside the distributed project.
const [root,actors,dir,output]=process.argv.slice(2),mode='cast';
if(!output || path.resolve(output)===path.resolve(actors))throw Error('Select a separate output folder.');
const file=(name,ext)=>path.join(dir,name+'.'+ext);
const sha=b=>crypto.createHash('sha256').update(b).digest('hex');
const read=(where,key)=>fs.readFileSync(where,key);
const {chromium}=require(path.resolve(__dirname,'../../../tools/browser-dependencies.cjs'));
const decoder=read(path.join(root,'art-source/talulah202/preview/spine-webgl-3.8.js'),'utf8');
assert.equal(sha(decoder),'91ec70eca4973bb944622a24e9a64b37af7f48467fac960218c78909051bce0f');
const save=(name,data)=>fs.writeFileSync(path.join(output,name),data);
async function render({id,source,reference,meta,mode}){
  function canvas(w,h){const c=document.createElement('canvas');c.width=w;c.height=h;return c}
  async function load(b){let m=new Image();m.src='data:image/png;base64,'+b;await m.decode();return m}
  const unit=256,frames=24,side=848,density=1.18;
  const raw=canvas(side,side);
  const gl=raw.getContext('webgl',{alpha:true,antialias:true,premultipliedAlpha:true,preserveDrawingBuffer:true});
  if(!gl)throw Error('WebGL unavailable');
  gl.blendFunc=(src,dst)=>gl.blendFuncSeparate(src,dst,gl.ONE,gl.ONE_MINUS_SRC_ALPHA);
  const scene=new spine.webgl.SceneRenderer(raw,gl,false);
  scene.camera.setViewport(side,side);gl.viewport(0,0,side,side);
  scene.camera.position.x=0;scene.camera.position.y=210;scene.camera.zoom=1/density;
  const page=await load(source.png);
  const atlas=new spine.TextureAtlas(source.atlas,()=>new spine.webgl.GLTexture(gl,page));
  const bytes=Uint8Array.from(atob(source.skel),c=>c.charCodeAt(0));
  const data=new spine.SkeletonBinary(new spine.AtlasAttachmentLoader(atlas)).readSkeletonData(bytes);
  const sk=new spine.Skeleton(data),ref=await load(reference);
  const buf=canvas(side,side).getContext('2d',{willReadFrequently:true});
  function pose(name,time){
    sk.setToSetupPose();
    const anim=data.findAnimation(name);
    anim.apply(sk,0,time*anim.duration,false,[],1,spine.MixBlend.setup,spine.MixDirection.mixIn);
  }
  const ease=x=>Math.min(1,Math.max(0,x))**2*(3-2*Math.min(1,Math.max(0,x)));
  function transition(name,time,amount){
    const anim=data.findAnimation(name);anim.apply(sk,0,time*anim.duration,false,[],amount,spine.MixBlend.replace,spine.MixDirection.mixIn);
  }
  const bone=name=>sk.findBone(name), turn=(name,angle)=>bone(name).rotation+=angle;
  let glove=null;
  const mix=(a,b,t)=>a+(b-a)*t;
  function key(t,keys){
    for(let i=1;i<keys.length;i++){
      const a=keys[i-1],b=keys[i];
      if(t<=b[0]+.0001)return mix(a[1],b[1],ease((t-a[0])/(b[0]-a[0])));
    }
    return keys.at(-1)[1];
  }
  // Pose an articulated pair of rigid links with a stable elbow. Work in the
  // original bind-space units; retain each segment's signed axis and bone scale.
  function setSegment(b,x,y,tx,ty,length){
    const d=Math.hypot(tx-x,ty-y)||1,ax=(tx-x)/d,ay=(ty-y)/d;
    b.a=ax*d/length;b.c=ay*d/length;b.b=-ay;b.d=ax;b.worldX=x;b.worldY=y;
  }
  function hinge(branch,x,y,tx,ty,k,ratio=.54){
    const upper=bone('F_'+branch+'_Arm'),lower=bone('F_'+branch+'_Shoulder'),wrist=bone('F_'+branch+'_Hand');
    const len=Math.hypot(tx-x,ty-y),ax=(tx-x)/len,ay=(ty-y)/len;
    const a=x+(tx-x)*ratio+k*ay,b=y+(ty-y)*ratio-k*ax;
    setSegment(upper,x,y,a,b,42);setSegment(lower,a,b,tx,ty,37);
    wrist.worldX=tx;wrist.worldY=ty;
  }
  function limbs(){
    if(!glove)return;
    const {palmX,palmY,curl,stance,low,tilt,slide,plant}=glove;
    const arm=bone('F_L_Arm');
    hinge('L',arm.worldX,arm.worldY,palmX,palmY,curl);
    // Lock the soles during the wind-up and the ground strike.
    for(const leg of ['R','L']){
      const thigh=bone('F_'+leg+'_Leg'),calf=bone('F_'+leg+'_Calf'),foot=bone('F_'+leg+'_Foot');
      const x=thigh.worldX,y=thigh.worldY;
      const endX=leg==='R'?-55-22*stance-30*slide:61+21*stance+10*plant;
      const endY=leg==='R'?37+26*slide:32+11*slide;
      const a=mix(x,endX,.40)+(7+low*.31+stance*7);
      const b=mix(y,endY,.393)+5;
      setSegment(thigh,x,y,a,b,50);
      setSegment(calf,a,b,endX,endY,80.25);
      foot.worldX=endX;foot.worldY=endY;
    }
    // The shield stays on the other arm. Shift its weight onto its lower rim.
    const shield=bone('F_Shield'),hand=bone('F_R_Hand');
    const changeX=-stance*13-slide*18+plant*13,changeY=low*.93+slide*5;
    shield.worldX+=changeX;shield.worldY+=changeY;
    const phi=(stance*9+slide*16-plant*36)*Math.PI/180;
    const ca=Math.cos(phi),sa=Math.sin(phi);
    [shield.a,shield.c]=[shield.a*ca-shield.c*sa,shield.a*sa+shield.c*ca];
    [shield.b,shield.d]=[shield.b*ca-shield.d*sa,shield.b*sa+shield.d*ca];
    hand.worldX+=changeX;hand.worldY+=changeY*.38;
    const other=bone('F_R_Arm');
    hinge('R',other.worldX,other.worldY,hand.worldX,hand.worldY,-8);
  }
  function performancePose(row,t){
    glove=null;
    if(row===3){
      const aim=key(t,[[0,0],[.13,.12],[.34,.93],[.41,1],[.64,.98],[.84,.38],[1,0]]);
      const recoil=key(t,[[0,0],[.445,0],[.535,1],[.63,.23],[.75,0]]);
      const settle=Math.sin(2*Math.PI*t)*Math.sin(Math.PI*t);
      pose('Skill_Begin',.135*aim);
      turn('F_Waist',aim*2+recoil*6);turn('F_Chest',-3*aim+2*recoil);
      turn('F_Head',-1.5*aim-4*recoil+2*settle);
      turn('F_R_Arm',6*aim-2*recoil);
      turn('F_L_Arm',recoil*8);
      turn('F_L_Shoulder',-recoil*6);
      turn('F_Weapon',aim*10+recoil*12);
      turn('F_Pinhead_A',-3*aim);
      turn('F_Streamer_A',-15*settle+recoil*14);
      return;
    }
    // Rows 4, 5 and 6 contain brace, launch/recovery and the ground slam.
    const brace=row===4,drive=row===5;
    pose('Skill_Begin',.13);
    const f=(a,b,c)=>key(t,brace?a:drive?b:c);
    const stance=f([[0,0],[.38,.85],[.64,1],[1,1]],[[0,1],[.84,.9],[1,0]],[[0,.25],[.35,.7],[.83,.95],[1,1]]);
    const slide=drive?key(t,[[0,0],[.22,1],[.6,1],[.85,0]]):0;
    const plant=(!brace&&!drive)?ease((t-.55)/.35):0;
    const low=f([[0,0],[.34,18],[.62,34],[.84,31],[1,34]],[[0,34],[.23,12],[.6,20],[.77,33],[1,0]],[[0,6],[.23,23],[.58,-1],[.75,4],[.98,74],[1,74]]);
    const lean=f([[0,0],[.45,-16],[.71,-24],[.88,-21],[1,-24]],[[0,-24],[.25,18],[.67,17],[.75,8],[1,0]],[[0,0],[.4,-19],[.7,-10],[.91,16],[1,21]]);
    const tilt=f([[0,0],[.4,7],[.72,-5],[.88,-3],[1,-5]],[[0,-5],[.18,-17],[.69,-15],[.76,-18],[1,0]],[[0,0],[.31,-6],[.64,8],[.92,-34],[1,-37]]);
    const palmX=f([[0,72],[.24,80],[.61,34],[.84,39],[1,34]],[[0,34],[.065,40],[.23,150],[.56,146],[.75,119],[1,72]],[[0,72],[.24,91],[.57,96],[.69,89],[.84,145],[.975,116],[1,116]]);
    const palmY=f([[0,185],[.23,160],[.56,135],[.78,151],[.93,146],[1,149]],[[0,149],[.21,208],[.59,202],[.71,182],[.91,146],[1,185]],[[0,185],[.23,144],[.63,295],[.7,300],[.845,209],[.97,39],[1,37]]);
    const curl=f([[0,17],[.6,33],[1,31]],[[0,31],[.2,7],[.68,5],[1,17]],[[0,17],[.66,14],[.93,7]]);
    const angle=f([[0,.32],[.33,-.14],[.71,-.3],[1,-.32]],[[0,-.32],[.24,-.03],[.66,.01],[1,.35]],[[0,.32],[.24,-.33],[.56,-1.19],[.69,-1.32],[.84,.34],[.965,1.31]]);
    bone('F_Hip').x-=low;
    bone('F_Hip').y-=lean;
    turn('F_Waist',tilt*.42);turn('F_Chest',tilt*.58);
    turn('F_Head',-tilt*.33-5*stance);
    turn('F_Shield',12*stance+slide*22+plant*26);
    turn('F_Streamer_A',58*slide+14*stance-plant*24);
    turn('F_Skirt',slide*18+plant*-19);
    turn('F_R_Hair',10*stance+13*slide);
    turn('F_B_Hair',-5*stance-9*slide-14*plant);
    for(const s of ['F_Weapon','F_Pinhead','F_L_Hand','F_L_Hand_B','F_L_Hand_C','F_L_Finger','F_L_Finger_2'])sk.findSlot(s).setAttachment(null);
    glove={palmX,palmY,curl,stance,low,tilt,slide,plant,angle,weight:Math.min(1,.4+stance*.6)};
  }

  // Original interlocking calcite gauntlet. Plate seams face the player even
  // at the game's normal zoom. Draw last, above the sleeve and shield.
  function gauntlet(ctx){
    if(!glove)return;
    const {palmX:x,palmY:y,angle,weight,slide,plant}=glove;
    ctx.save();ctx.translate(side/2+x*density,side/2+(210-y)*density);
    ctx.rotate(angle);const k=density*(.74+.20*weight+.21*slide+.06*plant);ctx.scale(k,k);
    ctx.lineJoin='round';
    function face(fill,d,stroke='#25202a',width=2.6){
      const shape=new Path2D(d);ctx.fillStyle=fill;ctx.fill(shape);
      if(stroke){ctx.lineWidth=width;ctx.strokeStyle=stroke;ctx.stroke(shape)}
    }
    face('#342e32','M-24 -15L2 -26 39 -17 51 -4 43 20 12 27 -27 13Z');
    face('#565364','M-32 -23L-22 -30 3 -24 12 -4 2 24 -32 26 -21 6Z');
    face('#e7dece','M-37 -26L-26 -30 -13 -25 -19 -13 -34 -10 -23 -20Z');
    face('#ffecdb','M-27 14L-13 8 -10 18 -17 25 -34 25Z');
    face('#fff3dc','M-16 -19L2 -31 31 -25 41 -12 24 4 -4 4 -13 -3Z');
    face('#a19593','M-16 -19L-2 -12 12 -15 22 -4 10 3 -5 4 -13 -3Z',null);
    face('#fffef2','M-7 -20L3 -28 27 -23 18 -19 1 -23Z',null);
    face('#d09c69','M4 -18L17 -24 26 -15 14 -7Z','#574645',1.75);
    face('#fffde7','M11 -18L18 -21 21 -15 15 -11Z',null);
    face('#bfaf9e','M-8 13L4 7 22 8 35 20 16 26 0 22Z');
    face('#ff9d49','M-22 3L-15 -5 -7 0 3 8 -12 6 -23 11Z','#6b443c',1.5);
    for(let i=0;i<3;i++){
      ctx.save();ctx.translate(i===1?4:0,i*12-15);
      face(i===2?'#a8a3a7':'#fbf8e6','M27 -8L43 -9 51 -4 50 5 40 10 26 6 23 0Z');
      face(i===2?'#756b6d':'#b6aaa1','M26 4L39 0 47 -1 50 4 40 8Z',null);
      face('#fffdee','M27 -5L41 -7 47 -4 34 -3Z',null);
      ctx.restore();
    }
    face('#e6dcca','M6 9L17 -4 27 -3 38 4 33 13 23 16 16 22 6 20Z');
    face('#faf7ee','M12 8L17 0 27 0 30 4 20 5Z',null);
    face('#ffb14b','M-9 -2L9 4 20 1 14 7 5 8Z',null);
    ctx.restore();
  }

  function renderFrame(){
    sk.updateWorldTransform();limbs();
    gl.clearColor(0,0,0,0);gl.clear(gl.COLOR_BUFFER_BIT);scene.begin();scene.drawSkeleton(sk,false);scene.end();
    buf.clearRect(0,0,side,side);buf.drawImage(raw,0,0);gauntlet(buf);
  }
  function measure(ctx,x,y,n){
    const raw=ctx.getImageData(x,y,n,n).data;
    let m=0,sx=0,sy=0,r=0,xmin=n,xmax=0,ymin=n,ymax=0;
    for(let j=0;j<n;j++)for(let i=0,q=4*n*j+3;i<n;i++,q+=4){
      const a=raw[q];if(a<5)continue;
      m+=a;sx+=a*i;sy+=a*j;r+=(i*i+j*j)*a;
      xmin=Math.min(i,xmin);xmax=Math.max(i,xmax);ymin=Math.min(j,ymin);ymax=Math.max(j,ymax);
    }
    if(!m)throw Error('empty pose');
    return {x:sx/m+.5,y:sy/m+.5,sigma:Math.sqrt(r/m-(sx*sx+sy*sy)/(m*m)),xmin,ymin,xmax,ymax,m};
  }
  const refCtx=canvas(unit,unit).getContext('2d',{willReadFrequently:true});
  const med=ns=>ns.sort((a,b)=>a-b)[ns.length>>1];
  const samples=[];
  for(const i of [0,4,7,9,12,15,18,21,23]){
    pose('Idle',i/frames);renderFrame();refCtx.clearRect(0,0,unit,unit);refCtx.drawImage(ref,-i*unit,0);
    const a=measure(buf,0,0,side),b=measure(refCtx,0,0,unit);
    const scale=a.sigma/b.sigma;
    const cx=a.x+(meta.clips[0].pivotX*unit-b.x)*scale,cy=a.y+((1-meta.clips[0].pivotY)*unit-b.y)*scale;
    samples.push([scale,cx,cy]);
  }
  const [zoom,footX,footY]=[0,1,2].map(j=>med(samples.map(a=>a[j])));
  const rows=[3,4,5,6];
  const out=canvas(unit*frames,unit*rows.length),paint=out.getContext('2d',{willReadFrequently:true});
  paint.imageSmoothingQuality='high';
  const audit={zoom,footX,footY,clips:[],events:[],keys:{}};
  for(const [r,row] of rows.entries()){
    const m=meta.clips[3],span=m.scale*unit*zoom;
    const left=footX-span*m.pivotX,top=footY-span*(1-m.pivotY);
    let bounds=[unit,unit,0,0],minInk=1e9;
    for(let i=0;i<frames;i++){
      const t=i/(frames-1);
      performancePose(row,t);renderFrame();
      paint.drawImage(buf.canvas,left,top,span,span,i*unit,r*unit,unit,unit);
      const b=measure(paint,i*unit,r*unit,unit);
      if(id==='saria'){
        audit.keys[row+'/'+i]=['F_L_Hand','Ik_F_L_Hand','F_Weapon','F_R_Hand','F_Shield','F_Head','F_Muzzle','F_Pinhead_A','F_Hip','F_L_Arm','F_L_Shoulder','F_Chest'].map(name=>{
          const b=sk.findBone(name);return [b.worldX,b.worldY,b.rotation,b.x,b.y].map(Math.round)
        })
      }
      minInk=Math.min(minInk,b.m);
      bounds=[Math.min(b.xmin,bounds[0]),Math.min(b.ymin,bounds[1]),Math.max(b.xmax,bounds[2]),Math.max(b.ymax,bounds[3])];
    }
    audit.clips.push({row,span,left,top,minInk,bounds});
  }
  return {png:out.toDataURL('image/png').split(',')[1],audit};
}
(async()=>{
  const browser=await chromium.launch({channel:'msedge',headless:true,args:['--mute-audio','--disable-background-networking','--use-angle=swiftshader','--enable-unsafe-swiftshader']});
  try {
    fs.mkdirSync(output,{recursive:true});
    for(const id of ['saria']){
      const src=ext=>read(file(id,ext),ext==='atlas'?'utf8':'base64');
      const source={png:src('png'),atlas:src('atlas'),skel:src('skel')};
      const pathFor=ext=>path.join(actors,id+'.'+ext);
      const meta=JSON.parse(read(pathFor('json')));
      const base=PNG.sync.read(read(pathFor('png')));
      assert.equal(base.width,24*256);assert.equal(base.height,8*256);
      const ref=new PNG({width:base.width,height:256});PNG.bitblt(base,ref,0,0,ref.width,ref.height,0,0);
      const page=await browser.newPage({serviceWorkers:'block'});
      await page.route('**/*',r=>r.abort());
      await page.addScriptTag({content:decoder});
      const {png,audit}=await page.evaluate(render,{id,source,reference:PNG.sync.write(ref).toString('base64'),meta,mode});
      await page.close();
      const poses=PNG.sync.read(Buffer.from(png,'base64'));
      for(const {row,bounds:b} of audit.clips)assert(b[0]>1&&b[1]>1&&b[2]<254&&b[3]<254,'clipped pose '+row);
      const old=Buffer.from(base.data);
      PNG.bitblt(poses,base,0,0,base.width,256,0,3*256);
      for(const row of [0,1,2,4,5,6,7]){
        const off=row*256*base.width*4,len=256*base.width*4;
        assert(old.subarray(off,off+len).equals(base.data.subarray(off,off+len)));
      }
      meta.clips[3].name='Injector';
      const fists=new PNG({width:2048,height:2048});
      // 16 brace poses, 24 acceleration/recovery poses, 24 ground-strike poses.
      for(let i=0;i<64;i++){
        const c=i<16?Math.round(i*23/15):(i-16)%24;
        PNG.bitblt(poses,fists,c*256,(i<16?1:i<40?2:3)*256,256,256,i%8*256,Math.floor(i/8)*256);
      }
      save('CalciumPoses.png',PNG.sync.write(fists));save('saria.png',PNG.sync.write(base));
      save('saria.json',JSON.stringify(meta));save('pose-check.json',JSON.stringify(audit));
    }
  } finally{await browser.close()}
})().catch(e=>{console.error(e);process.exitCode=1;});
