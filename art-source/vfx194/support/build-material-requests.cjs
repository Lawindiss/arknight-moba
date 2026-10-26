'use strict';
// Limit extraction to materials already bound to an actual support effect.
const fs=require('node:fs'),path=require('node:path'),assert=require('node:assert/strict');
const root=path.resolve(__dirname,'../../..'),source=JSON.parse(fs.readFileSync(path.join(__dirname,'source-bindings.json'))),heroes=Object.keys(JSON.parse(fs.readFileSync(path.join(__dirname,'ids.json')))),materials={};
for(const hero of heroes){
 const inventory=JSON.parse(fs.readFileSync(path.join(root,'reports/vfx194/support/native/native-effects-'+hero+'.json')));
 for(const effect of Object.values(inventory.effects))for(const renderer of effect.objects)for(const material of renderer.materials||[]){
  const key=material.cab+':'+material.pathID,bound=source.nativeMaterials[key];if(!bound||materials[key])continue;
  assert.equal(material.rawObjectSHA256,bound.source.rawObjectSHA256);
  materials[key]={...bound,texenv_st:Object.fromEntries(material.properties.m_TexEnvs.map(([name,p])=>[name,{s:[p.m_Scale.x,p.m_Scale.y],o:[p.m_Offset.x,p.m_Offset.y]}])),textures:material.textures,provenance:bound.source};
 }
}
assert.equal(Object.keys(materials).length,Object.keys(source.nativeMaterials).length);
const file=path.join(__dirname,'material-requests.json');fs.writeFileSync(file,JSON.stringify({schemaVersion:1,heroes,materials,visualAccepted:false})+'\n');console.log(JSON.stringify({file,materials:Object.keys(materials).length}));
