'use strict';
// Read-only native audit join. A CAB-local PS -> GameObject -> Renderer ->
// Material chain is required; legacy names never substitute for identities.
const fs=require('node:fs'),path=require('node:path'),assert=require('node:assert/strict'),U=require('./jian186-patch-utils.cjs'),{normalizeCustomData194,gradient}=require('../art-source/vfx194/shared/native-custom-source.cjs');
const root=path.resolve(__dirname,'..'),db=require('../art-source/vfx194/ranged/compile.cjs').compile().db,result={schemaVersion:1,notVisualAcceptance:true,heroes:['logos','wisdel','exusiai'],bindings:{},summary:{}};
for(const hero of result.heroes){
 const audit=JSON.parse(fs.readFileSync(path.join(root,'reports/vfx194/ranged/native-effects-'+hero+'.json'),'utf8')),rows=Object.values(db.bindings).flat().filter(r=>r.hero===hero&&r.kind==='particle'&&db.materials[r.nativeMaterialKeys194[0]].shader.includes('(CustomData)'));
 for(const row of rows){
  const effect=audit.effects[row.sourceEffect],ps=effect.objects.find(o=>o.type==='ParticleSystem'&&o.cab===row.nativeParticle.cab&&o.pathID===row.nativeParticle.pathID);assert(ps,'Exact CAB-scoped PS');
  const renderer=effect.objects.find(o=>o.type==='ParticleSystemRenderer'&&o.cab===ps.cab&&o.tree.m_GameObject.m_PathID===ps.tree.m_GameObject.m_PathID);assert(renderer,'Exact PS owner renderer');
  const key=ps.cab+':'+ps.pathID,mk=row.nativeMaterialKeys194[0],sourceMaterial=renderer.materials.find(m=>m.cab+':'+m.pathID===mk);assert(sourceMaterial,'Original material identity');
  result.bindings[key]={hero,sourceKey:key,particleSource:row.nativeParticle,rendererSource:{cab:renderer.cab,pathID:renderer.pathID,rawObjectSHA256:renderer.rawObjectSHA256},materialKey:mk,shaderProof:sourceMaterial.shader.rawObjectSHA256,custom:normalizeCustomData194(ps.tree.CustomDataModule,renderer.tree),startColor:gradient(ps.tree.InitialModule.startColor),colorOverLifetime:{enabled:ps.tree.ColorModule.enabled,gradient:gradient(ps.tree.ColorModule.gradient)}};
 }
 const bindings=Object.values(result.bindings).filter(r=>r.hero===hero);result.summary[hero]={rowBindings:rows.length,uniqueParticles:bindings.length,customEnabled:bindings.filter(r=>r.custom.enabled).length,originalStreamSets:[...new Set(bindings.map(r=>JSON.stringify(r.custom.rendererStreams)))],shaders:[...new Set(rows.map(r=>db.materials[r.nativeMaterialKeys194[0]].shader))]};
}
const out=path.join(root,process.argv.includes('--write-author')?'art-source/vfx194/ranged/custom-data-source.json':'reports/vfx194/ranged/custom-material-source-candidate.json');fs.writeFileSync(out,JSON.stringify(result));console.log(JSON.stringify({out,bytes:fs.statSync(out).size,sha256:U.sha256(fs.readFileSync(out)),summary:result.summary}));
