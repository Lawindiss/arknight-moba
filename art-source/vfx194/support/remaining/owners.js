// State selection only. The existing Support ordinary owner supplies all
// geometry/material creation, animation, updates and disposal. No PS is made.
function createSupportRemainingOwners194({acquire,release,anchor,update}){
 if(typeof acquire!=='function'||typeof release!=='function'||typeof anchor!=='function')throw Error('Native remaining owner callbacks are required');
 const live=new Map();let created=0,released=0,missing=0;
 const definition=Object.freeze({key:'mon3tr|monstr_skill_03_buff_01',hero:'mon3tr',effect:'monstr_skill_03_buff_01',slot:2,bone:'F_Weapon_UR_A2',spawnLocation:11,mountPointType:9,rotateType:0,holdByOwner:1,followScale:true,followScaleSign:true,delay:.6000000238418579});
 function drop(id){const r=live.get(id);if(!r)return;live.delete(id);if(r.holder){release(r.holder);released++;}}
 function sync(snapshot){
  const now=snapshot?.time??snapshot?.t;if(!Number.isFinite(now))throw Error('Actual snapshot clock is required');
  const wanted=new Set();
  // snapshot.units is the actual visible-unit set. Never use the omniscient
  // roster or manufacture a hidden opponent from a remembered position.
  for(const u of snapshot.units||[]){
   if(!u.id||u.hero!=='mon3tr'||!u.alive||u.mon3tr170?.mode!=='meltdown')continue;
   if(wanted.has(u.id))throw Error('Duplicate actual remaining owner');wanted.add(u.id);
   let r=live.get(u.id);if(!r){const enter=u.mon3tr170.transition188==='enter'&&Number.isFinite(u.mon3tr170.transitionUntil188)?u.mon3tr170.transitionUntil188-2/3:now;r={since:Math.min(now,enter),holder:null};live.set(u.id,r);}
   if(now+1e-8<r.since+definition.delay)continue;
   const pose=anchor(u,definition,snapshot);
   if(!pose||!['x','y','z','scaleX','scaleY'].every(k=>Number.isFinite(pose[k]))||Math.abs(pose.scaleX)<1e-8||Math.abs(pose.scaleY)<1e-8){
    if(r.holder){release(r.holder);released++;r.holder=null;}missing++;continue;
   }
   if(!r.holder){r.holder=acquire({definition,owner:u,pose,born:r.since+definition.delay,snapshot});if(r.holder)created++;}
   if(r.holder&&update&&update(r.holder,{definition,owner:u,pose,snapshot})===false){release(r.holder);released++;r.holder=null;}
  }
  for(const id of [...live.keys()])if(!wanted.has(id))drop(id);
 }
 function clear(){for(const id of [...live.keys()])drop(id);}
 return{sync,clear,definition,status:()=>({created,released,missing,active:[...live.values()].filter(r=>r.holder).length,pending:[...live.values()].filter(r=>!r.holder).length})};
}
