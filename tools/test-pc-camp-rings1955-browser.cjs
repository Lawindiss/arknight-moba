'use strict';
// Same-page hero selection regression probe. Runs only production UI actions.
const fs=require('node:fs'),path=require('node:path'),Module=require('node:module'),vm=require('node:vm'),assert=require('node:assert/strict');
const file=path.join(__dirname,'test-pc-memory1955-browser.cjs');let source=fs.readFileSync(file,'utf8');
function once(a,b){assert.equal(source.split(a).length,2,'Camp selection harness anchor '+a.slice(0,90));source=source.replace(a,b);}
once("kind:'pc1955-real-ui-resource-lifecycle'","kind:'pc1955-same-page-camp-ring-probe'");
once('models:Object.keys(models).length','campRings:mapDecor.children.filter(o=>o.name===\'Arena / natural camp clearing\').length,mapDecorChildren:mapDecor.children.length,models:Object.keys(models).length');
const a=source.indexOf(' for(let i=0;i<cycles;i++){'),b=source.indexOf(' assert.equal(report.errors.length,0);',a);assert(a>0&&b>a);
source=source.slice(0,a)+`
 report.selections=[];const origin=report.initial.before.documentId;
 for(const [phase,names]of [['same-hero',Array(5).fill('乌尔比安')],['alternating',['维什戴尔','乌尔比安','维什戴尔','乌尔比安','维什戴尔']]]){
  for(let i=0;i<names.length;i++){report.phase=phase+'-'+(i+1);await chooseHero(names[i]);await wait(400);const state=await snapshot(report.phase,true);assert.equal(state.before.documentId,origin,'Selection must stay within same document');report.selections.push({phase,hero:names[i],step:i+1,state});save();console.log(JSON.stringify({phase,step:i+1,campRings:state.after.campRings,mapDecor:state.after.mapDecorChildren,nodes:state.after.scene.nodes,geometry:state.after.scene.geometries,heap:state.heapAfter.usedSize}));}
 }
 report.selectionSummary={initialRings:report.initial.after.campRings,rings:report.selections.map(s=>s.state.after.campRings),mapDecor:report.selections.map(s=>s.state.after.mapDecorChildren),sceneNodes:report.selections.map(s=>s.state.after.scene.nodes),sceneGeometries:report.selections.map(s=>s.state.after.scene.geometries),sceneMaterials:report.selections.map(s=>s.state.after.scene.materials),heaps:report.selections.map(s=>s.state.heapAfter.usedSize)};
 report.selectionSummary.growthObserved=report.selectionSummary.rings.at(-1)>report.selectionSummary.initialRings;
 await page.screenshot({path:path.join(out,'selection-final.png')});
`+source.slice(b);
new vm.Script(source,{filename:__filename});
const m=new Module(file,module);m.filename=file;m.paths=Module._nodeModulePaths(__dirname);m._compile(source,file);
