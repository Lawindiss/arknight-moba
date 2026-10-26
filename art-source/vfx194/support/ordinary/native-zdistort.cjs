'use strict';
// Support-private extension of the verified material engine. It is deliberately
// not registered under another family's shader name/proof. The retained DXBC
// has RGBA Ram modulation, red-only disturb/dissolve and no premultiply branch.
const fs=require('node:fs'),path=require('node:path'),assert=require('node:assert/strict'),crypto=require('node:crypto');
const HERE=__dirname,shader='Torappu/Particles/ZDistort/Disturb(CustomData)',proof='3a86c6fceb491e30b3ce0f63ec1cbed3f637843bba69eeae67331ab8b91d8b32',sha=b=>crypto.createHash('sha256').update(b).digest('hex');
function once(s,a,b){assert.equal(s.split(a).length,2,'Known shared original material anchor: '+a.slice(0,70));return s.replace(a,b);}
function source(){
 const base=fs.readFileSync(path.join(HERE,'../../shared/native-custom-materials.js'),'utf8'),provenance=JSON.parse(fs.readFileSync(path.join(HERE,'shader-proof/Torappu_Particles_ZDistort_Disturb(CustomData)-provenance.json'))),form=JSON.parse(fs.readFileSync(path.join(HERE,'shader-proof/Torappu_Particles_ZDistort_Disturb(CustomData)-form.json')));assert.equal(provenance.rawSHA256,proof);assert.equal(form.rawShaderSHA256,proof);for(const p of provenance.programs)assert.equal(sha(fs.readFileSync(path.join(HERE,'shader-proof',p.file))),p.assemblySHA256);assert.equal(provenance.programs.filter(p=>p.programType===17).length,2);assert.equal(provenance.programs[2].DXBC_SHA256,provenance.programs[3].DXBC_SHA256);
 const defaults={};for(const p of form.form.m_PropInfo.m_Props){if(p.m_Type===2||p.m_Type===3)defaults[p.m_Name]=p['m_DefValue[0]'];else if(p.m_Type===0||p.m_Type===1)defaults[p.m_Name]=[0,1,2,3].map(i=>p['m_DefValue['+i+']']);}
 let s=base.replace('function createNativeCustomMaterials194','function createSupportNativeCustomMaterials194');
 s=once(s,"'Torappu/Particles/Additive':0,",JSON.stringify(shader)+':5,\n  '+"'Torappu/Particles/Additive':0,");
 s=once(s,'const defaults194={','const defaults194={'+JSON.stringify(shader)+':'+JSON.stringify(defaults)+',');
 s=once(s,'const knownShaders={0:',"const knownShaders={5:'"+proof+"',0:");
 s=once(s,'if(family194>3.5){mainUV=','if(family194>3.5&&family194<4.5){mainUV=');
 const fragment=`if(family194>4.5){
  if(rotateUV194>.5){mainUV=rotate194(mainUV,rotation0194);dissUV=rotate194(dissUV,rotation1194);auxUV=rotate194(auxUV,rotation2194);distUV=rotate194(distUV,rotation3194);}
  mainUV+=fract(mainFlow194*clock10);dissUV+=fract(dissFlow194*clock10);distUV+=fract(distFlow194*clock10);
  vec2 zOffset=(intensity194+vec2(b.y))*texture2D(dist194,distUV).r;
  mainUV+=zOffset*mainInfluence194;dissUV+=zOffset*dissInfluence194;
  vec4 zColor=texture2D(main194,mainUV)*tint194*color194*texture2D(aux194,auxUV);
  float zThreshold=amount194+b.x;
  float zCoverage=clamp((texture2D(diss194,dissUV).r-zThreshold+border194*(1.-even194(zThreshold+.5)))/max(border194,.00001),0.,1.);
  gl_FragColor=vec4(2.*zColor.rgb,clamp(2.*zColor.a*opacity194*zCoverage,0.,1.));return;
 }
 `;
 s=once(s,'mainUV+=(family194>1.5',fragment+'mainUV+=(family194>1.5');
 assert.equal(s.split("k===3?'_RamTex':'_WeightTex'").length,3);s=s.replaceAll("k===3?'_RamTex':'_WeightTex'","(k===3||k===5)?'_RamTex':'_WeightTex'");
 s=once(s,'u.mainInfluence194.value=k===3?','u.mainInfluence194.value=(k===3||k===5)?');
 s=once(s,'if(k<4&&!Array.isArray(m.validKeywords))','if((k<4||k===5)&&!Array.isArray(m.validKeywords))');
 s=once(s,"customOn=k>0&&k<4&&m.validKeywords.includes('_HGCUSTOMVERTEXSTREAM_ON')","customOn=k>0&&(k<4||k===5)&&m.validKeywords.includes('_HGCUSTOMVERTEXSTREAM_ON')");
 // Native ZDistort changes clip Z alone for Arknights' fixed Unity camera.
 // Its XY silhouette is unchanged. The MOBA uses its real world/camera depth
 // and original pass ZTest instead of copying unrelated Unity view constants.
 s=once(s,'s.mat.needsUpdate=true;s.color=[1,1,1,1];',"if(k===5)s.mat.userData.nativeCustom194.depthMapping='engine-world-depth; native Unity camera clip-Z warp not transplanted';s.mat.needsUpdate=true;s.color=[1,1,1,1];");
 return s;
}
module.exports={source,shader,proof};
