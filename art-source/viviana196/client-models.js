MODELS.viviana196=ASSETS_VIVIANA196.models.battle;
MODELS.viviana196Walk=ASSETS_VIVIANA196.models.walk;
function registerVivianaUi196(){
 const h=HEROES.viviana;LAN_SKILLS.viviana=h.skills.map(s=>s.desc);tacticalDescriptions.viviana=LAN_SKILLS.viviana;
 SKILL_VFX_DATA.viviana=h.skills.map(s=>({name:s.name,color:s.color,shape:s.shape,phases:{cast:[],hit:[],loop:[],end:[]}}));
}
function calibrateViviana196(m,walk){
 const sk=new spine.Skeleton(m.data),state=new spine.AnimationState(new spine.AnimationStateData(m.data));sk.setToSetupPose();state.setAnimation(0,walk?'Relax':'Idle',true);state.update(.2);state.apply(sk);sk.updateWorldTransform();
 let top=-Infinity,bottom=Infinity,feet=Infinity,left=Infinity,right=-Infinity,count=0;
 for(const sl of sk.slots){const a=sl.attachment,n=sl.data.name;if(!a||sl.color.a*(a.color?.a??1)<.001||/Sword|Blade|Candle|Flame|Light|Effect|FX|Eff_|C_Weapon/i.test(n))continue;let v;
  if(a instanceof spine.RegionAttachment){v=new Float32Array(8);a.computeWorldVertices(sl.bone,v,0,2);}else if(a instanceof spine.MeshAttachment){v=new Float32Array(a.worldVerticesLength);a.computeWorldVertices(sl,0,v.length,v,0,2);}else continue;
  for(let j=0;j<v.length;j+=2){left=Math.min(left,v[j]);right=Math.max(right,v[j]);top=Math.max(top,v[j+1]);bottom=Math.min(bottom,v[j+1]);if(/Foot|Shoe/i.test(n))feet=Math.min(feet,v[j+1]);}count++;
 }
 if(Number.isFinite(feet))bottom=feet;const height=top-bottom,reference=MODEL_HEIGHT153.chen,target=reference.height*reference.scale;
 if(count<10||!(height>100)||!(target>0))throw Error('Viviana original visible-body calibration failed');
 const chest=sk.findBone('F_Chest')||sk.findBone('F_Chest4');m.scale=target/height;m.bottom=bottom;m.centerX=chest?.worldX??(left+right)/2;
 const row={height,scale:m.scale,bottom,centerX:m.centerX,expansion1517:true,viviana196:true,reference:'chen'};MODEL_HEIGHT153[walk?'viviana196Walk':'viviana196']=row;m.height153=row;delete m.scaleCorrection149;
 m.vivianaCalibration196={count,height,bottom,top,left,right,target,worldHeight:target*CHAR_SCALE,walk,method:'original visible body in Idle/Relax; original foot attachment soles; existing Chen unified display height'};
}
let vivianaModelPending196=null;
async function loadVivianaModels196(){
 registerVivianaUi196();if(models.viviana196&&models.viviana196Walk)return models.viviana196;
 if(vivianaModelPending196)return vivianaModelPending196;
 vivianaModelPending196=(async()=>{for(const [key,walk]of[['viviana196',false],['viviana196Walk',true]])if(!models[key]){const m=await loadModel(MODELS[key]);calibrateViviana196(m,walk);models[key]=m;}
  const h=HEROES.viviana;for(const name of['Idle','Attack','Skill_1_Attack','Skill_2_Loop','Skill_3_Attack_A','Skill_3_Attack_B'])if(!models.viviana196.data.findAnimation(name))throw Error('Original Viviana animation missing: '+name);
  if(!models.viviana196Walk.data.findAnimation('Move'))throw Error('Original Viviana Move missing');
  h.atkAnim='Attack';h.atkEnd=1.26666665;h.atkScale=1;h.skills.forEach((s,i)=>{s.animation=s.anim=['Skill_1_Attack','Skill_2_Begin','Skill_3_Begin_A'][i];s.animEnd=models.viviana196.data.findAnimation(s.animation).duration;});
  const u=HERO_UNITS.hu_viviana;if(u){u.modelKey='viviana196';u.buildKey='viviana196Walk';u.attack='Attack';u.idle='Idle';u.move='Move';u.die='Die';}return models.viviana196;
 })().finally(()=>{vivianaModelPending196=null;});return vivianaModelPending196;
}
const vivianaModelsBase196=loadModels23;
loadModels23=async function(){await vivianaModelsBase196.apply(this,arguments);if(!MOBILE_BOOT177||MOBILE177.current==='viviana')await loadVivianaModels196();};
const vivianaMobileModelBase196=mobileLegacyHero177;
mobileLegacyHero177=async function(h){if(h==='viviana')return loadVivianaModels196();return vivianaMobileModelBase196.apply(this,arguments);};
