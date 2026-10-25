// MOBA rule readability aid. These two hollow strokes are deliberately not
// labelled as native Arknights VFX. They describe the actual circular rule,
// while the original prison/music/wind and calcium meshes keep their colors.
function createSupportRuleBoundary194(){
 const live=new Map();let created=0,released=0;
 const ownerID=g=>g.c?.ownerRef?.net?.id||g.c?.ownerRef?.id;
 function resolve(h){const frame=h.source.worldFrame;if(!frame?.mobaRuleBoundary||h.g.stop)return null;const id=ownerID(h.g),snapshot=LAN.snapshot,owner=snapshot?.units?.find(u=>u.id===id);if(!owner?.alive)return null;let center,radius;
  if(frame.nativeReach){if(!owner.buffs?.saria2)return null;center={x:owner.x,z:owner.z};radius=reach(frame.nativeReach);}
  else{const point=h.g.point,rows=(snapshot.fields23||[]).filter(f=>f.owner===id&&f.i===h.g.c.slot&&(!Number.isFinite(f.end)||!Number.isFinite(snapshot.time)||snapshot.time<f.end));const field=rows.sort((a,b)=>Math.hypot(a.x-point.x,a.z-point.z)-Math.hypot(b.x-point.x,b.z-point.z))[0];if(!field)return null;center={x:field.x,z:field.z};radius=field.r;}
  if(!Number.isFinite(radius)||radius<=.3||!Number.isFinite(center.x)||!Number.isFinite(center.z))return null;
  const viewer=LAN.me?.team||snapshot.units?.find(u=>u.id===LAN.id)?.team,relation=viewer===undefined?'neutral':viewer===owner.team?'allied':'enemy';return{center,radius,relation,owner:id};
 }
 function geometry(radius,halfWidth){return new THREE.RingGeometry(radius-halfWidth,radius+halfWidth,96);}
 function material(color){return new THREE.MeshBasicMaterial({color,transparent:true,opacity:.94,side:THREE.DoubleSide,depthTest:true,depthWrite:false,polygonOffset:true,polygonOffsetFactor:-1,polygonOffsetUnits:-1});}
 const color=relation=>relation==='allied'?0x64b7c1:relation==='enemy'?0xcd8278:0xb5aeb8;
 function attach(h){if(live.has(h))return update(h);const rule=resolve(h);if(!rule)return false;const root=new THREE.Group();root.name='MOBA rule boundary194 / '+h.source.hero;root.rotation.x=-Math.PI/2;const outer=new THREE.Mesh(geometry(rule.radius,.22),material(0x26343b)),inner=new THREE.Mesh(geometry(rule.radius,.095),material(color(rule.relation)));outer.name='MOBA rule dark outer stroke';inner.name='MOBA rule team inner stroke';outer.renderOrder=24;inner.renderOrder=25;inner.position.z=.003;outer.frustumCulled=inner.frustumCulled=false;root.add(outer,inner);fxArena.add(root);live.set(h,{root,outer,inner,...rule});created++;return update(h);}
 function update(h){const row=live.get(h);if(!row)return false;const rule=resolve(h);if(!rule){release(h);return false;}if(rule.radius!==row.radius){row.outer.geometry.dispose();row.inner.geometry.dispose();row.outer.geometry=geometry(rule.radius,.22);row.inner.geometry=geometry(rule.radius,.095);}row.inner.material.color.setHex(color(rule.relation));Object.assign(row,rule);row.root.position.set(rule.center.x,.24,rule.center.z);row.root.scale.set(1,1,1);row.root.rotation.set(-Math.PI/2,0,0);row.root.updateMatrixWorld(true);return true;}
 function release(h){const row=live.get(h);if(!row)return;for(const mesh of [row.outer,row.inner]){mesh.geometry.dispose();mesh.material.dispose();mesh.removeFromParent();}row.root.removeFromParent();live.delete(h);released++;}
 function clear(){for(const h of [...live.keys()])release(h);}
 return{attach,update,release,clear,resolve,status:()=>({kind:'MOBA rule readability adaptation; not native grid VFX',active:live.size,geometries:live.size*2,materials:live.size*2,created,released,fields:[...live].map(([h,r])=>({hero:h.source.hero,effect:h.source.effect,owner:r.owner,center:{...r.center},radius:r.radius,relation:r.relation,planeY:r.root.position.y,outerHalfWidth:.22,innerHalfWidth:.095,hollow:true}))})};
}
