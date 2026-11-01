'use strict';
const assert=require('node:assert/strict');
const before="if(!s)throw Error('Original EW particle budget exhausted '+effect);";
const after='if(!s)continue;/* FX_BUDGET197: allocator saturation is a normal bounded drop, never abort the entire combat frame. */';
function replace(s,a,b){assert.equal(s.split(a).length,2,'Unique EW native budget anchor');return s.replace(a,b);}
function patchRuntime(s){if(s.includes(after))return s;return replace(s,before,after);}
function stripRuntime(s){if(!s.includes(after))return s;return replace(s,after,before);}
module.exports={patchRuntime,stripRuntime,before,after};
