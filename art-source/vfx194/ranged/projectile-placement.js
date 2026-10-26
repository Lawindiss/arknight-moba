// Private Ceobe trail groups already follow the authoritative weapon sprite.
// Exclude the original prefab's saved scene-instance root exactly once. All
// child offsets and native particle modules, sprite units and shot rules stay.
const rangedProjectilePlacementStats194={excluded:0,sourceKeys:[],sourceMismatches:[]};
function rangedProjectilePlacement194(r,g,c,source){
 const native=source?.nativeParticle,key=native?.cab+':'+native?.pathID,p=RANGED_NATIVE194.projectilePlacementParticles[key];
 if(!p||c?.hero!==p.hero||source.sourceEffect!==p.effect||source.nativePath!==p.path)return r;
 // These exact null-effect rows are the private ASSETS_CEOBE149W extra trails.
 // Same-source body/cast, unanchored and hit groups are outside this owner.
 if(r.effect!=null||g?.phase!=='loop'||typeof g.anchor!=='function'||r.path!==p.path)return r;
 if(JSON.stringify(r.transformChain?.[0])!==JSON.stringify(p.serializedFirst)){
  if(!rangedProjectilePlacementStats194.sourceMismatches.includes(key))rangedProjectilePlacementStats194.sourceMismatches.push(key);
  throw Error('Exact original projectile root contract mismatch '+key);
 }
 rangedProjectilePlacementStats194.excluded++;
 if(!rangedProjectilePlacementStats194.sourceKeys.includes(key))rangedProjectilePlacementStats194.sourceKeys.push(key);
 return{...r,transformChain:[{p:[0,0,0],r:[0,0,0,1],s:[1,1,1]},...r.transformChain.slice(1)]};
}
