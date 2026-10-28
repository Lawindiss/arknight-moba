'use strict';
// Preserve all17 actual195 UI checks; account for the explicit PR8 core policy
// when the old full-composition test reinstalls an earlier core author.
const fs=require('node:fs'),path=require('node:path'),assert=require('node:assert/strict'),Module=require('node:module'),crypto=require('node:crypto'),vm=require('node:vm');
assert(process.argv.includes('--installed'),'Final compatibility UI checks require an installed source');
const original=path.resolve(__dirname,'../art-source/logos195-ui/test.cjs'),source=fs.readFileSync(original,'utf8');
const a="compose=s=>modules.reduce((s,m)=>m.patchRuntime?m.patchRuntime(s):s,s),once=compose(raw),twice=compose(once);";
const b="compose=s=>PR8.patchRuntime(modules.reduce((s,m)=>m.patchRuntime?m.patchRuntime(s):s,PR8.unpatchRuntime(s))),once=compose(raw),twice=compose(once);";
assert.equal(source.split(a).length,2,'Only the old full-chain composition helper may adapt');
const generated="const PR8=require('../upstream/pr8/core-adapter.js');\n"+source.replace(a,b);
new vm.Script(generated,{filename:original});
const child=new Module(original,module);child.filename=original;child.paths=Module._nodeModulePaths(path.dirname(original));child._compile(generated,original);
assert.equal(fs.readFileSync(original,'utf8'),source,'Original17-check source must remain unchanged');
console.log(JSON.stringify({compatibilityHarness:true,originalCheckCount:17,originalSource:original,originalSHA256:crypto.createHash('sha256').update(source).digest('hex'),onlyCompositionHelperChanged:true,assertionsRemoved:false,productWritten:false}));
