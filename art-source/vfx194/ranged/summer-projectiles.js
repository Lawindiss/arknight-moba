// Eyja summer#5 uses its original water projectile particle prefab and its
// separate TrailRenderer entities. The existing authoritative shot object and
// its motion / hit lifecycle are retained; this adapter only owns rendering.
function createSummerProjectiles194({db,materials,sceneFactory,play,stop,allowed,rootScene,cameraRef,clock,unit=()=>1}){
 const live=new Set(),stats={created:0,disposed:0,trailCreates:0,trailDisposes:0,vertices:0};
 const maxPoints=64,half=new THREE.Vector3(),tangent=new THREE.Vector3(),view=new THREE.Vector3(),center=new THREE.Vector3();
 function curve(c,t){const k=c?.m_Curve||[];if(!k.length)return 1;if(t<=k[0].time)return k[0].value;if(t>=k[k.length-1].time)return k[k.length-1].value;let a=k[0],b=k[k.length-1];for(let i=1;i<k.length;i++)if(t<=k[i].time){a=k[i-1];b=k[i];break;}const dt=b.time-a.time,x=(t-a.time)/dt;if(!Number.isFinite(a.outSlope))return a.value;const x2=x*x,x3=x2*x;return(2*x3-3*x2+1)*a.value+(x3-2*x2+x)*a.outSlope*dt+(-2*x3+3*x2)*b.value+(x3-x2)*b.inSlope*dt;}
 function gradient(g,t){const color=[],alpha=[];for(let i=0;i<g.m_NumColorKeys;i++){const k=g['key'+i];color.push([g['ctime'+i]/65535,[k.r,k.g,k.b]]);}for(let i=0;i<g.m_NumAlphaKeys;i++)alpha.push([g['atime'+i]/65535,[g['key'+i].a]]);function sample(keys){if(t<=keys[0][0])return keys[0][1];if(t>=keys.at(-1)[0])return keys.at(-1)[1];let i=1;while(keys[i][0]<t)i++;const[a,va]=keys[i-1],[b,vb]=keys[i],w=g.m_Mode===1?0:(t-a)/(b-a);return va.map((v,j)=>v+(vb[j]-v)*w);}return[...sample(color),sample(alpha)[0]];}
 function attach(p,c,key){
  const rows=db.trailRenderers[key]||[],g=play(c,'projectile',p.g.position,()=>p.g.position,db.eyjaEffects[key]);if(!g)return null;
  g.root.position.copy(p.g.position);const worldUnit=unit(c);if(!(worldUnit>0))throw Error('Original summer projectile unit unavailable');const direction=g.root.scale.x<0?-1:1;g.root.scale.set(worldUnit*direction,worldUnit,worldUnit);const fx={worldUnit,shot:p,context:c,key,group:g,stopped:false,born:clock(),trails:[]};
  for(const r of rows){const native=r.rawRenderer,param=native.m_Parameters;
   if(!r.activeInHierarchy||!r.rendererEnabled)continue;
   if(r.materials.length!==1||param.textureMode!==0||param.alignment!==0||param.numCapVertices!==0||param.numCornerVertices!==0||param.generateLightingData)throw Error('Unsupported exact original Eyja TrailRenderer '+r.path);
   const geometry=new THREE.BufferGeometry(),positions=new Float32Array(maxPoints*6),uv=new Float32Array(maxPoints*4),colors=new Float32Array(maxPoints*8),indices=[];
   for(let i=0;i<maxPoints-1;i++){const a=i*2,b=a+2;indices.push(a,a+1,b,a+1,b+1,b);}
   geometry.setAttribute('position',new THREE.BufferAttribute(positions,3));geometry.setAttribute('uv',new THREE.BufferAttribute(uv,2));geometry.setAttribute('nativeColorM194',new THREE.BufferAttribute(colors,4));geometry.setIndex(indices);geometry.setDrawRange(0,0);
   const material=materials.make(r.materials[0]),mesh=new THREE.Mesh(geometry,material),props=materials.properties(r.materials[0]);mesh.frustumCulled=false;mesh.renderOrder=27+(native.m_SortingOrder||0);rootScene.add(mesh);fx.trails.push({source:r,geometry,material,mesh,props,points:[],positions,uv,colors});stats.trailCreates++;
  }
  live.add(fx);p.rangedSummerProjectile194=fx;stats.created++;return fx;
 }
 function stopShot(p){const fx=p.rangedSummerProjectile194;if(!fx||fx.stopped)return;fx.stopped=true;fx.stoppedAt=clock();stop(fx.group);}
 function dispose(fx){for(const t of fx.trails){t.mesh.removeFromParent();t.geometry.dispose();t.material.dispose();stats.trailDisposes++;}live.delete(fx);fx.shot.rangedSummerProjectile194=null;stats.disposed++;}
 function update(){
  const now=clock();for(const fx of [...live]){
   if(!allowed(fx.context)){stop(fx.group);dispose(fx);continue;}
   if(!fx.stopped){fx.group.root.position.copy(fx.shot.g.position);fx.group.root.quaternion.copy(cameraRef.quaternion);sceneFactory.animate(fx.group,now-fx.born);}
   for(const t of fx.trails){const native=t.source.rawRenderer,param=native.m_Parameters,node=fx.group.rangedScene194?.nodes.get(t.source.path),duration=native.m_Time;
    if(!fx.stopped&&node){node.updateWorldMatrix(true,false);node.getWorldPosition(center);const old=t.points.at(-1),scale=fx.worldUnit;if(!old||center.distanceTo(old.p)>=native.m_MinVertexDistance*Math.abs(scale)){t.points.push({p:center.clone(),born:now,scale:Math.abs(scale)});if(t.points.length>maxPoints)t.points.shift();}}
    while(t.points.length&&now-t.points[0].born>duration)t.points.shift();const points=t.points;
    let total=0;const distance=[0];for(let i=1;i<points.length;i++){total+=points[i].p.distanceTo(points[i-1].p);distance.push(total);}
    for(let i=0;i<points.length;i++){const p=points[i],a=points[Math.max(0,i-1)].p,b=points[Math.min(points.length-1,i+1)].p;tangent.subVectors(b,a).normalize();view.subVectors(cameraRef.position,p.p).normalize();half.crossVectors(tangent,view).normalize();const along=total>1e-9?1-distance[i]/total:0,color=gradient(param.colorGradient,along),width=param.widthMultiplier*curve(param.widthCurve,along)*p.scale*.5;half.multiplyScalar(width);
     for(let side=0;side<2;side++){const n=i*2+side,sign=side?1:-1;t.positions[n*3]=p.p.x+half.x*sign;t.positions[n*3+1]=p.p.y+half.y*sign;t.positions[n*3+2]=p.p.z+half.z*sign;t.uv[n*2]=along;t.uv[n*2+1]=side;t.colors.set(color,n*4);}}
    t.geometry.setDrawRange(0,Math.max(0,points.length-1)*6);for(const a of Object.values(t.geometry.attributes))a.needsUpdate=true;materials.bind(t.material,t.source.materials[0],t.props,now);stats.vertices+=points.length*2;
   }
   if(fx.stopped&&fx.trails.every(t=>t.points.length===0))dispose(fx);
  }
 }
 function clear(){for(const fx of [...live]){stop(fx.group);dispose(fx);}}
 function state(){return{...stats,active:live.size,groups:[...live].map(fx=>({key:fx.key,hero:fx.context.hero,stopped:fx.stopped,worldUnit:fx.worldUnit,age:clock()-fx.born,trails:fx.trails.map(t=>({path:t.source.path,material:t.source.materials[0],points:t.points.length,sourceTime:t.source.rawRenderer.m_Time}))}))};}
 return{attach,stopShot,update,clear,state,curve,gradient};
}

