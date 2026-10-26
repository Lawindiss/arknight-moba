// A Unity camera can discard framebuffer alpha. A premultiplied HTML canvas
// cannot: display alpha must describe source-over/additive composition while
// the source RGB factors and the original alpha state remain recorded intact.
const nativeCanvasAlphaStats194={changed:0,engineManaged:0,unknown:[]},nativeCanvasAlphaSkipped194=new WeakSet();
function nativeCanvasAlpha194(mat,nativeState){
 if(!mat)return false;mat.userData||={};
 let record=mat.userData.nativeCanvasAlpha194;
 if(!record){record={origin:nativeState?'nativeState':'observedMaterial',observed:{blending:mat.blending,src:mat.blendSrc,dst:mat.blendDst,srcAlpha:mat.blendSrcAlpha??null,dstAlpha:mat.blendDstAlpha??null,equationAlpha:mat.blendEquationAlpha??null},nativeAlpha:nativeState?{src:nativeState.srcBlendAlpha,dst:nativeState.dstBlendAlpha,factorSpace:'UnityBlendMode'}:null,policy:null};mat.userData.nativeCanvasAlpha194=record;}
 else if(nativeState){record.origin='nativeState';record.nativeAlpha={src:nativeState.srcBlendAlpha,dst:nativeState.dstBlendAlpha,factorSpace:'UnityBlendMode'};}
 // Three's standard blend modes already select their own separate alpha
 // equation. Changing their unused custom fields would claim a false repair.
 if(mat.blending!==THREE.CustomBlending){record.policy='engine-managed-standard';if(!nativeCanvasAlphaSkipped194.has(mat)){nativeCanvasAlphaSkipped194.add(mat);nativeCanvasAlphaStats194.engineManaged++;}return true;}
 let src,dst;
 if(mat.blendEquation!==THREE.AddEquation){record.policy='unsupported-equation-preserved';if(!nativeCanvasAlphaSkipped194.has(mat)){nativeCanvasAlphaSkipped194.add(mat);if(nativeCanvasAlphaStats194.unknown.length<100)nativeCanvasAlphaStats194.unknown.push({name:mat.name,type:mat.type,equation:mat.blendEquation,origin:record.origin});}return false;}
 if(mat.blendDst===THREE.OneFactor){src=THREE.ZeroFactor;dst=THREE.OneFactor;record.policy='additive-preserve-destination-alpha';}
 else if(mat.blendDst===THREE.OneMinusSrcAlphaFactor&&(mat.blendSrc===THREE.SrcAlphaFactor||mat.blendSrc===THREE.OneFactor)){src=THREE.OneFactor;dst=THREE.OneMinusSrcAlphaFactor;record.policy='source-over-coverage';}
 else{record.policy='unsupported-preserved';if(!nativeCanvasAlphaSkipped194.has(mat)){nativeCanvasAlphaSkipped194.add(mat);if(nativeCanvasAlphaStats194.unknown.length<100)nativeCanvasAlphaStats194.unknown.push({name:mat.name,type:mat.type,src:mat.blendSrc,dst:mat.blendDst,origin:record.origin});}return false;}
 record.displayAlpha={src,dst,equation:THREE.AddEquation,factorSpace:'ThreeBlendFactor'};
 if(mat.blendSrcAlpha!==src||mat.blendDstAlpha!==dst||mat.blendEquationAlpha!==THREE.AddEquation){mat.blendSrcAlpha=src;mat.blendDstAlpha=dst;mat.blendEquationAlpha=THREE.AddEquation;mat.needsUpdate=true;nativeCanvasAlphaStats194.changed++;}
 return true;
}
nativeCanvasAlpha194.status=()=>({changed:nativeCanvasAlphaStats194.changed,engineManaged:nativeCanvasAlphaStats194.engineManaged,unknown:nativeCanvasAlphaStats194.unknown.slice()});
window.__NATIVE_CANVAS_ALPHA194=Object.freeze({apply:nativeCanvasAlpha194,status:nativeCanvasAlpha194.status});
if(window.__NATIVE_FOREGROUND193&&!window.__NATIVE_FOREGROUND193.nativeCanvasAlpha194){
 const foreground=window.__NATIVE_FOREGROUND193;
 window.__NATIVE_FOREGROUND193=Object.freeze({...foreground,nativeCanvasAlpha194:true,tag(owner,mesh){const result=foreground.tag.apply(foreground,arguments);for(const mat of Array.isArray(mesh.material)?mesh.material:[mesh.material])nativeCanvasAlpha194(mat);return result;}});
}
