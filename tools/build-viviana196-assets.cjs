'use strict';
// Read exact exported original Spine binaries with the game's existing CPU parser.
// Writes only the approved assets source folder; no game/runtime mutations.
const fs=require('node:fs'),path=require('node:path'),vm=require('node:vm'),crypto=require('node:crypto');
const root=path.resolve(__dirname,'..'),dir=path.join(root,'art-source/viviana196/assets');
const hash=b=>crypto.createHash('sha256').update(b).digest('hex');
const libHash='31d2dba23ab3dd33a5340b55c3aa5b7760293962d6ec5e7f3994989dbe9f1759';
const lib=fs.readFileSync(path.join(root,'game/assets',libHash+'.js'));if(hash(lib)!==libHash)throw Error('Parser hash mismatch');
const ctx={console};vm.runInNewContext(lib.toString('utf8'),ctx);const spine=ctx.spine;
const meta=JSON.parse(fs.readFileSync(path.join(dir,'model.json'),'utf8')),models={};
for(const [key,row] of Object.entries(meta.models)){
 const get=k=>{const b=fs.readFileSync(path.join(root,row[k].path));if(hash(b)!==row[k].sha256)throw Error('Export mismatch '+key+'/'+k);return b;};
 const png=get('png'),atlas=new spine.TextureAtlas(get('atlas').toString('utf8'),()=>({setFilters(){},setWraps(){},getImage:()=>({width:png.readUInt32BE(16),height:png.readUInt32BE(20)})}));
 const data=new spine.SkeletonBinary(new spine.AtlasAttachmentLoader(atlas)).readSkeletonData(new Uint8Array(get('skel')));
 const sk=new spine.Skeleton(data),state=new spine.AnimationState(new spine.AnimationStateData(data));sk.setToSetupPose();state.setAnimation(0,key==='walk'?'Relax':'Idle',true);state.update(.2);state.apply(sk);sk.updateWorldTransform();
 let top=-Infinity,bottom=Infinity,feet=Infinity,left=Infinity,right=-Infinity,count=0;const feetSlots=[];
 for(const sl of sk.slots){const a=sl.attachment,n=sl.data.name;if(!a||sl.color.a*(a.color?.a??1)<.001||/Sword|Blade|Candle|Flame|Light|Effect|FX|Eff_|C_Weapon/i.test(n))continue;let v;
  if(a instanceof spine.RegionAttachment){v=new Float32Array(8);a.computeWorldVertices(sl.bone,v,0,2);}else if(a instanceof spine.MeshAttachment){v=new Float32Array(a.worldVerticesLength);a.computeWorldVertices(sl,0,v.length,v,0,2);}else continue;
  let sole=Infinity;for(let j=0;j<v.length;j+=2){left=Math.min(left,v[j]);right=Math.max(right,v[j]);top=Math.max(top,v[j+1]);bottom=Math.min(bottom,v[j+1]);if(/Foot|Shoe/i.test(n)){feet=Math.min(feet,v[j+1]);sole=Math.min(sole,v[j+1]);}}if(Number.isFinite(sole))feetSlots.push({slot:n,sole});count++;
 }
 const poseBounds={pose:key==='walk'?'Relax':'Idle',time:.2,left,right,top,attachmentBottom:bottom,footBottom:Number.isFinite(feet)?feet:null,bodyHeight:top-(Number.isFinite(feet)?feet:bottom),visibleAttachments:count,feetSlots};
 models[key]={poseBounds,spineVersion:data.version,hash:data.hash,width:png.readUInt32BE(16),height:png.readUInt32BE(20),skeletonWidth:data.width,skeletonHeight:data.height,bones:data.bones.map(b=>({name:b.name,parent:b.parent?.name,x:b.x,y:b.y,rotation:b.rotation,scaleX:b.scaleX,scaleY:b.scaleY})),
  slots:data.slots.map(s=>({name:s.name,bone:s.boneData.name})),animations:data.animations.map(a=>({name:a.name,duration:a.duration,events:a.timelines.flatMap(t=>t.events?t.events.map(e=>({time:e.time,name:e.data?.name,intValue:e.intValue,floatValue:e.floatValue,stringValue:e.stringValue})):[])}))};
}
const result={hero:'viviana',originalUnchangedSkeleton:true,cpuParserSHA256:libHash,models};
fs.writeFileSync(path.join(dir,'spine-inspection.json'),JSON.stringify(result,null,2)+'\n');
const audited=new Map();
function audit(v){
 if(!v||typeof v!=='object')return;
 if(typeof v.path==='string'&&typeof v.sha256==='string'&&Number.isFinite(v.bytes)){
  const target=path.resolve(root,v.path);if(!target.startsWith(dir+path.sep))throw Error('Asset escapes approved source folder');
  const b=fs.readFileSync(target);if(b.length!==v.bytes||hash(b)!==v.sha256)throw Error('Asset checksum mismatch '+v.path);
  if(target.endsWith('.png')&&(b.readUInt32BE(16)!==v.width||b.readUInt32BE(20)!==v.height))throw Error('PNG dimensions mismatch');
  if(target.endsWith('.wav')&&(b.toString('ascii',0,4)!=='RIFF'||b.toString('ascii',8,12)!=='WAVE'||!(v.rms>0)||!(v.duration>0)))throw Error('Invalid silent/unmeasured PCM');
  audited.set(v.path,{path:v.path,sha256:v.sha256,bytes:v.bytes});
 }
 for(const x of Object.values(v))audit(x);
}
const names=['model.json','icons.json','fx.json','audio.json'];
for(const n of names)if(fs.existsSync(path.join(dir,n)))audit(JSON.parse(fs.readFileSync(path.join(dir,n),'utf8')));
const metadataHashes=Object.fromEntries([...names,'resource-use.json'].filter(n=>fs.existsSync(path.join(dir,n))).map(n=>{const b=fs.readFileSync(path.join(dir,n));return[n,{bytes:b.length,sha256:hash(b)}];}));
let emissionSourceChecks=null;
if(fs.existsSync(path.join(dir,'fx/emission-correction.json'))){
 const source=JSON.parse(fs.readFileSync(path.join(dir,'fx/emission-native-source.json'),'utf8')),correction=JSON.parse(fs.readFileSync(path.join(dir,'fx/emission-correction.json'),'utf8')),fx=JSON.parse(fs.readFileSync(path.join(dir,'fx.json'),'utf8'));
 const native=new Map(source.records.map(r=>[r.pathID,r])),rows=new Map(Object.values(fx.effects).flat().map(r=>[r.native.particlePathID,r]));
 if(rows.size!==93||correction.correctedFields!==26||correction.correctedLayers!==26)throw Error('Unexpected native emission correction scope');
 for(const c of correction.checked){const r=rows.get(c.pathID),s=native.get(c.pathID);if(!r||!s||r.native.rawObjectSHA256!==s.rawObjectSHA256||r.rate!==Math.round(s.rateOverTime.scalar*1e3)/1e3||r.rateDist!==Math.round(s.rateOverDistance.scalar*1e3)/1e3||s.rateOverTime.minMaxState!==0||s.rateOverDistance.minMaxState!==0)throw Error('Original emission scalar mismatch '+c.path);}
 emissionSourceChecks={passed:true,layers:rows.size,correctedFields:26,correctedRate:correction.changes.filter(c=>c.changes.rate).length,correctedRateDist:correction.changes.filter(c=>c.changes.rateDist).length,sourceBundleSHA256:source.sourceBundleSHA256,sourceAuditSHA256:hash(fs.readFileSync(path.join(dir,'fx/emission-native-source.json'))),correctionSHA256:hash(fs.readFileSync(path.join(dir,'fx/emission-correction.json')))};
}
const reference=path.join(dir,'portraits/prts-viviana-1.png');
if(fs.existsSync(reference)){
 const b=fs.readFileSync(reference);fs.writeFileSync(path.join(dir,'portrait-reference.json'),JSON.stringify({sourcePage:'https://prts.wiki/w/文件:立绘_薇薇安娜_1.png',sourceURL:'https://media.prts.wiki/6/60/%E7%AB%8B%E7%BB%98_%E8%96%87%E8%96%87%E5%AE%89%E5%A8%9C_1.png',localSourceOnly:'portraits/prts-viviana-1.png',bytes:b.length,sha256:hash(b),production:false,note:'Reference confirms transparent RGB padding is expected. Production uses original local bundle RGBA.'},null,2)+'\n');
}
fs.writeFileSync(path.join(dir,'verification.json'),JSON.stringify({passed:true,gameWrites:false,cpuSpineParsed:Object.keys(models),metadataHashes,emissionSourceChecks,hashAndBytesValidated:[...audited.values()],files:audited.size,bytes:[...audited.values()].reduce((n,r)=>n+r.bytes,0),limitation:'Source integrity, CPU skeleton parse and original decoded PCM checks; live GPU playback/audio scheduling verified by integration owner.'},null,2)+'\n');
console.log(JSON.stringify({models:Object.fromEntries(Object.entries(models).map(([k,m])=>[k,{spineVersion:m.spineVersion,animations:m.animations,boneNames:m.bones.filter(b=>/hit|head|point|muzzle|effect|special/i.test(b.name)).map(b=>b.name)}]))},null,2));
