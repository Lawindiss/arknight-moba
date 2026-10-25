'use strict';
const test=require('node:test');
const assert=require('node:assert/strict');
const path=require('node:path');
const {spawnSync}=require('node:child_process');

// main v1.9.3 replaces the stopToAttack184/render-frame internals with the
// attack188 lifecycle. Run its behavioral suite rather than restoring the old
// implementation just to satisfy obsolete private-field assertions.
test('player commands retain the main-branch attack188 lifecycle',()=>{
 const root=path.resolve(__dirname,'../..');
 const result=spawnSync(process.execPath,[path.join(root,'tools/test-walk-attack188.cjs')],{
  cwd:root,encoding:'utf8',windowsHide:true,timeout:120000,maxBuffer:4*1024*1024
 });
 assert.ifError(result.error);
 assert.equal(result.status,0,result.stderr||result.stdout);
});
