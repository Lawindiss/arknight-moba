// The original range surface is XY; negative native Z is elevation. Fit its
// measured footprint to the existing travelling-wave width without changing
// the source vertices, UVs, animation, damage, travel distance or collision.
function placeHarukaRange194(parent,visual,direction,width,frame){
 const length=Math.hypot(direction.dx,direction.dz)||1,dx=direction.dx/length,dz=direction.dz/length;
 const scale=width/frame.width,forward=new THREE.Vector3(dx,0,dz),across=new THREE.Vector3(-dz,0,dx),height=new THREE.Vector3(0,-1,0);
 const world=new THREE.Matrix4().makeBasis(forward,across,height),position=parent.getWorldPosition(new THREE.Vector3());position.y=frame.groundY;
 position.addScaledVector(forward,-frame.center[0]*scale).addScaledVector(across,-frame.center[1]*scale);
 world.scale(new THREE.Vector3(scale,scale,scale)).setPosition(position);
 visual.matrixAutoUpdate=false;visual.matrix.copy(parent.matrixWorld).invert().multiply(world);visual.matrixWorldNeedsUpdate=true;visual.updateMatrixWorld(true);
}
