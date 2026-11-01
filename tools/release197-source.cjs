'use strict';
// Read-only source view for portable regression fixtures. Actual game bytes
// remain the installed input; a 196 reference is reconstructed only for tests
// which explicitly compare the old/new implementation of a bounded fix.
const fs=require('node:fs'),path=require('node:path'),assert=require('node:assert/strict'),U=require('./jian186-patch-utils.cjs');
const root=path.resolve(__dirname,'..');
function read(game=path.join(root,'game')){
 const html=fs.readFileSync(path.join(game,'moba_single.html'),'utf8'),runtime=U.linkedRuntime(html),source=fs.readFileSync(path.join(game,'assets',runtime),'utf8');
 return{game,html,runtime,source};
}
function baseline196(game){
 const {source}=read(game),modules=['pc-load','render','dom','fx-budget','logos-idle'].map(n=>require('../art-source/optimization197/'+n+'.cjs'));
 const normalized=source.replaceAll('ark-moba-release-197','ark-moba-release-196').replace("c.version='1.9.7';c.build='ark-moba-release-196'","c.version='1.9.6';c.build='ark-moba-release-196'");
 let plain=normalized;for(const m of [...modules].reverse())plain=m.stripRuntime(plain);
 assert.equal(U.sha256(plain),'398145e5030a44b3ab47982c3b08a9f2beddc8a5b8020fae5713741fb39a0eb0','Exact accepted 196 source must be recovered');
 let reapplied=plain;for(const m of modules)reapplied=m.patchRuntime(reapplied);assert.equal(reapplied,normalized,'All installed 197 transforms must restore every byte');return plain;
}
module.exports={read,baseline196};
