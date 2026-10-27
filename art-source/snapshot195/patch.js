'use strict';
const assert=require('node:assert/strict'),U=require('../../tools/jian186-patch-utils.cjs');
const TABLES=['flyingProjectiles195','logosFields195','ewProjectiles195'];
const RUNTIME_ANCHORS=[
 ['cqbwObjects1514:(inc.cqbwObjects1514||[]).slice(),','flyingProjectiles195:(inc.flyingProjectiles195||[]).slice(),logosFields195:(inc.logosFields195||[]).slice(),ewProjectiles195:(inc.ewProjectiles195||[]).slice(),cqbwObjects1514:(inc.cqbwObjects1514||[]).slice(),'],
 ['if(inc.cqbwObjects1514!==undefined)acc.cqbwObjects1514=inc.cqbwObjects1514.slice();','if(inc.flyingProjectiles195!==undefined)acc.flyingProjectiles195=inc.flyingProjectiles195.slice();if(inc.logosFields195!==undefined)acc.logosFields195=inc.logosFields195.slice();if(inc.ewProjectiles195!==undefined)acc.ewProjectiles195=inc.ewProjectiles195.slice();if(inc.cqbwObjects1514!==undefined)acc.cqbwObjects1514=inc.cqbwObjects1514.slice();']
];
const SERVER_ANCHORS=[
 ['const events=snap.events||[];const zonesChanged171=',"const events=snap.events||[];const tables195JSON=JSON.stringify([snap.flyingProjectiles195||[],snap.logosFields195||[],snap.ewProjectiles195||[]]),tablesChanged195=!prev||prev.tables195JSON!==tables195JSON;const zonesChanged171=" ,1],
 ['gladiiaZonesJson171:JSON.stringify(snap.gladiiaZones171||[])','tables195JSON,gladiiaZonesJson171:JSON.stringify(snap.gladiiaZones171||[])',3],
 ['swireShots158:snap.swireShots158||[],','flyingProjectiles195:snap.flyingProjectiles195||[],logosFields195:snap.logosFields195||[],ewProjectiles195:snap.ewProjectiles195||[],swireShots158:snap.swireShots158||[],',3],
 ['const changed=!!(zonesChanged171||','const changed=!!(tablesChanged195||zonesChanged171||',2]
];
function apply(s,pairs){for(const[a,b,n=1]of pairs){const count=x=>s.split(x).length-1,installed=count(b);if(installed){assert.equal(installed,n,'Exact installed snapshot195 anchor');assert.equal(s.split(b).join('').includes(a),false,'No mixed old/new snapshot195 anchor');}else{assert.equal(count(a),n,'Known snapshot195 source count '+a.slice(0,60));s=s.split(a).join(b);}}return s;}
function patchRuntime(s){return U.syntax(apply(s,RUNTIME_ANCHORS),'snapshot195-client.js');}
function patchServer(s){return U.syntax(apply(s,SERVER_ANCHORS),'snapshot195-server.cjs');}
function stripRuntime(s){for(const[a,b]of [...RUNTIME_ANCHORS].reverse())if(s.includes(b)){U.uniqueIndex(s,b);s=s.replace(b,a);}return s;}
function normalizeServer(s){for(const[a,b,n]of [...SERVER_ANCHORS].reverse())if(s.includes(b)){assert.equal(s.split(b).length-1,n);s=s.split(b).join(a);}return s;}
module.exports={TABLES,RUNTIME_ANCHORS,SERVER_ANCHORS,patchRuntime,patchServer,stripRuntime,normalizeServer,assets:()=>[]};
