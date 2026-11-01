const VIVIANA_FX196=(()=>{
 const data=ASSETS_VIVIANA196.fx,seen=new Set(),loops=new Map(),shots=new Map(),bursts=new Set(),poses=new Map(),notes=[];
 const effects=data?.effects||{},clock=()=>Number(LAN.snapshot?.time)||0,bodyPoint=u=>u.id===LAN.id?{x:charX,z:charZ}:LAN.views.get(u.id)||u;
 let lastTime=-Infinity,frameTime=0;
 Object.assign(ORIGINAL_FX10.tex,data?.tex||{});Object.assign(ORIGINAL_FX10.meshes,data?.meshes||{});
 for(const key of data?.alphaFromRGB||[])if(!ORIGINAL_FX10.alphaFromRGB.includes(key))ORIGINAL_FX10.alphaFromRGB.push(key);
 if(typeof newFxHeroes157!=='undefined')newFxHeroes157.add('viviana');
 const rows=name=>(effects[name]||[]).filter(r=>r.native?.activeInHierarchy!==false&&r.native?.rendererEnabled!==false&&r.native?.particleComponentEnabled!==false);
 ORIGINAL_FX10.data.viviana=[0,1,2].map(()=>({phases:{cast:[],hit:[],loop:[],end:[]}}));
 ORIGINAL_FX10.data.viviana.push({phases:{cast:rows('vvana_attack_01_start'),hit:rows('vvana_attack_01_hit'),loop:[],end:[]}});
 function note(s){if(notes.length<30&&!notes.includes(s))notes.push(s);}
 function context(u,slot,p){return vfxContextFor('viviana',slot,p,{id:u.id,x:u.x,z:u.z,face:u.face,net:{id:u.id}});}
 function play(u,slot,name,p=bodyPoint(u),anchor=null,loop=false,scale=1,life=2,publicProjectile=false){
  const source=rows(name);if(!source.length){note('No original enabled layers: '+name);return null;}
  const c=context(u,slot,p);if(publicProjectile){c.ownerRef=null;c.local=false;}const g=nPlay10(c,loop?'loop':'cast',p,anchor,source,scale);if(!g)return null;
  g.viviana196=true;g.vivianaUntil196=clock()+life;g.vivianaName196=name;if(!loop){bursts.add(g);while(bursts.size>40)dropBurst(bursts.values().next().value);}return g;
 }
 function stop(g){if(!g)return;nStop10(g);for(const s of [...g.systems]){const n=NATIVE10.systems.indexOf(s);if(n>=0)NATIVE10.systems.splice(n,1);nDispose10(s);}const at=NATIVE10.groups.indexOf(g);if(at>=0)NATIVE10.groups.splice(at,1);g.root.removeFromParent();bursts.delete(g);}
 function meshDrop(m){if(!m)return;m.geometry.dispose();if(Array.isArray(m.material))m.material.forEach(x=>x.dispose());else m.material.dispose();m.removeFromParent();}
 function dropBurst(g){if(!g)return;if(g.mesh)meshDrop(g.mesh);else stop(g);bursts.delete(g);}
 function arc(u,e){
  const rad=Math.max(1,Math.min(12,e.radius||8)),p=bodyPoint(u),geo=new THREE.RingGeometry(rad-.065,rad,48,1,-Math.PI/3,2*Math.PI/3),mat=new THREE.MeshBasicMaterial({color:e.final?0xffefd2:0xcfc2ef,transparent:true,opacity:e.final?.38:.20,depthWrite:false,side:THREE.DoubleSide});
  const m=new THREE.Mesh(geo,mat);m.rotation.x=-Math.PI/2;m.rotation.z=Math.atan2(-Number(e.dirZ||0),Number(e.dirX||1));m.position.set(p.x,.22,p.z);scene.add(m);const g={mesh:m,until:clock()+.28,start:clock(),opacity:mat.opacity};bursts.add(g);
 }
 function pose(u,name,duration=.6,loop=false){
  const view=u.id===LAN.id?battle:LAN.views.get(u.id);if(!view?.skeleton?.data?.findAnimation(name)){note('Original pose unavailable '+name);return;}
  const now=clock(),entry={id:u.id,name,start:now,until:loop?Infinity:now+duration,loop,life:u.viviana196?.life};poses.set(u.id,entry);
 }
 // Render-time pose ownership prevents the generic Idle/Attack snapshot updater
 // from erasing a charge pose every 50 ms. Only authored animation time changes.
 const poseState=new WeakMap();
 function applyPose(sk){if(sk.data!==models.viviana196?.data)return;let u;if(hero.key==='viviana'&&sk===battle?.skeleton)u=LAN.me;else for(const v of LAN.views.values())if(v.skeleton===sk){u=v.net;break;}
  const p=u&&poses.get(u.id);if(!p||!u.alive||p.life!==u.viviana196?.life||frameTime>p.until)return;
  let st=poseState.get(sk);if(!st){st={state:new spine.AnimationState(new spine.AnimationStateData(sk.data)),key:''};poseState.set(sk,st);}const key=p.name+':'+p.start;
  if(st.key!==key){st.state.setAnimation(0,p.name,p.loop).mixDuration=0;st.key=key;}const duration=sk.data.findAnimation(p.name).duration;
  st.state.getCurrent(0).trackTime=p.loop?Math.max(0,frameTime-p.start):Math.min(duration,Math.max(0,frameTime-p.start)/Math.max(.01,p.until-p.start)*duration);st.state.apply(sk);sk.updateWorldTransform();
 }
 const drawSkeleton=combatDrawSkeletonBase10;combatDrawSkeletonBase10=function(model){applyPose(model.skeleton);return drawSkeleton.apply(this,arguments);};
 function sphere(color,opacity,radius=2.7){const m=new THREE.Mesh(new THREE.SphereGeometry(radius,24,12),new THREE.MeshBasicMaterial({color,transparent:true,opacity,depthWrite:false,side:THREE.FrontSide,blending:THREE.AdditiveBlending}));scene.add(m);return m;}
 function preview(friendly){const m=new THREE.Mesh(new THREE.RingGeometry(.970,1,64),new THREE.MeshBasicMaterial({color:friendly?0x8d682d:0xaf5138,transparent:true,opacity:friendly?.72:.74,depthWrite:false,depthTest:false,side:THREE.DoubleSide}));m.rotation.x=-Math.PI/2;m.renderOrder=12;scene.add(m);return m;}
 function visibleTarget(unitMap,e){return(e.hitTargets||[]).map(id=>unitMap.get(id)).find(u=>u&&u.visible!==false);}
 function handle(snap,unitMap){for(const e of snap.events||[]){
  if(e.type!=='viviana196'||seen.has(e.id))continue;seen.add(e.id);if(seen.size>2048)seen.delete(seen.values().next().value);
  if(Number.isFinite(e.time)&&snap.time-e.time>.75)continue;const u=unitMap.get(e.from);if(!u||u.hero!=='viviana'||u.visible===false||u.viviana196?.life!==e.life)continue;
  const p=bodyPoint(u),at={x:e.x??p.x,z:e.z??p.z},t=visibleTarget(unitMap,e);
  if(e.phase==='qCast'){pose(u,'Skill_1_Begin',.15);play(u,0,'vvana_skill_01_L_start_01',p,null,false,1,.5);}
  else if(e.phase==='qHit'){pose(u,e.final?'Skill_3_Attack_A':'Skill_1_Attack',e.final?.45:.18);play(u,0,e.final?'vvana_skill_01_L_hit_02':'vvana_skill_01_L_start_02',p,null,false,e.final?1.2:1,.7);arc(u,e);}
  else if(e.phase==='eCast'){pose(u,'Skill_2_Begin',.22);play(u,1,'vvana_skill_02_start_01',at,null,false,1,.7);}
  else if(e.phase==='eAttack'){pose(u,'Skill_2_Loop',.42);play(u,1,'vvana_skill_02_start_02',p,null,false,1,.7);if(t)play(u,1,'vvana_skill_02_hit_01',bodyPoint(t),null,false,1,.7);}
  else if(e.phase==='rCharge'){pose(u,'Skill_1_Idle',4,true);}
  else if(e.phase==='rRelease'){pose(u,'Skill_3_Attack_B',.65);play(u,2,'vvana_skill_03_L_start_03',p,null,false,1,.8);}
  else if(e.phase==='rImpact'){
   const radius=Math.max(4,Math.min(7,e.aoeRadius||4));play(u,2,'vvana_skill_03_L_hit_01',at,null,false,radius/4,.9);play(u,2,'vvana_skill_03_L_hit_02',at,null,false,radius/4,.8);
   const m=new THREE.Mesh(new THREE.RingGeometry(radius-.10,radius,64),new THREE.MeshBasicMaterial({color:0xefd6aa,transparent:true,opacity:.38,side:THREE.DoubleSide,depthWrite:false}));m.rotation.x=-Math.PI/2;m.position.set(at.x,.24,at.z);scene.add(m);bursts.add({mesh:m,until:clock()+.42,start:clock(),opacity:.38});
  }else if(e.phase==='rBlink'){pose(u,'Skill_3_Begin_A',.18);}
  else if(e.phase==='rEnd'){poses.delete(u.id);}
  else if(e.phase==='shieldStart')play(u,1,'vvana_buff_01',p,null,false,1,.55);
 }}
 function sync(snap=LAN.snapshot){
  if(!LAN.active||!snap){clear(false);return;}if(snap.time<lastTime-.5)clear(false);lastTime=snap.time;frameTime=Math.max(snap.time,Math.min(frameTime,snap.time+.1));
  const units=new Map((snap.units||[]).map(u=>[u.id,u]));handle(snap,units);const active=new Set();
  for(const u of units.values()){if(!u.alive||u.hero!=='viviana'||u.visible===false||!u.viviana196)continue;const s=u.viviana196,p=bodyPoint(u);
   for(const [kind,on,name]of[['charge',!!s.rCharge,'vvana_skill_01_L_buff'],['e',s.eRemaining>0,'vvana_skill_02_buff_01'],['enlightened',s.enlightenedRemaining>0,'vvana_skill_03_S_buff_02'],['shield',s.shield>0&&s.shieldRemaining>0,'vvana_buff_01']]){
    const key=u.id+':'+s.life+':'+kind;if(!on)continue;active.add(key);let h=loops.get(key);if(!h){h={id:u.id,life:s.life,kind,g:play(u,kind==='e'?1:2,name,p,()=>bodyPoint(units.get(u.id)||u),true,kind==='charge'?.65:1,99),bubble:kind==='shield'?sphere(0xf2dfb7,.10):null,preview:kind==='charge'?preview(u.team===LAN.me?.team):null};loops.set(key,h);}if(h.bubble)h.bubble.position.set(p.x,3.7,p.z);
    if(h.preview){const t=units.get(s.rCharge.target);h.preview.visible=!!t&&t.alive!==false&&t.visible!==false;if(t&&h.preview.visible){const tp=bodyPoint(t),min=s.rCharge.min??1,max=s.rCharge.max??3,radius=4+3*Math.max(0,Math.min(1,((s.rCharge.elapsed||0)-min)/Math.max(.001,max-min)));h.preview.position.set(tp.x,.25,tp.z);h.preview.scale.setScalar(radius);h.radius=radius;}}
   }
   const pp=poses.get(u.id);if(pp?.loop&&!s.rCharge)poses.delete(u.id);
  }
  for(const [key,h]of [...loops])if(!active.has(key)){stop(h.g);meshDrop(h.bubble);meshDrop(h.preview);loops.delete(key);}
  // This table is already filtered by authoritative projectile visibility. A
  // visible shot must remain readable when its caster is outside our fog view.
  const pseen=new Set();for(const p of snap.vivianaProjectiles196||[]){if(![p.x,p.z].every(Number.isFinite))continue;const owner=units.get(p.owner)||{id:p.owner,hero:'viviana',team:p.team,x:p.x,z:p.z};const key=String(p.id);pseen.add(key);let h=shots.get(key);if(!h){h={owner:p.owner,point:{x:p.x,z:p.z},ball:sphere(0xffe7b7,.7,.65),halo:sphere(0xdab6ed,.15,1.2),g:play(owner,2,'vvana_skill_01_L_buff',p,()=>h.point,true,.35,99,true)};shots.set(key,h);}h.point={x:p.x,z:p.z};h.ball.position.set(p.x,3.3,p.z);h.halo.position.copy(h.ball.position);}
  for(const [key,h]of [...shots])if(!pseen.has(key)){stop(h.g);meshDrop(h.ball);meshDrop(h.halo);shots.delete(key);}
  for(const g of [...bursts]){if(g.mesh){g.mesh.material.opacity=g.opacity*Math.max(0,(g.until-frameTime)/(g.until-g.start));if(clock()>=g.until){meshDrop(g.mesh);bursts.delete(g);}}else if(clock()>=g.vivianaUntil196){stop(g);}else if(!NATIVE10.groups.includes(g))bursts.delete(g);}
  for(const [id,p]of poses)if(!units.get(id)?.alive||clock()>p.until)poses.delete(id);
 }
 function clear(release=true){for(const g of [...bursts]){if(g.mesh)meshDrop(g.mesh);else stop(g);}bursts.clear();for(const h of loops.values()){stop(h.g);meshDrop(h.bubble);meshDrop(h.preview);}loops.clear();for(const h of shots.values()){stop(h.g);meshDrop(h.ball);meshDrop(h.halo);}shots.clear();poses.clear();seen.clear();lastTime=-Infinity;frameTime=0;
  if(release){for(const [key,t]of [...NATIVE10.textures])if(key.startsWith('viviana196:')){t.dispose();NATIVE10.textures.delete(key);}for(const [key,g]of [...NATIVE10.geometry])if(key.startsWith('viviana196:')){g.dispose();NATIVE10.geometry.delete(key);}}
 }
 const syncBase=lanSync;lanSync=function(s){const r=syncBase.apply(this,arguments);sync(s);return r;};
 const attackVisual=combatAttackVisual;combatAttackVisual=function(caster,e){const units=LAN.snapshot?.units||[],u=units.find(u=>u.id===e.from),t=units.find(u=>u.id===e.to),building=t&&['tower','base'].includes(t.kind);if(u?.hero==='viviana'&&u.viviana196?.eRemaining>0&&!building)return;return attackVisual.apply(this,arguments);};
 const tick=nTick10;nTick10=function(dt){const delta=Math.max(0,Math.min(.1,Number(dt)||0));frameTime=Math.min((Number(LAN.snapshot?.time)||frameTime)+.1,Math.max(frameTime,clock())+delta*Math.max(0,Number(gameSpeed)||0));const r=tick.apply(this,arguments);sync();return r;};
 const nc=nClear10;nClear10=function(){const r=nc.apply(this,arguments);clear(true);return r;};const cc=combatClear;combatClear=function(){const r=cc.apply(this,arguments);clear(true);return r;};
 return Object.freeze({clear,status:()=>({loops:loops.size,projectiles:shots.size,bursts:bursts.size,poses:poses.size,chargePreviews:[...loops.values()].filter(h=>h.preview).map(h=>({owner:h.id,radius:h.radius,visible:h.preview.visible})),textureKeys:[...NATIVE10.textures.keys()].filter(k=>k.startsWith('viviana196:')),notes:notes.slice(),originalEffects:Object.keys(effects)})});
})();
window.__VIVIANA_FX196=VIVIANA_FX196;
