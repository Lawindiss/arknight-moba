'use strict';
// QA only. A trusted gesture must not hit the relocated upper-left camera tool.
// Product camera, input and rendering behavior are left intact.
const assert=require('node:assert/strict');
async function evaluate194(page,name,source){
 assert(/^__[A-Z0-9_]+$/.test(name),'Explicit existing QA eval hook required');
 return page.evaluate(({name,source})=>window[name](source),{name,source});
}
async function unlockWorldGesture194({page,name,report}){
 const before=await evaluate194(page,name,'window.__TARGETING181.state().cameraMode');
 const size=page.viewportSize();assert(size&&size.width>0&&size.height>0);
 const point={x:Math.round(size.width/2),y:Math.round(size.height/2)};
 await page.mouse.click(point.x,point.y);
 const after=await evaluate194(page,name,'window.__TARGETING181.state().cameraMode');
 assert.equal(after,before,'Audio-unlock gesture accidentally changed camera mode');
 assert.equal(after,'locked','Normal-view probe must begin with the original locked camera');
 if(report)(report.qaWorldGestures194??=[]).push({point,before,after});
}
async function assertActorVisible194({page,name,report,label}){
 const view=await evaluate194(page,name,`(()=>{const p=LAN.me;if(!p||!Number.isFinite(p.x)||!Number.isFinite(p.z))throw Error('Actual LAN actor required');camera.updateMatrixWorld(true);const v=new THREE.Vector3(p.x,1,p.z).project(camera);return{actor:p.id,hero:p.hero,ndc:{x:v.x,y:v.y,z:v.z},cameraMode:window.__TARGETING181.state().cameraMode,viewport:{width:innerWidth,height:innerHeight}};})()`);
 assert(Object.values(view.ndc).every(Number.isFinite),'Finite actual actor camera projection required');
 assert(Math.abs(view.ndc.x)<.95&&Math.abs(view.ndc.y)<.9&&Math.abs(view.ndc.z)<=1,'Actual actor is outside normal screenshot view: '+JSON.stringify({label,...view}));
 if(report)(report.qaActorViews194??=[]).push({label,...view});
 return view;
}
module.exports={unlockWorldGesture194,assertActorVisible194};
