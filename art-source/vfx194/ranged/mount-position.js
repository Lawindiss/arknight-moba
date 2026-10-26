// Position only: ParticleEffect.RotateType.NONE does not inherit the
// BoneFollower's rotation. Original particle size/orientation stay untouched.
function createRangedMountProjection194({camera,canvas,pose}){
 const nativeCache=new Map();
 function matrix(chain){const out=new THREE.Matrix4();for(const t of chain)out.multiply(new THREE.Matrix4().compose(new THREE.Vector3().fromArray(t.p),new THREE.Quaternion().fromArray(t.q),new THREE.Vector3().fromArray(t.s)));return out;}
 function point(skin,mount,model,actor){
  if(!model?.skeleton)return{ready:false,reason:'Actual displayed model is unavailable'};
  pose(model,actor.x,actor.z,actor.direction,actor.size);const sk=model.skeleton,followers=(mount.components||[]).filter(c=>c.fields?.m_Enabled&&c.fields?.boneName&&c.fields.followXYPosition);let x,y,boneName=null,rawPoint=null;
  if(followers.length){if(followers.length!==1)return{ready:false,reason:'Multiple original position BoneFollowers require explicit source selection'};const f=followers[0];if(String(f.fields.skeletonRenderer.m_PathID)!==skin.renderer.pathID)return{ready:false,reason:'Original mount points at a different native skeleton'};const bone=sk.findBone(f.fields.boneName);if(!bone)return{ready:false,reason:'Original bone absent from actual displayed rig',bone:f.fields.boneName};x=bone.worldX;y=bone.worldY;boneName=bone.data.name;
  }else{let inv=nativeCache.get(skin);if(!inv){inv=matrix(skin.rendererTransformChain).multiply(new THREE.Matrix4().makeScale(skin.assetScale,skin.assetScale,skin.assetScale)).invert();nativeCache.set(skin,inv);}const raw=new THREE.Vector3().applyMatrix4(matrix(mount.transformChain)).applyMatrix4(inv);rawPoint=raw.toArray();x=sk.x+raw.x*sk.scaleX;y=sk.y+raw.y*sk.scaleY;}
  if(!Number.isFinite(x+y))return{ready:false,reason:'Non-finite actual skeleton projection'};const depth=new THREE.Vector3(actor.x,0,actor.z).project(camera).z,world=new THREE.Vector3(x/(canvas.width*.5),y/(canvas.height*.5),depth).unproject(camera);return{ready:true,point:world,bone:boneName,rawPoint,screen:[x,y],model:actor.modelLabel||'actual-displayed',nativeMount:{cab:mount.cab,pathID:mount.pathID,rawObjectSHA256:mount.rawObjectSHA256}};
 }
 return{point,clear:()=>nativeCache.clear()};
}
