'use strict';
const fs=require('node:fs'),path=require('node:path'),assert=require('node:assert/strict'),root=path.resolve(__dirname,'../../..'),source=JSON.parse(fs.readFileSync(path.join(__dirname,'source-bindings.json'))),rows=JSON.parse(fs.readFileSync(path.join(__dirname,'current-rows.json'))),definitions=JSON.parse(fs.readFileSync(path.join(root,'reports/vfx194/support/native/current-definitions.json'))).constants,geometry=new Map(),seen=new Set();
function visit(v){if(!v||typeof v!=='object'||seen.has(v))return;seen.add(v);if(v.v&&v.uv&&v.tri)return;if(v.meshes)for(const[key,g]of Object.entries(v.meshes))if(g?.v&&g?.uv&&g?.tri){const old=geometry.get(key);if(old)assert.equal(JSON.stringify(old),JSON.stringify(g),'Ambiguous source geometry '+key);else geometry.set(key,g);}for(const x of Object.values(v))visit(x);}
visit(definitions);const groups=[],pending=[];
for(const hero of Object.keys(source.stats)){
 const audit=JSON.parse(fs.readFileSync(path.join(root,'reports/vfx194/support/native/native-effects-'+hero+'.json'))),files=new Set(),entries=new Map();
 for(const[b,record]of Object.entries(audit.bundles))for(const file of[b,...record.dependencies])files.add(path.join('D:/Hypergryph Launcher/games/Arknights Game/Arknights_Data/StreamingAssets/AB/Windows',file));
 for(const{r}of rows.filter(x=>x.hero===hero)){const b=source.bindings[hero+':'+(r.path||[r.effect,r.name,r.tex].join('#'))];if(b?.nativeRenderer194.renderMode!==4)continue;const g=geometry.get(r.mesh),key=hero+':'+b.nativeSource.renderer.cab+':'+b.nativeSource.renderer.pathID;if(!g){pending.push({key,mesh:r.mesh,reason:'No verified current geometry'});continue;}entries.set(key,{key,renderer:{cab:b.nativeSource.renderer.cab,pathID:b.nativeSource.renderer.pathID},meshAlias:r.mesh,geometry:g});}
 groups.push({name:hero,files:[...files],entries:[...entries.values()]});
}
assert.equal(pending.length,0,'Unknown current PS geometry cannot receive native vertex colors');const out=path.join(root,'reports/vfx194/support/mesh-color-requests.json');fs.writeFileSync(out,JSON.stringify({groups})+'\n');console.log(JSON.stringify({out,entries:groups.reduce((n,g)=>n+g.entries.length,0)}));
