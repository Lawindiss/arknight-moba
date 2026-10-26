// The MOBA Schwarz Q launches immediately; it does not play the Arknights
// Attack_Begin preparation. Keep the current real Attack_Loop pose, but do not
// crossfade its muzzle from Idle after that authoritative shot has launched.
function createRangedInstantShotPose194({resolve,clock}){
 const pending=new Map(),stats={observed:0,applied:0,expired:0,cleared:0,last:[]};
 function update(){for(const[id,p]of pending){if(clock()>p.expires){pending.delete(id);stats.expired++;continue;}const v=resolve(id);if(!v?.state||!v.skeleton)continue;const entry=v.state.getCurrent(0);if(!entry||!v.attackNames.includes(entry.animation?.name))continue;const trackTime=entry.trackTime;entry.mixDuration=0;v.state.apply(v.skeleton);v.skeleton.updateWorldTransform();pending.delete(id);stats.applied++;stats.last.push({owner:id,event:p.event,animation:entry.animation.name,trackTime,trackTimeAfter:entry.trackTime});if(stats.last.length>20)stats.last.shift();}}
 function observe(snap,lastEvent){for(const e of snap.events||[]){if(!(e.id>lastEvent&&e.type==='schwarzShot149m'&&e.hero==='schwarz'&&e.slot===0))continue;const owner=snap.units?.find(u=>u.id===e.from);if(!owner?.alive||owner.hero!=='schwarz')continue;pending.set(e.from,{event:e.id,expires:clock()+.45});stats.observed++;}update();}
 return{observe,update,clear(){pending.clear();stats.cleared++;},state:()=>({...stats,pending:pending.size,last:stats.last.slice()})};
}
