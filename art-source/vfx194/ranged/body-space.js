// Native raw Spine -> selected Skin-local includes SkeletonDataAsset scale AND
// the real renderer hierarchy. It is not just the data asset's .01 multiplier.
const rangedBodySpaces194=new Map();
function rangedBodySpace194(hero){
 if(rangedBodySpaces194.has(hero))return rangedBodySpaces194.get(hero);
 const source=RANGED_NATIVE194.bodyRendererTransforms[hero];if(!source)throw Error('Original body renderer transform not registered '+hero);
 const renderer=new THREE.Matrix4();for(const t of source.rendererFromSkinRoot)renderer.multiply(new THREE.Matrix4().compose(new THREE.Vector3(...t.p),new THREE.Quaternion(...t.r),new THREE.Vector3(...t.s)));
 const assetScale=source.skeletonDataAsset.scale;if(!(assetScale>0))throw Error('Invalid original SkeletonDataAsset scale');
 const rawToSkin=renderer.clone().multiply(new THREE.Matrix4().makeScale(assetScale,assetScale,assetScale)),skinToRaw=rawToSkin.clone().invert(),nativeUnit=new THREE.Vector3().setFromMatrixScale(renderer);if(Math.max(nativeUnit.x,nativeUnit.y,nativeUnit.z)-Math.min(nativeUnit.x,nativeUnit.y,nativeUnit.z)>1e-6)throw Error('Nonuniform native renderer requires explicit projectile-unit policy');
 const out={source,renderer,rawToSkin,skinToRaw,assetScale,rendererScale:nativeUnit.x};rangedBodySpaces194.set(hero,out);return out;
}
function rangedBodyUnit194(hero,actorSize=1){const b=rangedBodySpace194(hero),model=models[hero];if(!model||!(model.scale>0))throw Error('Actual displayed body missing '+hero);return model.scale*CHAR_SCALE*actorSize/(b.assetScale*b.rendererScale);}
function rangedBodyApply194(root,hero,anchor,actorSize=1,direction=1,requestedScale=1){
 const b=rangedBodySpace194(hero),model=models[hero],modelUnit=model.scale*CHAR_SCALE*actorSize,origin=new THREE.Vector3(anchor.x,0,anchor.z).addScaledVector(new THREE.Vector3(0,1,0).applyQuaternion(camera.quaternion),-(model.bottom||0)*modelUnit).addScaledVector(new THREE.Vector3(1,0,0).applyQuaternion(camera.quaternion),-(model.centerX||0)*modelUnit*direction),displayRawToWorld=new THREE.Matrix4().compose(origin,camera.quaternion,new THREE.Vector3(modelUnit*direction,modelUnit,modelUnit)),fxToWorld=displayRawToWorld.clone().multiply(b.skinToRaw).multiply(new THREE.Matrix4().makeScale(requestedScale,requestedScale,requestedScale));
 fxToWorld.decompose(root.position,root.quaternion,root.scale);root.updateMatrixWorld(true);
 return{nativeScale:b.assetScale,nativeRendererScale:b.rendererScale,modelScale:model.scale,actorSize,modelUnit,scale:rangedBodyUnit194(hero,actorSize)*requestedScale,bottom:model.bottom,centerX:model.centerX,direction,requestedScale,anchor:{x:anchor.x,z:anchor.z},matrix:fxToWorld.toArray(),rawBodyToWorld:displayRawToWorld.toArray(),nativeRawToSkin:b.rawToSkin.toArray(),plane:'original-XY',mapping:'displayRawSpineToWorld * inverse(nativeRendererFromSkinRoot * assetScale)',instancePlacementExcluded:true};
}
