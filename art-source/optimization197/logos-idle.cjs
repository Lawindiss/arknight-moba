'use strict';
const assert=require('node:assert/strict');
const before="if(v){mobPlay(v,'Idle',true);if(u.id===LAN.id)mode='idle';else v.mode='idle';}";
const after="/* LOGOS_REMOTE_IDLE197 */ if(v){if(u.id===LAN.id){mobPlay(v,'Idle',true);mode='idle';}else enemyPlay(v,'idle');}";
function patchRuntime(s){if(s.includes(after))return s;assert.equal(s.split(before).length,2,'Exact Logos skill-end animation caller');return s.replace(before,after);}
function stripRuntime(s){if(!s.includes(after))return s;assert.equal(s.split(after).length,2);return s.replace(after,before);}
module.exports={patchRuntime,stripRuntime,before,after};
