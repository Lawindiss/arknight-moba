'use strict';
// Promote a CAB-scoped read-only extraction. Hash-named originals are copied
// without resampling; source game files and earlier archives stay untouched.
const fs=require('node:fs'),path=require('node:path'),crypto=require('node:crypto'),assert=require('node:assert/strict');
const root=path.resolve(__dirname,'../../../..'),source=path.join(root,'reports/vfx194/support/ordinary/cqbw-complete21/mesh-renderers-source.json');
const sha=b=>crypto.createHash('sha256').update(b).digest('hex'),bytes=fs.readFileSync(source),data=JSON.parse(bytes);
assert.equal(data.hero,'cqbw');
assert.equal(sha(bytes),'375efa5f4a6cb7b031915543fb2e73ab41cc88e41e80933de502e8ae2201264d');
function copy(file,folder,hash){const b=fs.readFileSync(path.join(root,file));assert.equal(sha(b),hash);const target=path.join(__dirname,folder,path.basename(file));fs.mkdirSync(path.dirname(target),{recursive:true});if(fs.existsSync(target))assert.deepEqual(fs.readFileSync(target),b);else fs.writeFileSync(target,b,{flag:'wx'});return path.relative(path.join(__dirname,'../ordinary'),target).replaceAll('\\','/');}
for(const asset of data.assets)asset.path=copy(asset.path,'textures',asset.sha256);
for(const mesh of Object.values(data.meshProvenance))mesh.file=copy(mesh.file,'meshes',mesh.decodedSHA256);
data.provenance.retainedExtraction={file:path.relative(root,source).replaceAll('\\','/'),sha256:sha(bytes),bytes:bytes.length};
data.provenance.promotion='Paths only; original geometry, UVs, decoded animation and raw source hashes unchanged';
fs.writeFileSync(path.join(__dirname,'source.json'),JSON.stringify(data));
console.log(JSON.stringify({hero:data.hero,effects:Object.keys(data.prefabs).length,renderers:Object.values(data.prefabs).reduce((n,p)=>n+p.renderers.length,0),sourceSHA256:sha(bytes)}));
