// Keep the original Skill animation running while the authoritative saw field
// is active. This changes presentation only; movement and damage stay in CORE23.
const hsgumaPose194=(()=>{
 const owned=new Map();
 const active=u=>u?.hero==='hsguma'&&u.alive&&u.buffs?.hsguma2&&!(u.stun>0)&&!(u.suppress23>0)&&u.anim!=='move';
 const current=rig=>rig?.state?.getCurrent?.(0)||rig?.state?.tracks?.[0];
 const modeBase=schwarzFrameMode149m;schwarzFrameMode149m=function(u){return active(u)?'attack':modeBase.apply(this,arguments);};
 const enemyBase=enemyPlay;enemyPlay=function(v,next){if(next==='idle'&&active(v?.net)&&current(v)?.animation?.name==='Skill')return;return enemyBase.apply(this,arguments);};
 function tick(){const seen=new Set();for(const u of LAN.snapshot?.units||[]){if(!active(u))continue;const rig=u.id===LAN.id?battle:LAN.views.get(u.id),data=rig?.data||rig?.skeleton?.data;if(!rig?.state||!data?.findAnimation('Skill'))continue;seen.add(u.id);let track=current(rig);if(track?.animation?.name!=='Skill')track=rig.state.setAnimation(0,'Skill',true);track.loop=true;owned.set(u.id,rig);if(u.id===LAN.id)mode='attack';}
  for(const[id,rig]of owned)if(!seen.has(id)){const track=current(rig),u=LAN.snapshot?.units?.find(u=>u.id===id);if(track?.animation?.name==='Skill'){track.loop=false;if(u?.alive&&u.anim!=='move'&&!(u.stun>0)&&!(u.suppress23>0)&&dataOf(rig)?.findAnimation('Idle'))rig.state.setAnimation(0,'Idle',true);}owned.delete(id);}}
 function dataOf(rig){return rig?.data||rig?.skeleton?.data;}
 const frameBase=lanFrame;lanFrame=function(){const out=frameBase.apply(this,arguments);if(LAN.active)tick();return out;};
 const clearBase=combatClear;combatClear=function(){owned.clear();return clearBase.apply(this,arguments);};
 return{state:()=>({active:[...owned.keys()]})};
})();
