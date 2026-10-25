'use strict';
// QA only: inspect the exact live mesh/instance transforms. No renderer, source
// asset, or production-file substitution is used by the measurements.
module.exports = String.raw`(() => {
 const materialBackups=new Map(),alphaBackups=new Map();
 function inspect(s){
  const geo=s.mesh.geometry,pos=geo.attributes.position,index=geo.index,ordinary=!s.mesh.isInstancedMesh,active=ordinary?1:s.mesh.count;
  if(!pos||!active)return{activeInstances:active||0};
  s.mesh.updateMatrixWorld(true);camera.updateMatrixWorld(true);
  const width=renderer.domElement.clientWidth,height=renderer.domElement.clientHeight;
  const instance=new THREE.Matrix4(),world=new THREE.Matrix4(),view=new THREE.Vector3();camera.getWorldDirection(view);
  const v=[new THREE.Vector3(),new THREE.Vector3(),new THREE.Vector3()],p=v.map(()=>new THREE.Vector3());
  const a=new THREE.Vector3(),b=new THREE.Vector3(),n=new THREE.Vector3();
  const totalVertices=index?index.count:pos.count,maxInstances=Math.min(active,36),maxTriangles=Math.min(totalVertices/3,3000);
  let area=0,worldArea=0,weightedFacing=0,maskWeightedArea=0,offscreen=0,triangles=0;
  const bounds={x:[Infinity,-Infinity],y:[Infinity,-Infinity],z:[Infinity,-Infinity]},screen={x:[Infinity,-Infinity],y:[Infinity,-Infinity]},tint=[];
  const uniforms={};for(const[key,entry]of Object.entries(s.mat.uniforms)){const x=entry.value;if(x?.isTexture){const im=x.image;let rgba16=null;if(im?.width&&typeof im.src==='string'){const canvas=document.createElement('canvas');canvas.width=canvas.height=16;const ctx=canvas.getContext('2d',{willReadFrequently:true});ctx.drawImage(im,0,0,16,16);const data=ctx.getImageData(0,0,16,16).data;rgba16={min:[0,1,2,3].map(k=>Math.min(...Array.from({length:256},(_,i)=>data[i*4+k]))),max:[0,1,2,3].map(k=>Math.max(...Array.from({length:256},(_,i)=>data[i*4+k]))),mean:[0,1,2,3].map(k=>Array.from({length:256},(_,i)=>data[i*4+k]).reduce((a,b)=>a+b,0)/256)};}uniforms[key]={texture:true,uuid:x.uuid,version:x.version,sourceVersion:x.source?.version,width:im?.width,height:im?.height,complete:im?.complete,src:im?.src||null,gpuUploaded:!!renderer.properties.get(x)?.__webglTexture,wrapS:x.wrapS,wrapT:x.wrapT,rgba16};}else uniforms[key]=x?.toArray?x.toArray():typeof x==='number'||typeof x==='boolean'?x:null;}
  const from=s.mat.uniforms.chenFrom190?.value||s.mat.uniforms.ordinaryChenFrom194?.value,to=s.mat.uniforms.chenTo190?.value||s.mat.uniforms.ordinaryChenTo194?.value,radius=s.mat.uniforms.chenRadius190?.value??s.mat.uniforms.ordinaryChenRadius194?.value;
  const smooth=(lo,hi,x)=>{const t=Math.min(1,Math.max(0,(x-lo)/(hi-lo)));return t*t*(3-2*t);};
  const cover=(x,y,z)=>{if(!from||!to||!Number.isFinite(radius))return 1;const dx=to.x-from.x,dz=to.y-from.y,u=Math.min(1,Math.max(0,((x-from.x)*dx+(z-from.y)*dz)/Math.max(.0001,dx*dx+dz*dz))),d=Math.hypot(x-from.x-u*dx,z-from.y-u*dz);return(1-smooth(radius,radius+.35,d))*(1-smooth(9,10,y));};
  for(let i=0;i<maxInstances;i++){
   if(ordinary)world.copy(s.mesh.matrixWorld);else{s.mesh.getMatrixAt(i,instance);world.multiplyMatrices(s.mesh.matrixWorld,instance);}
   if(geo.attributes.tint10)tint.push(Array.from(geo.attributes.tint10.array.slice(i*4,i*4+4)));
   for(let j=0;j<maxTriangles;j++){
    for(let k=0;k<3;k++){
     v[k].fromBufferAttribute(pos,index?index.getX(j*3+k):j*3+k).applyMatrix4(world);
     for(const axis of['x','y','z']){bounds[axis][0]=Math.min(bounds[axis][0],v[k][axis]);bounds[axis][1]=Math.max(bounds[axis][1],v[k][axis]);}
     p[k].copy(v[k]).project(camera);p[k].set((p[k].x+1)*width/2,(1-p[k].y)*height/2,p[k].z);
     for(const axis of['x','y']){screen[axis][0]=Math.min(screen[axis][0],p[k][axis]);screen[axis][1]=Math.max(screen[axis][1],p[k][axis]);}
    }
    a.subVectors(v[1],v[0]);b.subVectors(v[2],v[0]);n.crossVectors(a,b);
    const wa=n.length()/2,pa=Math.abs((p[1].x-p[0].x)*(p[2].y-p[0].y)-(p[1].y-p[0].y)*(p[2].x-p[0].x))/2;
    worldArea+=wa;area+=pa;if(wa>0)weightedFacing+=wa*Math.abs(n.normalize().dot(view));
    maskWeightedArea+=pa*cover((v[0].x+v[1].x+v[2].x)/3,(v[0].y+v[1].y+v[2].y)/3,(v[0].z+v[1].z+v[2].z)/3);
    if(p.every(q=>q.x<0)||p.every(q=>q.x>width)||p.every(q=>q.y<0)||p.every(q=>q.y>height)||p.every(q=>q.z>1||q.z< -1))offscreen++;
    triangles++;
   }
  }
  return{kind:'affine-source-triangles-before-shader-displacement',rendererKind:ordinary?'MeshRenderer':'ParticleSystemRenderer',activeInstances:active,measuredInstances:maxInstances,triangles,triangleAreaSumPixels:area,worldTriangleAreaSum:worldArea,areaWeightedAbsNormalDotView:worldArea?weightedFacing/worldArea:0,chenCapsuleCentroidWeightedAreaPixels:maskWeightedArea,chenCapsuleCentroidCoverage:area?maskWeightedArea/area:0,offscreenTriangles:offscreen,worldBounds:bounds,screenBounds:screen,tint,source:{mesh:s.r.mesh,renderMode:s.r.renderMode,alignment:s.r.alignment,transformChain:s.r.transformChain},groupMatrix:s.g.root.matrixWorld.elements.slice(),meshMatrix:s.mesh.matrixWorld.elements.slice(),layers:s.mesh.layers.mask,parents:(()=>{const out=[];for(let o=s.mesh;o;o=o.parent)out.push({name:o.name,type:o.type,visible:o.visible,layers:o.layers.mask});return out;})(),material:{uniforms,blendSrc:s.mat.blendSrc,blendDst:s.mat.blendDst,blendSrcAlpha:s.mat.blendSrcAlpha,blendDstAlpha:s.mat.blendDstAlpha,fragmentSHAUnavailableInPage:true,fragment:s.mat.fragmentShader,vertex:s.mat.vertexShader,from:from?.toArray(),to:to?.toArray(),radius}};
 }
 function ordinary(){const rows=[];fxArena.traverse(mesh=>{const mat=mesh.material;if(!mesh.isMesh||mesh.isInstancedMesh||!mat?.uniforms?.ordinaryChenRadius194)return;let root=mesh;for(let o=mesh;o;o=o.parent)if(o.name.startsWith('Native ordinary194 / '))root=o.parent||o;rows.push({name:mesh.name,path:mesh.parent?.name,geometry:inspect({mesh,mat,r:{mesh:'actual-native-ordinary',path:mesh.parent?.name},g:{root}})});});return rows;}
 function debug(mode){
  for(const s of NATIVE10.systems.filter(s=>s.c?.hero===local23.players.find(p=>p.id===__VFX194_ACTOR)?.hero)){
   const m=s.mat;if(!materialBackups.has(m))materialBackups.set(m,m.fragmentShader);if(!alphaBackups.has(m))alphaBackups.set(m,[m.blendSrcAlpha,m.blendDstAlpha]);[m.blendSrcAlpha,m.blendDstAlpha]=alphaBackups.get(m);if(mode==='alpha'){if(m.blendDst===THREE.OneFactor){m.blendSrcAlpha=THREE.ZeroFactor;m.blendDstAlpha=THREE.OneFactor;}else if(m.blendDst===THREE.OneMinusSrcAlphaFactor){m.blendSrcAlpha=THREE.OneFactor;m.blendDstAlpha=THREE.OneMinusSrcAlphaFactor;}}
   const original=materialBackups.get(m);
   m.fragmentShader=mode==='solid'?'void main(){gl_FragColor=vec4(1.,0.,1.,1.);}':mode==='texture'?'uniform sampler2D map10;varying vec2 vUv10;void main(){gl_FragColor=texture2D(map10,vUv10);}':mode==='tint'?'varying vec4 vColor10;void main(){gl_FragColor=vColor10;}':mode==='unclip'&&original.includes('void main(){chenFragment190();')?original.slice(0,original.lastIndexOf('\nvoid main(){chenFragment190();'))+'\nvoid main(){chenFragment190();}':original;
   m.needsUpdate=true;
  }
  renderer.render(scene,camera);const gl=renderer.getContext(),roi={x:470,y:140,w:430,h:300},ratio=renderer.getPixelRatio(),x=Math.max(0,Math.round(roi.x*ratio)),y=Math.max(0,Math.round(gl.drawingBufferHeight-(roi.y+roi.h)*ratio)),w=Math.min(Math.round(roi.w*ratio),gl.drawingBufferWidth-x),h=Math.min(Math.round(roi.h*ratio),gl.drawingBufferHeight-y),data=new Uint8Array(w*h*4);gl.readPixels(x,y,w,h,gl.RGBA,gl.UNSIGNED_BYTE,data);const sums=[0,0,0,0],min=[255,255,255,255],max=[0,0,0,0];let nonopaque=0;for(let i=0;i<data.length;i+=4){for(let k=0;k<4;k++){sums[k]+=data[i+k];min[k]=Math.min(min[k],data[i+k]);max[k]=Math.max(max[k],data[i+k]);}if(data[i+3]<250)nonopaque++;}return{mode,systems:materialBackups.size,geometrySubstitution:false,glError:gl.getError(),pixels:{roi,backing:{x,y,w,h},min,max,mean:sums.map(x=>x/(w*h)),nonopaque}};
 }
 window.__MELEE_GEOMETRY194={inspect,ordinary,debug};return true;
})()`;
