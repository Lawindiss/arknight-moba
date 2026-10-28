'use strict';
// Release metadata only; combat changes live in the separately audited PR8 adapter.
const assert=require('node:assert/strict'),U=require('../../tools/jian186-patch-utils.cjs');
const before={version:'1.9.4',build:'ark-moba-release-194'},after={version:'1.9.5',build:'ark-moba-release-1951'};
const pairs=[['const RELEASE164=\''+before.build+'\';','const RELEASE164=\''+after.build+'\';'],['"version":"'+before.version+'","build":"'+before.build+'"','"version":"'+after.version+'","build":"'+after.build+'"']];
function replaceKnown(s,a,b,count){const n=s.split(a).length-1,m=s.split(b).length-1;assert(n===count&&m===0||n===0&&m===count,'Exact known release metadata count');return n?s.split(a).join(b):s;}
function patchRuntime(s){s=replaceKnown(s,...pairs[0],1);s=replaceKnown(s,...pairs[1],2);return U.syntax(s,'release1951-metadata.js');}
function unpatchRuntime(s){s=replaceKnown(s,pairs[0][1],pairs[0][0],1);return replaceKnown(s,pairs[1][1],pairs[1][0],2);}
function patchConfig(s){const c=JSON.parse(s);assert(c.version===before.version&&c.build===before.build||c.version===after.version&&c.build===after.build);Object.assign(c,after);return JSON.stringify(c);}
function unpatchConfig(s){const c=JSON.parse(s);if(c.version===after.version&&c.build===after.build)Object.assign(c,before);else assert(c.version===before.version&&c.build===before.build);return JSON.stringify(c);}
const serverPair=['const BUILD13="'+before.build+'";','const BUILD13="'+after.build+'";'];
const patchServer=s=>replaceKnown(s,...serverPair,1),unpatchServer=s=>replaceKnown(s,serverPair[1],serverPair[0],1);
module.exports={before,after,patchRuntime,unpatchRuntime,stripRuntime:unpatchRuntime,patchConfig,unpatchConfig,patchServer,unpatchServer,assets:()=>[]};
