/* COMBAT_POLISH200_CLIENT_BEGIN */
(function installCombatPolishClient200(){
 'use strict';
 const baseAttack=window.__ATTACK_TARGETING199,baseSelect=baseAttack.select;
 let moveSerial200=0;
 const hp200=u=>Math.max(0,Number(u?.net?.hp??u?.hp) || 0);
 const distance200=(u,p=playerPosition181())=>Math.hypot(u.x-p.x,u.z-p.z);
 const validTarget200=u=>!!(u?.alive&&isVisible(u)&&unitCandidates181().includes(u));
 function lowestInRange200(extra=1){
  const p=playerPosition181(),range=attackRange181()+extra;
  return unitCandidates181().filter(u=>distance200(u,p)<=range).sort((a,b)=>hp200(a)-hp200(b)||distance200(a,p)-distance200(b,p))[0]||null;
 }
 function candidates200(){
  const p=playerPosition181(),range=attackRange181()+10,mx=(mouseNDC.x*.5+.5)*cssW,my=(1-(mouseNDC.y*.5+.5))*cssH;
  const rows=unitCandidates181().filter(u=>Number.isFinite(u.x)&&Number.isFinite(u.z)&&Math.hypot(u.x-p.x,u.z-p.z)<=range);
  const hard=TARGETING181.hardLock200;if(rows.includes(hard))return hard;
  const inRange=rows.filter(u=>distance200(u,p)<=attackRange181()+1);
  if(inRange.length)return inRange.sort((a,b)=>hp200(a)-hp200(b)||distance200(a,p)-distance200(b,p))[0];
  const cursor=u=>{const b=targetBounds181(u);return Math.hypot(Math.max(0,Math.abs(mx-b.x)-b.rx),Math.max(0,Math.abs(my-b.y)-b.ry));};
  const world=u=>Number.isFinite(mouseWorld.x)&&Number.isFinite(mouseWorld.z)?Math.hypot(u.x-mouseWorld.x,u.z-mouseWorld.z):Infinity;
  const hovered=hoverTarget181();if(rows.includes(hovered))return hovered;
  const near=rows.filter(u=>cursor(u)<=64);return(near.length?near.sort((a,b)=>world(a)-world(b)):rows.sort((a,b)=>Math.hypot(a.x-p.x,a.z-p.z)-Math.hypot(b.x-p.x,b.z-p.z)))[0]||null;
 }
 const oldIssue=issueAttack181;
 issueAttack181=function(now=performance.now()){
  if(!LAN.active)return oldIssue.apply(this,arguments);
  const me=LAN.me;if(!me?.alive||(me.basicAttackCd199??me.cd)>.32||me.attack188?.phase==='windup')return null;
  const target=candidates200();if(!target)return null;
  const id=target.net?.id??[...LAN.views].find(([,v])=>v===target)?.[0]??target.id;if(id==null)return null;
  const moveAt=moveSerial200;
  const result=lanCmd({type:'attack',autoAttack199:true,target199:id,p:{x:target.x,z:target.z}});
  const accepted=value=>{if(value!==true&&value?.accepted!==true)return false;TARGETING181.lastAttack=now;TARGETING181.autoLock200=target;TARGETING181.hover=null;if(moveSerial200===moveAt){TARGETING181.miniGoal=null;lolMoveTarget21=null;}return true;};
  if(result?.then){result.then(accepted).catch(()=>{});return null;}return accepted(result)?target:null;
 };
 window.__TARGETING181.attack=issueAttack181;window.__ATTACK_TARGETING199={...baseAttack,select:candidates200,acquisitionPadding200:10,inputBuffer200:.32,legacySelect199:baseSelect};
 const command200=lanCmd;lanCmd=function(c){if(c&&(c.type==='moveTo'||c.type==='move'&&Math.hypot(c.x||0,c.z||0)>.05))moveSerial200++;return command200.apply(this,arguments);};
 const ringGroup200=new THREE.Group(),ringMat200=(color,opacity,blend=THREE.NormalBlending)=>new THREE.MeshBasicMaterial({color,transparent:true,opacity,side:THREE.DoubleSide,depthTest:false,depthWrite:false,blending:blend,toneMapped:false});
 const ringBase200=new THREE.Mesh(new THREE.RingGeometry(.91,1.01,64),ringMat200(0x5b2500,.72));
 const ringGlow200=new THREE.Mesh(new THREE.RingGeometry(.88,1.08,64),ringMat200(0xff8a18,.2,THREE.AdditiveBlending));
 const ringArc200=new THREE.Mesh(new THREE.RingGeometry(.92,1.08,32,1,0,Math.PI*.38),ringMat200(0xffb13b,.98,THREE.AdditiveBlending));
 const ringArcB200=ringArc200.clone();ringArcB200.rotation.z=Math.PI;
 for(const mesh of [ringBase200,ringGlow200,ringArc200,ringArcB200]){mesh.rotation.x=-Math.PI/2;mesh.frustumCulled=false;mesh.renderOrder=-10;ringGroup200.add(mesh);}
 ringGroup200.visible=false;ringGroup200.name='persistent-target-ring-200';scene.add(ringGroup200);
 function ringRadius200(u){return Math.max(1.15,Math.min(3.25,Number(u?.net?.bodyRadius200||u?.net?.bodyRadius189||u?.bodyRadius189)||(u?.net?.kind==='camp'||u?.camp?2.15:1.35)))*1.12;}
 let lastAuto200=null,lastAutoAt200=0;
 function visualTarget200(now=performance.now()){
  if(TARGETING181.hardLock200&&!validTarget200(TARGETING181.hardLock200))TARGETING181.hardLock200=null;
  let auto=lowestInRange200();if(auto){lastAuto200=auto;lastAutoAt200=now;}else if(lastAuto200?.alive&&distance200(lastAuto200)<=attackRange181()+1.5&&now-lastAutoAt200<750)auto=lastAuto200;else lastAuto200=null;TARGETING181.autoLock200=auto;
  return TARGETING181.hardLock200||auto;
 }
 function updateTargetRing200(now=performance.now()){
  const u=visualTarget200(now);TARGETING181.locked200=u;if(!u){ringGroup200.visible=false;return;}
  const r=ringRadius200(u),pulse=1+Math.sin(now*.006)*.025;ringGroup200.visible=true;ringGroup200.position.set(u.x,.16,u.z);ringGroup200.scale.setScalar(r*pulse);
  ringArc200.rotation.z=-now*.0012;ringArcB200.rotation.z=Math.PI+now*.00105;ringGlow200.material.opacity=.24+(Math.sin(now*.005)+1)*.08;
 }
 drawTargetOutline181=function(){};
 let rightPointer200=null;
 function targetAtPointer200(clientX,clientY){
  const rows=unitCandidates181().map(u=>{const b=targetBounds181(u),rx=Math.max(26,b.rx*1.3),ry=Math.max(34,b.ry*1.35),score=Math.hypot((clientX-b.x)/rx,(clientY-b.y)/ry);return{u,score,d:distance200(u)};}).filter(row=>row.score<=1.15);
  return rows.sort((a,b)=>a.score-b.score||a.d-b.d)[0]?.u||null;
 }
 function lockTarget200(target){
  if(!target)return false;const id=target.net?.id??[...LAN.views].find(([,v])=>v===target)?.[0]??target.id;if(id==null)return false;
  stopAim();TARGETING181.hardLock200=target;TARGETING181.autoLock200=target;TARGETING181.miniGoal=null;lolMoveTarget21=null;
  lanCmd({type:'attack',autoAttack199:true,hardLock200:true,target199:id,p:{x:target.x,z:target.z}});return true;
 }
 function attackWindup200(){
  const local=typeof local23!=='undefined'&&local23?.players?.find(u=>u.id===LAN.id);return (local?.attack188||LAN.me?.attack188)?.phase==='windup';
 }
 const moveIssue200=lolMoveIssue21;lolMoveIssue21=function(){
  const p=rightPointer200,target=p&&performance.now()-p.at<250?targetAtPointer200(p.x,p.y):hoverTarget181();
  if(lockTarget200(target))return;if(attackWindup200())return;return moveIssue200.apply(this,arguments);
 };
 window.addEventListener('mousedown',e=>{
  if(e.button!==2||!inputGuardScope155()||inputGuardEditable155(e)||inputGuardComposing155(e)||e.target?.tagName!=='CANVAS'||e.shiftKey)return;
  rightPointer200={x:e.clientX,y:e.clientY,at:performance.now()};const target=targetAtPointer200(e.clientX,e.clientY);
  if(!target)return;
  e.preventDefault();e.stopImmediatePropagation();lockTarget200(target);
 },{capture:true,passive:false});
 window.addEventListener('keydown',e=>{if(attackWindup200()&&/^(Key[WASD]|Arrow(Up|Down|Left|Right))$/.test(e.code)){keys[e.code]=false;e.preventDefault();e.stopImmediatePropagation();}},{capture:true});
 const frame200=lanFrame;lanFrame=function(dt,now){updateTargetRing200(now);return frame200.apply(this,arguments);};
 const baseBar=drawHealthBar;
 function localBasicDamage200(target){
  const me=LAN.me;if(!me||target?.team===me.team)return 0;
  const raw=Math.max(0,Number(me.ad)||Number(stats?.ad)||0),magic=['eyja','logos','surtr','silence2'].includes(me.hero),resist=Math.max(0,Number(magic?target?.mr:target?.armor)||0);
  return Math.round(raw*100/(100+resist));
 }
 function minionFor200(wx,wz,cur,max){return minions.find(u=>u.alive&&Math.abs(u.x-wx)<.001&&Math.abs(u.z-wz)<.001&&Math.abs(u.hp-cur)<.01&&Math.abs(u.type.hp-max)<.01);}
 drawHealthBar=function(wx,wy,wz,level,cur,max,color,name,alive,manaCur,manaMax,shield,...rest){
  const u=level===0?minionFor200(wx,wz,cur,max):null;if(!u)return baseBar.apply(this,arguments);
  const s=worldToScreen(wx,wy,wz),ppw=pxPerWorld(wx,wz),barW=Math.max(28,Math.min(86,ppw*2.65)),barH=Math.max(4,Math.min(6,barW*.075)),left=s.x-barW/2,top=s.y-Math.max(4,ppw*.28)-barH;
  const hp=Math.max(0,cur)+(shield||0),lastHit=u.net?.team!==LAN.me?.team&&hp>0&&hp<=localBasicDamage200(u.net||u)+.001;
  uctx.save();try{uctx.globalAlpha=1;uctx.globalCompositeOperation='source-over';uctx.fillStyle='rgba(0,0,0,.88)';roundRect(left-1,top-1,barW+2,barH+2,1.5);uctx.fill();uctx.fillStyle='#291010';roundRect(left,top,barW,barH,1);uctx.fill();const frac=max>0?Math.max(0,Math.min(1,cur/max)):0;if(frac){uctx.fillStyle=lastHit?'#ffffff':color;roundRect(left,top,Math.max(1,barW*frac),barH,1);uctx.fill();}}
  finally{uctx.restore();}
 };
 window.__COMBAT_POLISH200={select:candidates200,basicDamage:localBasicDamage200,hitPoint:u=>{const b=targetBounds181(u);return{x:b.x,y:b.y};},screenPoint:(x,z)=>worldToScreen(x,.16,z),targetRing:{engine:'three.js',color:'#ff9d24',segments:64,allocatesPerFrame:false,persistent:true},locked:()=>TARGETING181.hardLock200,bar:{maxWidth:86,maxHeight:6,segmented:false,lastHitColor:'#ffffff'}};
})();
/* COMBAT_POLISH200_CLIENT_END */
