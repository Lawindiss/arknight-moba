/* ATTACK_TARGETING199_BEGIN */
(function installAttackTargeting199(){
 let sequence=0;
 const previousCommand=lanCmd;
 lanCmd=function(c){if(c?.type==='moveTo'||c?.type==='move'&&Math.hypot(c.x||0,c.z||0)>.05||['attack','skill','summon','recall','heal'].includes(c?.type))sequence++;return previousCommand.apply(this,arguments);};
 function select(){
  const p=playerPosition181(),range=attackRange181()+1,mx=(mouseNDC.x*.5+.5)*cssW,my=(1-(mouseNDC.y*.5+.5))*cssH;
  const candidates=unitCandidates181().filter(u=>Number.isFinite(u.x)&&Number.isFinite(u.z)&&Math.hypot(u.x-p.x,u.z-p.z)<=range);
  const cursorDistance=u=>{const b=targetBounds181(u);return Math.hypot(Math.max(0,Math.abs(mx-b.x)-b.rx),Math.max(0,Math.abs(my-b.y)-b.ry));};
  const own=u=>Math.hypot(u.x-p.x,u.z-p.z),world=u=>Number.isFinite(mouseWorld.x)&&Number.isFinite(mouseWorld.z)?Math.hypot(u.x-mouseWorld.x,u.z-mouseWorld.z):Infinity;
  const hovered=hoverTarget181();if(candidates.includes(hovered))return hovered;
  const nearby=candidates.filter(u=>cursorDistance(u)<=64);
  return(nearby.length?nearby.sort((a,b)=>world(a)-world(b)||own(a)-own(b)):candidates.sort((a,b)=>own(a)-own(b)))[0]||null;
 }
 const legacy=issueAttack181;
 issueAttack181=function(now=performance.now()){
  if(!LAN.active)return legacy.apply(this,arguments);
  const me=LAN.me;if(!me?.alive||(me.basicAttackCd199??me.cd)>1e-8||me.attack188?.phase==='windup')return null;
  const target=select();if(!target)return null;
  const id=target.net?.id??[...LAN.views].find(([,v])=>v===target)?.[0]??target.id;
  if(id==null)return null;
  const result=lanCmd({type:'attack',autoAttack199:true,target199:id,p:{x:target.x,z:target.z}}),sent=sequence;
  const accept=value=>{if(value!==true&&value?.accepted!==true||sent!==sequence)return false;TARGETING181.lastAttack=now;TARGETING181.hover=target;TARGETING181.miniGoal=null;lolMoveTarget21=null;return true;};
  if(result?.then){result.then(accept).catch(()=>{});return null;}
  return accept(result)?target:null;
 };
 window.__TARGETING181.attack=issueAttack181;
 window.__ATTACK_TARGETING199={select,cursorAssistPixels:64};
})();
/* ATTACK_TARGETING199_END */
