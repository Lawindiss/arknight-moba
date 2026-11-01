'use strict';
// Retain the real file-import/timeline UI test and additionally prove that a
// cold on-demand roster is ready before each synchronous replay reconstruction.
const fs=require('node:fs'),path=require('node:path'),Module=require('node:module'),assert=require('node:assert/strict');
const file=path.join(__dirname,'test-pc-replay-rings1955-browser.cjs');
let source=fs.readFileSync(file,'utf8');
const anchor="const a=source.indexOf(' for(let i=0;i<cycles;i++){')";
assert.equal(source.split(anchor).length,2);
source=source.replace(anchor,`once('campRings:mapDecor.children',"resourcePolicy:window.__MOBILE_BOOT177.status(),rosterReady:!!LAN.snapshot&&mobileSnapshotReady177(LAN.snapshot),campRings:mapDecor.children");
once('assert.equal(report.errors.length,0);','assert.equal(report.errors.length,0);assert.equal(report.consoleErrors.length,0);');
${anchor}`);
source=source.replace("assert(Math.abs(report.replayInitial.before.replay.meta.duration-", "assert(report.replayInitial.before.rosterReady,'Cold imported replay roster must be ready');assert(Math.abs(report.replayInitial.before.replay.meta.duration-");
source=source.replace("assert.equal(s.before.documentId,origin,'Replay seek must rebuild in the same page');", "assert.equal(s.before.documentId,origin,'Replay seek must rebuild in the same page');assert(s.before.rosterReady,'Every seek has all required original models');assert.equal(s.before.campRings,report.replayInitial.before.campRings,'Repeated seeks do not retain old map rings');");
source=source.replace("kind:'pc1955-real-ui-replay-ring-probe'", "kind:'optimization197-real-replay-resource-lifecycle'");
const m=new Module(file,module);m.filename=file;m.paths=Module._nodeModulePaths(__dirname);m._compile(source,file);
