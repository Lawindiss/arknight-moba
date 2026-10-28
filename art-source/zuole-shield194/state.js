// Snapshot-owned shield presentation. No cast-event dependency or combat writes.
function createZuoleShieldState194({create,update,release}){
 const owners=new Map();let created=0,released=0;
 function clear(){for(const [id,h]of owners){release(h);owners.delete(id);released++;}}
 function sync(snapshot,active){const visible=new Set();if(active&&snapshot)for(const u of snapshot.units||[]){
  if(u.kind!=='hero'||u.hero!=='zuole'||u.alive!==true||!(u.buffs?.zuole1?.t>0)||!(u.shield>0)||!Number.isFinite(u.shield)||!Number.isFinite(u.x+u.z))continue;
  visible.add(u.id);let h=owners.get(u.id);if(!h){h=create(u,snapshot);if(!h)continue;owners.set(u.id,h);created++;}
  update(h,u,snapshot);
 }for(const [id,h]of owners)if(!visible.has(id)){release(h);owners.delete(id);released++;}}
 return{sync,clear,owners,status:()=>({active:owners.size,created,released})};
}