const summerProjectiles194=createSummerProjectiles194({db:RANGED_NATIVE194,materials:rangedMaterials194,sceneFactory:rangedScene194,play:(...args)=>nPlay10(...args),stop:g=>nStop10(g),allowed:c=>nAllowed10(c),rootScene:scene,cameraRef:camera,clock:()=>NATIVE10.clock,unit:c=>{const size=c.ownerRef?.sizeMul??(c.hero===hero.key?hero.sizeMul:undefined)??HEROES[c.hero]?.sizeMul??1;return rangedBodyUnit194(c.hero,size);}});
let rangedAttackSlot194=null;
const rangedRemoteAttackBase194=nAttackRemote10;nAttackRemote10=function(caster,e){const old=rangedAttackSlot194;if(e?.hero==='eyja')rangedAttackSlot194=e.slot??-1;try{return rangedRemoteAttackBase194.apply(this,arguments);}finally{rangedAttackSlot194=old;}};
const rangedShotBase194=nShot10;nShot10=function(from,to,h,strong,owner,native){
 const p=rangedShotBase194.apply(this,arguments);if(!p||h!=='eyja')return p;
 const slot=native?._slot13??rangedAttackSlot194??(strong?0:-1),key=slot===2?'amgoat_skill_03_trail_summer#5':slot===1?'amgoat_skill_02_trail_summer#5':'amgoat_attack_01_trail_summer#5';
 const ownerRef=owner?.id?(LAN.views.get(owner.id)||{id:owner.id,x:from.x,z:from.z}):null,c=vfxContextFor('eyja',slot,to,ownerRef);
 const fx=summerProjectiles194.attach(p,c,key);if(!fx){shotDispose10(p);const i=SHOTS10.indexOf(p);if(i>=0)SHOTS10.splice(i,1);return null;}
 p.fire=false;for(const sprite of p.g.children)sprite.visible=false;return p;
};
const rangedShotDisposeBase194=shotDispose10;shotDispose10=function(p){summerProjectiles194.stopShot(p);return rangedShotDisposeBase194.apply(this,arguments);};
const rangedProjectilesBase194=nProjectiles10;nProjectiles10=function(){const out=rangedProjectilesBase194.apply(this,arguments);summerProjectiles194.update();return out;};
const rangedProjectileClearBase194=nClear10;nClear10=function(){summerProjectiles194.clear();return rangedProjectileClearBase194.apply(this,arguments);};
const rangedStateBase194=window.__RANGED_VFX194.state;window.__RANGED_VFX194.state=()=>({...rangedStateBase194(),projectiles:summerProjectiles194.state()});
