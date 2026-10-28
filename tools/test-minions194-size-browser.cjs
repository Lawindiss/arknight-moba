'use strict';
// Read-only visual-size probe. Reuse the maintained original SK animation and
// natural-wave fixtures, without re-running unchanged queue/collision tests.
const fs=require('node:fs'),path=require('node:path'),assert=require('node:assert/strict'),Module=require('node:module'),crypto=require('node:crypto');
const filename=path.join(__dirname,'test-minions194-browser.cjs'),base=fs.readFileSync(filename,'utf8');let source=base;
function change(old,next){assert.equal(source.split(old).length,2,old);source=source.replace(old,next);}
change("await page.mouse.click(20,20);","await require('./qa-camera194.cjs').unlockWorldGesture194({page,name:'__M194_EVAL',report});");
change("const run=await nativeRun(mobile);await natural(run);await endpoint(run,'A');await endpoint(run,'E');await cycles(run);",'const run=await nativeRun(mobile);await natural(run);');
change('render:{calls:renderer.info.render.calls',`bodyMetrics:minions.filter(m=>m.alive&&m.minion194&&m.skeleton&&isVisible(m)).map(m=>{const off=new spine.Vector2,size=new spine.Vector2;m.skeleton.getBounds(off,size);return{id:m.net?.id,code:m.minion194.code,role:m.role,team:m.team,sizeMul:m.sizeMul,animation:m.anim,rect:{x:(off.x+fxCanvas.width/2)*cssW/fxCanvas.width,y:cssH-(off.y+size.y+fxCanvas.height/2)*cssH/fxCanvas.height,w:size.x*cssW/fxCanvas.width,h:size.y*cssH/fxCanvas.height},foot:worldToScreen(m.x,0,m.z)};}),render:{calls:renderer.info.render.calls`);
const outArg=process.argv.find(x=>x.startsWith('--out='));assert(outArg,'Fresh report output required');const out=path.resolve(outArg.slice(6));assert(!fs.existsSync(out),'Preserve earlier visual evidence');fs.mkdirSync(out,{recursive:true});
fs.writeFileSync(path.join(out,'size-harness.cjs'),source,{flag:'wx'});fs.writeFileSync(path.join(out,'harness-provenance.json'),JSON.stringify({kind:'read-only-original-minion-size-probe',base:path.basename(filename),baseSHA256:crypto.createHash('sha256').update(base).digest('hex'),generatedSHA256:crypto.createHash('sha256').update(source).digest('hex'),sourceSubstitution:false,realSpineAttachmentBounds:true,naturalWavesUseOriginalMatch:true,queueRulesNotRetested:true},null,2),{flag:'wx'});
const m=new Module(filename,module);m.filename=filename;m.paths=Module._nodeModulePaths(__dirname);m._compile(source,filename);
