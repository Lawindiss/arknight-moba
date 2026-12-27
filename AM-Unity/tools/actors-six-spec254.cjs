'use strict';
// Build a six-operator input manifest for bake-actors254.cjs from local 2.5.4 media.
// Each sheet samples only clips found on that actor. In particular the doctor's
// support skills are performed by Mon3tr, not by borrowing another operator's rig.
const fs=require('node:fs'),path=require('node:path'),vm=require('node:vm'),crypto=require('node:crypto'),assert=require('node:assert/strict');
const root=path.resolve(process.argv[2]||'D:/CodexBuild/ark-moba-sync197');
const read=(name,sha)=>{
  const b=fs.readFileSync(path.join(root,name));
  if(sha)assert.equal(crypto.createHash('sha256').update(b).digest('hex'),sha,name);
  return b;
};
const source=JSON.parse(read('docs/releases/2.5.4-source.json','b73edbce3e73d0ffd2224498aa2d537bfad1d2c213d71600207e2a94275ed368'));
const files=JSON.parse(read('docs/releases/2.5.4-files.json',source.fileInventorySHA256)).files;
function frozen(file){
  assert(file.startsWith('assets/')&&Object.hasOwn(files,file),file);
  return read(path.join(source.game,file),files[file].sha256);
}
const ctx=vm.createContext({console,Uint8Array,Int16Array,Float32Array,ArrayBuffer});
vm.runInContext(read('art-source/talulah202/preview/spine-webgl-3.8.js','91ec70eca4973bb944622a24e9a64b37af7f48467fac960218c78909051bce0f').toString(),ctx);
const {spine}=ctx;
const meta=name=>JSON.parse(read('art-source/'+name+'.json'));
const scripts=frozen('assets/release2540-f600154772715d40.js').toString('utf8');
const doctor=meta('kaltsit201/assets-meta');
const models={...meta('trio209/metadata').models,...meta('skadi210/metadata').models,
  kaltsit201:doctor.models.battle,kaltsitWalk201:doctor.models.walk};
for(const [id,key] of [['talulah202','front'],['talulahWalk202','walk']])
  models[id]=Object.fromEntries(['skel','atlas','png'].map(k=>[k,'assets/talulah202-'+key+'.'+k]));
const rigs={...meta('trio209/rigs'),...meta('skadi210/rigs')};
for(const [id,b] of [['kaltsit201',doctor.calibration.doctorIdle],['kaltsitWalk201',doctor.calibration.doctorMove]])
  rigs[id]={height:b.height,bottom:b.minY,centerX:(b.minX+b.maxX)/2};
// Same 3 timestamps and foot anchor as talulah202/model-calibration.js.
function measure(data,clip){
  const samples=[];
  for(const t of [0,.2,.4]){
    const skeleton=new spine.Skeleton(data);
    skeleton.setToSetupPose();
    clip.apply(skeleton,0,t,true,[],1,spine.MixBlend.setup,spine.MixDirection.mixIn);
    skeleton.updateWorldTransform();
    let top=-Infinity,low=Infinity,sole=Infinity;
    for(const slot of skeleton.slots){
      const a=slot.attachment,key=slot.data.name;
      if(!a||!/^F_/.test(key)||/weapon|light|shadow|effect|tail/i.test(key))continue;
      let v;
      if(a instanceof spine.MeshAttachment){
        v=new Float32Array(a.worldVerticesLength);a.computeWorldVertices(slot,0,v.length,v,0,2);
      }else if(a instanceof spine.RegionAttachment){
        v=new Float32Array(8);a.computeWorldVertices(slot.bone,v,0,2);
      }else continue;
      for(let i=1;i<v.length;i+=2){
        top=Math.max(top,v[i]);low=Math.min(low,v[i]);
        if(/foot|shoes/i.test(key))sole=Math.min(sole,v[i]);
      }
    }
    const chest=skeleton.findBone('F_Chest')||skeleton.findBone('F_Chest_01');
    samples.push({height:top-low,bottom:sole,centerX:chest?.worldX??0});
  }
  const median=k=>samples.map(s=>s[k]).sort((a,b)=>a-b)[1];
  return {height:samples.reduce((n,s)=>n+s.height,0)/samples.length,bottom:median('bottom'),centerX:median('centerX')};
}
function inspect(key,list){
  const {skel,atlas,png}=models[key];
  for(const file of [skel,atlas,png])assert(scripts.includes(file),file);
  const img=frozen(png),dims={width:img.readUInt32BE(16),height:img.readUInt32BE(20)};
  const page=new spine.TextureAtlas(frozen(atlas).toString('utf8'),()=>({getImage:()=>dims,setFilters(){},setWraps(){}}));
  const data=new spine.SkeletonBinary(new spine.AtlasAttachmentLoader(page)).readSkeletonData(new Uint8Array(frozen(skel)));
  for(const name of list)assert(data.findAnimation(name)?.duration>0,key+'/'+name);
  const {height,bottom,centerX}=rigs[key]||measure(data,data.findAnimation(list[0]));
  assert(height>0&&Number.isFinite(height+bottom+centerX),key);
  if(list[0]==='Move')console.log(key,'feet',data.bones.filter(b=>/foot|shoe/i.test(b.name)).map(b=>b.name));
  return {body:{skel,atlas,png,height,bottom,centerX},data};
}
const actors=[];
for(const [id,tag,attack,q,e,r] of [
  ['talulah','202','Attack','Skill_1','Skill_2_Attack','Skill_3_Begin'],
  ['lee','Trio209','Attack','Attack','Skill_2_Start','Skill_3_Start'],
  ['skadi','210','Attack','Attack_Begin','Attack','Idle'],
  ['magallan','Trio209','Attack','Idle','Skill','Skill'],
  ['ray','Trio209','Attack_Loop','Skill_1_Begin','Skill_1_Begin','Skill_3_Loop'],
  ['kaltsit','201','Attack','Idle','Idle','Idle']
]){
  const names=['Idle','Move',attack,q,e,r,'Die','Idle'];
  const battle=inspect(id+tag,names.filter(n=>n!=='Move')),walk=inspect(id+'Walk'+tag,['Move']);
  const clip=battle.data.findAnimation(attack);
  const contact=clip.timelines.flatMap(t=>t.events||[]).find(e=>e.data.name==='OnAttack')?.time;
  assert(contact>0&&contact<clip.duration,id+' OnAttack');
  console.log(id,contact,clip.duration,battle.body.height,walk.body.height);
  actors.push({id,names,contact,battle:battle.body,walk:walk.body});
}
const dir=path.resolve(__dirname,'../../../actors-stage');
fs.mkdirSync(dir,{recursive:true});
fs.writeFileSync(path.join(dir,'spec.json'),JSON.stringify({actors},null,2)+'\n');
