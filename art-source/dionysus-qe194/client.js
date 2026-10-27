// Q/E deliberately use the retained v1.9.3 factory chain. R continues through
// all current v1.9.4 native materials, emission, meshes and original animation.
const dionysusQER194={legacySystems:0,fieldFrames:0};
const dionysusNewSystem194=nNewSystem10;
function dionysusLegacySlot194(c){return c?.hero==='dionysus'&&(c.slot===0||c.slot===1);}
const dionysusPrison194=r=>r?.effect==='phatm2_skill_03_prison_01';
function dionysusField194(g){
 const id=g.c?.ownerRef?.net?.id||g.c?.ownerRef?.id,snapshot=LAN.active?LAN.snapshot:null,time=snapshot?.time??snapshot?.t;
 if(!id||!snapshot)return null;
 const owner=snapshot.units?.find(u=>u.id===id&&u.hero==='dionysus'&&u.alive);if(!owner)return null;
 const fields=(snapshot.fields23||[]).filter(f=>f.owner===id&&f.i===2&&Number.isFinite(f.r)&&f.r>0&&Number.isFinite(f.x)&&Number.isFinite(f.z)&&(!Number.isFinite(f.end)||!Number.isFinite(time)||f.end>time));
 const point=g.point||g.c.point;if(!point)return null;
 const key=f=>f.id||f.owner+':'+f.start;
 if(g.dionysusFieldKey194)return fields.find(f=>key(f)===g.dionysusFieldKey194)||null;
 const field=fields.find(f=>Math.hypot(f.x-point.x,f.z-point.z)<1e-5);if(field)g.dionysusFieldKey194=key(field);return field||null;
}
function dionysusWorldFrame194(g,branch){
 const field=dionysusField194(g);if(!field){branch.visible=false;return false;}
 const s=field.r/DIONYSUS_QER194_SOURCE.sourceRadius,center=DIONYSUS_QER194_SOURCE.sourceCenter,verticalScale=Math.abs(g.root.scale.z);
 if(!Number.isFinite(verticalScale)||verticalScale<=0)return false;
 // Native XY is the circular floor; native negative Z is height. This affine
 // frame scales the retained source circle to the snapshot's real hit radius.
 // Enlarging the two floor axes must not turn the source wall into a forty-
 // unit tower. Keep its existing native height scale, and only lift by the
 // actual circle's positive native-Z extent so the complete ring clears stone.
 const groundY=.18+DIONYSUS_QER194_SOURCE.sourceFloorZMax*verticalScale;
 const world=new THREE.Matrix4().makeBasis(new THREE.Vector3(1,0,0),new THREE.Vector3(0,0,1),new THREE.Vector3(0,-1,0));world.scale(new THREE.Vector3(s,s,verticalScale));world.setPosition(field.x-center[0]*s,groundY,field.z-center[1]*s);
 g.root.updateMatrixWorld(true);branch.matrixAutoUpdate=false;branch.matrix.copy(g.root.matrixWorld).invert().multiply(world);branch.matrixWorldNeedsUpdate=true;branch.visible=true;branch.updateMatrixWorld(true);
 branch.userData.dionysusRule194={owner:field.owner,center:[field.x,field.z],radius:field.r,sourceRadius:DIONYSUS_QER194_SOURCE.sourceRadius,scale:s,verticalScale,groundY,radiusSource:'authoritative snapshot.fields23.r',plane:'native XY to world XZ'};dionysusQER194.fieldFrames++;return true;
}
nNewSystem10=function(r,g,c,loop){
 if(dionysusLegacySlot194(c)){
  // cullFactory173 is the exact pre-v1.9.4 chain still retained by this runtime.
  // Its outer v1.9.3 cull registration is restored explicitly, without invoking
  // the v1.9.4 Support material/emission owner for these two requested slots.
  const s=cullFactory173(r,g,c,loop);if(s?.mesh){NATIVE_CULL173.meshes.add(s.mesh);s.dionysusLegacy193=true;dionysusQER194.legacySystems++;}return s;
 }
 const s=dionysusNewSystem194.apply(this,arguments);
 if(s&&c?.hero==='dionysus'&&c.slot===2&&g.phase==='loop'&&dionysusPrison194(r)){
  if(!g.dionysusPrisonFrame194){g.dionysusPrisonFrame194=new THREE.Group();g.dionysusPrisonFrame194.name='Dionysus native prison / authoritative R field';g.root.add(g.dionysusPrisonFrame194);}
  g.dionysusPrisonFrame194.add(s.mesh);dionysusWorldFrame194(g,g.dionysusPrisonFrame194);
 }
 return s;
};
function dionysusFitFields194(){for(const g of NATIVE10.groups){if(g.c?.hero!=='dionysus'||g.c.slot!==2||g.phase!=='loop')continue;
 if(g.dionysusPrisonFrame194)dionysusWorldFrame194(g,g.dionysusPrisonFrame194);
 for(const h of g.nativeOrdinaryHolders194||[])if(h.key===DIONYSUS_QER194_SOURCE.key)dionysusWorldFrame194(g,h.branch);
}}
const dionysusTickBase194=nTick10;nTick10=function(){const out=dionysusTickBase194.apply(this,arguments);dionysusFitFields194();return out;};
window.__DIONYSUS_QER194=Object.freeze({source:()=>DIONYSUS_QER194_SOURCE,status:()=>({...dionysusQER194,frames:NATIVE10.groups.filter(g=>g.dionysusPrisonFrame194).map(g=>g.dionysusPrisonFrame194.userData.dionysusRule194).filter(Boolean)}),legacySlot:dionysusLegacySlot194});
