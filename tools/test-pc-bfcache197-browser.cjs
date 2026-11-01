'use strict';
// Validate the native PC launch policy: old 3D map documents must not remain in
// browser back/forward cache. Ordinary browser navigation still restores menus.
const fs=require('node:fs'),path=require('node:path'),Module=require('node:module'),assert=require('node:assert/strict');
const file=path.join(__dirname,'test-pc-memory1955-browser.cjs');let source=fs.readFileSync(file,'utf8');
function once(a,b){assert.equal(source.split(a).length,2,a.slice(0,100));source=source.replace(a,b);}
once("kind:'pc1955-real-ui-resource-lifecycle'","kind:'optimization197-pc-no-bfcache-cross-map-lifecycle'");
once("ignoreDefaultArgs:['--disable-back-forward-cache'],",'');
once("args:['--use-angle=d3d11'","args:['--disable-back-forward-cache','--use-angle=d3d11'");
once('models:Object.keys(models).length','mapId:MAP.id,models:Object.keys(models).length');
once('assert.equal(report.errors.length,0);','assert.equal(report.errors.length,0);assert.equal(report.consoleErrors.length,0);');
const a=source.indexOf(' for(let i=0;i<cycles;i++){'),b=source.indexOf(' assert.equal(report.errors.length,0);',a);assert(a>0&&b>a);
source=source.slice(0,a)+`
 const browserPid=(await sys.send('SystemInfo.getProcessInfo')).processInfo.find(p=>p.type==='browser')?.id;assert(Number.isSafeInteger(browserPid));report.browserPid=browserPid;report.browserCommandLine=cp.execFileSync('powershell.exe',['-NoProfile','-NonInteractive','-Command',"(Get-CimInstance Win32_Process -Filter 'ProcessId = "+browserPid+"').CommandLine"],{windowsHide:true,encoding:'utf8'}).trim();assert(report.browserCommandLine.includes('--disable-back-forward-cache'),'Actual browser must use the native launch flag');report.crossMapPolicy='Back/forward cache disabled; current document uses unchanged PC graphics and resource tier';
 const ids=await page.locator('[data-map17]').evaluateAll(es=>es.map(e=>e.dataset.map17));assert(ids.length>=2);const initialMap=report.initial.before.mapId,otherMap=ids.find(id=>id!==initialMap);report.navigations=[];let prior=report.initial.before.documentId;
 for(const [n,id]of [otherMap,initialMap,otherMap].entries()){
  report.phase='cross-map-'+(n+1);await page.goto('http://127.0.0.1:'+port+'/?map='+encodeURIComponent(id)+'&mobile=0',{waitUntil:'commit',timeout});await ready();const s=await snapshot(report.phase,true);assert.notEqual(s.before.documentId,prior);prior=s.before.documentId;assert.equal(s.before.mapId,id);assert(!s.before.local&&!s.before.lanActive);report.navigations.push({index:n+1,id,state:s});save();console.log(JSON.stringify({crossMap:n+1,id,heap:s.heapAfter.usedSize,documents:s.domAfter.documents}));
 }
 report.phase='normal-history-return';await page.goBack({waitUntil:'commit',timeout});await ready();report.returnMenu=await snapshot('normal-history-return',true);assert.equal(report.returnMenu.before.mapId,initialMap);assert(!report.returnMenu.before.local&&!report.returnMenu.before.lanActive);assert(await page.locator('#draftQuick149s').isVisible(),'History return restores the ordinary menu');
 const rows=[...report.navigations.map(x=>x.state),report.returnMenu],base=report.initial.heapAfter.usedSize;report.navigationMemory={initialHeap:base,heaps:rows.map(x=>x.heapAfter.usedSize),documents:rows.map(x=>x.domAfter.documents),initialDocuments:report.initial.domAfter.documents};assert(rows.every(x=>x.domAfter.documents<=report.initial.domAfter.documents+3),'Cross-map navigation must not retain another complete document tree');assert(rows.every(x=>x.heapAfter.usedSize<base*1.35+32*1024*1024),'No second full map heap retained after GC');await page.screenshot({path:path.join(out,'returned-menu.png')});
`+source.slice(b);
const m=new Module(file,module);m.filename=file;m.paths=Module._nodeModulePaths(__dirname);m._compile(source,file);
