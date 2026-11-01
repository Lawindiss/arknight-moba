'use strict';
// Extend the existing delta envelope for the new public, visibility-filtered projectile table.
const assert=require('node:assert/strict');
const SERVER=[
 ["'chen','nearl2'],jungle:","'chen','nearl2','viviana'],jungle:",1],
 ["'bagpipe','zuole','chen'],mid:","'bagpipe','zuole','chen','viviana'],mid:",1],
 ['snap.ewProjectiles195||[]]),tablesChanged195','snap.ewProjectiles195||[],snap.vivianaProjectiles196||[]]),tablesChanged195',1],
 ['ewProjectiles195:snap.ewProjectiles195||[],','ewProjectiles195:snap.ewProjectiles195||[],vivianaProjectiles196:snap.vivianaProjectiles196||[],',3]
];
const CLIENT=[
 ['ewProjectiles195:(inc.ewProjectiles195||[]).slice(),','ewProjectiles195:(inc.ewProjectiles195||[]).slice(),vivianaProjectiles196:(inc.vivianaProjectiles196||[]).slice(),',1],
 ['if(inc.ewProjectiles195!==undefined)acc.ewProjectiles195=inc.ewProjectiles195.slice();','if(inc.ewProjectiles195!==undefined)acc.ewProjectiles195=inc.ewProjectiles195.slice();if(inc.vivianaProjectiles196!==undefined)acc.vivianaProjectiles196=inc.vivianaProjectiles196.slice();',1]
];
function strip(s,table){for(const[a,b,n]of table){if(s.includes(b)){assert.equal(s.split(b).length-1,n,'Installed transport anchor count');s=s.replaceAll(b,a);}else assert.equal(s.split(a).length-1,n,'Original transport anchor count');}return s;}
function patch(s,table){s=strip(s,table);for(const[a,b,n]of table){assert.equal(s.split(a).length-1,n);s=s.replaceAll(a,b);}return s;}
const patchServer=s=>patch(s,SERVER),stripServer=s=>strip(s,SERVER),patchRuntime=s=>patch(s,CLIENT),stripRuntime=s=>strip(s,CLIENT);
module.exports={patchServer,stripServer,patchRuntime,stripRuntime};
