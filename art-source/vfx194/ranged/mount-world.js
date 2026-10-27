// Scoped to newly mounted, source-proven World particle systems. Keep the
// existing integrator/noise local state untouched; cancel emitter-frame motion
// on final native instance positions using each particle's birth frame. The
// native writer retains its billboard/mesh basis; camera facing is not frozen.
function createRangedMountWorld194(){
 let states=new Map(),generation=0,applied=0;
 function state(s){let v=states.get(s);if(!v){v={birth:new WeakMap(),raw:null,generation:-1};states.set(s,v);}return v;}
 function begin(){for(const[s,v]of states)if(v.raw&&s.mesh?.instanceMatrix?.array){s.mesh.instanceMatrix.array.set(v.raw,0);s.mesh.instanceMatrix.needsUpdate=true;}generation++;}
 function apply(s){if(!s.mesh?.isInstancedMesh||!s.mesh.instanceMatrix)return{ready:false,reason:'World mount is not an ordinary native instanced particle system'};const count=s.mesh.count;if(count!==s.particles.length)return{ready:false,reason:'Native particle-to-instance order requires explicit owner mapping'};const v=state(s);if(v.generation!==generation){v.raw=s.mesh.instanceMatrix.array.slice(0,count*16);v.generation=generation;}s.mesh.updateWorldMatrix(true,false);const current=s.mesh.matrixWorld.clone(),inverse=current.clone().invert(),particles=s.particles.slice().reverse(),raw=new THREE.Matrix4(),point=new THREE.Vector3();for(let i=0;i<count;i++){const p=particles[i];let birth=v.birth.get(p);if(!birth){birth=current.clone();v.birth.set(p,birth);}raw.fromArray(v.raw,i*16);point.setFromMatrixPosition(raw).applyMatrix4(birth).applyMatrix4(inverse);raw.setPosition(point);s.mesh.setMatrixAt(i,raw);}if(count)s.mesh.instanceMatrix.needsUpdate=true;applied+=count;return{ready:true,particles:count};}
 return{begin,apply,remove:s=>states.delete(s),clear(){states.clear();generation=0;applied=0;},state:()=>({systems:states.size,matrixApplications:applied,semantics:'World positions retain their birth emitter frame; current native billboard basis and original particle/noise state are not mutated'})};
}
