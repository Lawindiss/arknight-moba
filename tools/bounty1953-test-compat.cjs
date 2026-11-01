'use strict';
// Preserve the later bounty layer when testing older installers' pure round trips.
// Installed Match engines still load the untouched original runtime/core bytes.
const B=require('../art-source/bounty1953/patch.js'),UI=require('../art-source/bounty1953/client-patch.js');
function core(source,apply){const has=source.includes(B.BEGIN),out=apply(has?B.stripCore(source):source);return has?B.patchCore(out):out;}
function runtime(source,apply){const hasCore=source.includes(B.BEGIN),hasUI=source.includes(UI.BEGIN);let out=source;if(hasUI)out=UI.stripRuntime(out);if(hasCore)out=B.stripRuntime(out);out=apply(out);if(hasCore)out=B.patchRuntime(out);if(hasUI)out=UI.patchRuntime(out);return out;}
module.exports={core,runtime};
