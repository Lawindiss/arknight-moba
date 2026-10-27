// Native rigid single-influence skins and unreduced legacy curves. No pose
// baking, proxy mesh, guessed blend shape or synthetic particle is introduced.
function createSupportSkinnedScene194({db,materials,foreground}){
 const normalized={...db,effects:{}},legacy=new Map(),geometryCache=new Map(),live=new Set();let skeletonCreates=0,skeletonReleases=0,curveWrites=0;
 for(const[key,e]of Object.entries(db.effects)){
  const old=[];const animations=e.animations.map(a=>{const bindings=a.bindings.filter(b=>{if(b.channels.some(c=>c.kind==='legacy-hermite')){old.push({animation:a,binding:b});return false;}return true;});return{...a,bindings};});
  legacy.set(key,old);normalized.effects[key]={...e,animations,renderers:e.renderers.filter(r=>!r.skin)};
 }
 const base=createSupportOrdinaryScene194({db:normalized,materials,foreground});
 function fail(message){throw Error('Original support skin: '+message);}
 function bindpose(p){const values=[];for(let row=0;row<4;row++)for(let col=0;col<4;col++){const v=p['e'+row+col];if(!Number.isFinite(v))fail('invalid original bind pose');values.push(v);}return new THREE.Matrix4().set(...values);}
 function geometry(key,boneCount){if(geometryCache.has(key)){const prior=geometryCache.get(key);if(prior.userData.nativeBoneCount194!==boneCount)fail('shared skin mesh has incompatible bone count');return prior;}
  const s=db.meshes[key],skin=s.skinSource,ch=skin?.rawChannels;
  if(!skin||skin.weights!==null||ch?.[12]?.dimension!==0||ch?.[13]?.dimension!==1||ch[13].format!==10||skin.variableBoneCountWeights?.m_Data?.length!==0)fail('unverified weight encoding');
  if(skin.indices.length!==s.v.length||skin.bindposes.length!==boneCount)fail('source vertex/bind pose count mismatch');
  if(Object.values(skin.blendShapes||{}).some(v=>!Array.isArray(v)||v.length))fail('blend shapes require a separate original implementation');
  const indices=[],weights=[];for(const row of skin.indices){if(row.length!==1||!Number.isInteger(row[0])||row[0]<0||row[0]>=boneCount)fail('invalid rigid bone index');indices.push(row[0],0,0,0);weights.push(1,0,0,0);}
  const g=new THREE.BufferGeometry();g.setAttribute('position',new THREE.Float32BufferAttribute(s.v.flat(),3));g.setAttribute('uv',new THREE.Float32BufferAttribute(s.uv.flatMap(v=>v.slice(0,2)),2));g.setAttribute('nativeColorM194',new THREE.Float32BufferAttribute((s.color||s.v.map(()=>[1,1,1,1])).flat(),4));
  if(s.normal)g.setAttribute('normal',new THREE.Float32BufferAttribute(s.normal.flat(),3));g.setAttribute('skinIndex',new THREE.Uint16BufferAttribute(indices,4));g.setAttribute('skinWeight',new THREE.Float32BufferAttribute(weights,4));g.setIndex(s.tri);g.computeBoundingBox();g.userData.nativeBoneCount194=boneCount;g.userData.nativeWeightEncoding194='Original one-component UInt8 BLENDINDICES, absent BLENDWEIGHT and empty variable weights: one rigid influence';geometryCache.set(key,g);return g;
 }
 function skinShader(mat){const needle='vec4(position,1.)';if(mat.vertexShader.split(needle).length!==2||!mat.vertexShader.includes('void main(){'))fail('unknown proven material vertex program');
  mat.vertexShader='#include <skinning_pars_vertex>\n'+mat.vertexShader.replace('void main(){','void main(){\n#include <skinbase_vertex>\n#include <begin_vertex>\n#include <skinning_vertex>\n').replace(needle,'vec4(transformed,1.)');mat.userData.nativeSkin194={originalVertexProgramRetained:true,adapter:'Three r150 native bone matrices with original Unity bind poses'};mat.needsUpdate=true;
 }
 function asBone(h,id){const old=h.nodes.get(id);if(!old)fail('missing original bone transform '+id);if(old.isBone)return old;const bone=new THREE.Bone();bone.name=old.name;bone.position.copy(old.position);bone.quaternion.copy(old.quaternion);bone.scale.copy(old.scale);bone.visible=old.visible;bone.userData.nativeTransformID194=id;const parent=old.parent;for(const child of [...old.children])bone.add(child);old.removeFromParent();parent.add(bone);h.nodes.set(id,bone);return bone;}
 function attach(g,key,options){const src=db.effects[key],h=base.attach(g,key,options);if(!h)return h;h.nativeSkins194=[];h.nativeLegacy194=legacy.get(key)||[];
  for(const r of src.renderers.filter(r=>r.skin)){
   if(r.skin.blendShapeWeights?.length)fail('unexpected source blend shape weights');const bones=r.skin.bones.map(id=>asBone(h,id));if(!r.skin.bones.includes(r.skin.rootBone))fail('root bone is not in original bone palette');
   const mesh=new THREE.SkinnedMesh(geometry(r.mesh,bones.length),null);mesh.name=r.name;mesh.frustumCulled=false;mesh.renderOrder=r.sorting;mesh.visible=!!r.enabled;const row=materials.make(mesh,r.material,{hero:src.hero,effect:src.effect,path:r.path,mesh:r.mesh});if(!row)fail('source skin material was rejected');
   skinShader(mesh.material);h.nodes.get(r.node).add(mesh);h.branch.updateWorldMatrix(true,true);const skeleton=new THREE.Skeleton(bones,db.meshes[r.mesh].skinSource.bindposes.map(bindpose));
   // Unity's bind pose already maps mesh-local vertices into each bone's bind
   // space. Identity bindMatrix plus attached inverseWorld cancels the final
   // model matrix, yielding bone.matrixWorld * originalBindPose * vertex.
   mesh.bindMode='attached';mesh.bind(skeleton,new THREE.Matrix4());mesh.updateMatrixWorld(true);mesh.userData.nativeSkin194={source:r.skin.source,bones:r.skin.bones.slice(),rootBone:r.skin.rootBone,rigid:true};
   const record={mesh,source:r,...row};h.rows.push(record);h.nativeSkins194.push({mesh,skeleton});mesh.onBeforeRender=()=>{skeleton.update();materials.bind(mesh,row.props,NATIVE10.clock);};if(r.sorting>0&&db.materials[r.material].state.zTest===0)foreground()?.tag('support-ordinary194',mesh);skeletonCreates++;
  }
  for(const d of src.uvDrivers||[])for(const row of h.rows.filter(r=>r.source.node===d.node))if(!h.uvDrivers.some(v=>v.source===d&&v.row===row))h.uvDrivers.push({source:d,row,main:(row.props._MainTex_ST||[1,1,0,0]).slice(),second:(row.props[d.secondMapName+'_ST']||[1,1,0,0]).slice()});
  for(const d of h.uvDrivers)if(d.source.keepInitOffset===false||d.source.keepInitOffset===0){d.main[2]=d.main[3]=0;d.second[2]=d.second[3]=0;}
  live.add(h);animate(h,0);return h;
 }
 function hermite(c,t){const k=c.keys;if(!k?.length)fail('empty legacy curve');if(k.some(v=>(v.weightedMode||0)!==0))fail('unimplemented weighted legacy curve');if(t<=k[0].time)return k[0].value;if(t>=k.at(-1).time)return k.at(-1).value;let i=1;while(k[i].time<t)i++;const a=k[i-1],b=k[i],dt=b.time-a.time;if(!Number.isFinite(a.outSlope)||!Number.isFinite(b.inSlope))return a.value;const u=(t-a.time)/dt,u2=u*u,u3=u2*u;return(2*u3-3*u2+1)*a.value+(u3-2*u2+u)*dt*a.outSlope+(-2*u3+3*u2)*b.value+(u3-u2)*dt*b.inSlope;}
 function animate(h,age){base.animate(h,age);if(!h.nativeSkins194)return;const nativeAge=h.age/h.factor;
  for(const{animation:a,binding:b}of h.nativeLegacy194){const time=a.loop&&a.stopTime>0?nativeAge%a.stopTime:Math.min(nativeAge,a.stopTime),node=h.nodes.get(b.node),v=b.channels.map(c=>hermite(c,time));if(!node)fail('legacy target is absent');
   if(b.type!==4)fail('unsupported original legacy channel');if(b.property==='m_LocalRotation')node.quaternion.fromArray(v).normalize();else if(b.property==='m_LocalPosition')node.position.fromArray(v);else if(b.property==='m_LocalScale')node.scale.fromArray(v);else fail('unsupported legacy property '+b.property);curveWrites++;
  }
  h.branch.updateWorldMatrix(true,true);for(const row of h.nativeSkins194){row.mesh.updateMatrixWorld(true);row.skeleton.update();}
 }
 function release(h){if(!live.has(h))return;for(const row of h.nativeSkins194){row.skeleton.dispose();skeletonReleases++;}h.nativeSkins194.length=0;h.nativeLegacy194=[];base.release(h);live.delete(h);}
 function clear(){for(const h of [...live])release(h);base.clear();for(const g of geometryCache.values())g.dispose();geometryCache.clear();}
 return{attach,animate,release,clear,curve:(c,t)=>c.kind==='legacy-hermite'?hermite(c,t):base.curve(c,t),status:()=>{const s=base.status();return{...s,geometryCount:s.geometryCount+geometryCache.size,skinned:{skeletons:[...live].reduce((n,h)=>n+h.nativeSkins194.length,0),skeletonCreates,skeletonReleases,legacyCurveWrites:curveWrites,bones:[...live].flatMap(h=>h.nativeSkins194.map(r=>r.skeleton.bones.length))}};}};
}
