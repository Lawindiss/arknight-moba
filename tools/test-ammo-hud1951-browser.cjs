'use strict';
// Actual installed Match, original HUD and canvas draws. No fake resource rows.
const fs=require('node:fs'),path=require('node:path'),assert=require('node:assert/strict'),Module=require('node:module');
const file=path.join(__dirname,'test-playerhud194-browser.cjs');let source=fs.readFileSync(file,'utf8');
function once(a,b){assert.equal(source.split(a).length,2,'Maintained ammo HUD QA anchor '+a.slice(0,80));source=source.replace(a,b);}
async function ammoCapture(c,label){
 const evidence=await E(`(()=>{const calls=[],oldBar=drawHealthBar,oldRect=roundRect,oldFill=uctx.fillRect,oldText=uctx.fillText;let active=null;drawHealthBar=function(...a){const record={name:a[7],hp:a[4],mp:a[9],rows:a[15]||[],rects:[],text:[]};calls.push(record);active=record;try{return oldBar.apply(this,a);}finally{active=null;}};roundRect=function(...a){if(active)active.rects.push({kind:'round',color:uctx.fillStyle,args:a.slice(0,4)});return oldRect.apply(this,a);};uctx.fillRect=function(...a){if(active)active.rects.push({kind:'fill',color:uctx.fillStyle,args:a.slice(0,4)});return oldFill.apply(this,a);};uctx.fillText=function(...a){if(active)active.text.push({color:uctx.fillStyle,args:a});return oldText.apply(this,a);};try{drawUI();}finally{drawHealthBar=oldBar;roundRect=oldRect;uctx.fillRect=oldFill;uctx.fillText=oldText;}return{hero:hero.key,me:LAN.id,rows:skillRows10(),api:__PLAYERHUD194.state(),ammo:__AMMO_HUD1951.state(),calls,icons:tacticalUI.slots.map(s=>({state:s.state.textContent,src:s.img.src,loaded:s.img.complete&&s.img.naturalWidth>0})),phone:[0,1,2].map(i=>document.querySelector('#mobileSkill'+i+' .mobileState149o')?.textContent),glError:renderer.getContext().getError()};})()`);
 const own=evidence.calls[0],bullets=own.rows.filter(r=>r.ammoHUD1951),mana=own.rects.find(r=>r.kind==='round'&&r.color==='#3d7ae0'),ammoRects=own.rects.filter(r=>r.kind==='fill'&&r.color==='#111816');
 const checks=[];const check=(name,value)=>{assert(value,name+' '+c.hero+'/'+label);checks.push({name,passed:true});};
 check('Actual local health bar receives ammunition',bullets.length>0);
 check('Actual blue mana fill is drawn',!!mana);
 check('Only ammunition is returned overhead; other resources stay in compact HUD',own.rows.every(r=>r.ammoHUD1951));
 check('Every magazine is drawn exactly once',ammoRects.length===bullets.length);
 check('All magazine rectangles are beneath the actual mana rectangle',ammoRects.every(r=>r.args[1]>=mana.args[1]+mana.args[3]+1.9));
 check('First magazine begins directly beneath mana',Math.abs(ammoRects[0].args[1]-(mana.args[1]+mana.args[3]+2))<.001);
 check('Legacy above-name path is absent for magazines',bullets.every(r=>!r.above149y));
 check('No ammunition duplicates in compact resources',evidence.api.rows.every(r=>!(r.kind==='ammo'||c.hero==='wisdel'&&r.label==='备弹')||!bullets.some(b=>b.label===r.label)));
 check('All original skill icons remain decoded',evidence.icons.every(i=>i.loaded));
 check('Original WebGL frame has no error',evidence.glError===0);
 if(label==='fractional-reserve'){
  check('Quarter-round state remains fractional',bullets[0].value===.25&&bullets[0].max===6);
  check('Actual canvas prints quarter round without rounding',own.text.some(t=>t.args[0]==='备弹 0.25/6'));
 }
 const entry={label,evidence,checks};(c.ammoProbes??=[]).push(entry);save();
 entry.screenshot=path.join(out,c.device+'-'+c.hero+'-'+label+'.png');await page.screenshot({path:entry.screenshot});save();
}
async function ammoPrepare(){return E(`(()=>{gameSpeed=0;const p=local23.players.find(u=>u.id===LAN.id),q=local23.players.find(u=>u.id!==LAN.id);for(const u of[p,q]){u.level=18;u.skillLv=[5,5,3];u.points=0;local23.stats(u);u.mp=u.maxMp;u.hp=u.maxHp;u.skillCd=[0,0,0];u.bot=false;u.input={x:0,z:0};u.dest=u.goal=u.path=null;u.cd=1e9;}syncLocal23('tick');LAN.lastRx=performance.now();tacticalHudUpdate(true);return{hero:p.hero};})()`);}
async function ammoCast(slot){const result=await E(`(()=>{const p=local23.players.find(u=>u.id===LAN.id),q=local23.players.find(u=>u.id!==LAN.id),ok=local23.intent(p.id,{type:'skill',i:${slot},p:{x:q.x,z:q.z,target:q.id}});syncLocal23('tick');LAN.lastRx=performance.now();tacticalHudUpdate(true);return{ok,rows:skillRows10(),buffs:LAN.me.buffs};})()`);assert.equal(result.ok,true,'Actual skill intent accepted: '+slot);return result;}
async function ammoScenarios(c){
 await ammoPrepare();
 if(c.hero==='wisdel'){
  await E(`(()=>{const p=local23.players.find(u=>u.id===LAN.id),q=local23.players.find(u=>u.id!==LAN.id);p.ew195.reserveQuarters=1;q.ew195.reserveQuarters=3;syncLocal23('tick');tacticalHudUpdate(true);})()`);
  await ammoCapture(c,'fractional-reserve');
  await E(`(()=>{const p=local23.players.find(u=>u.id===LAN.id);p.ew195.reserveQuarters=8;syncLocal23('tick');})()`);await ammoCast(2);await ammoCapture(c,'R-active');
 }else if(c.hero==='bagpipe'){await ammoCapture(c,'magazine');}
 else if(c.hero==='exusiai'){await ammoCast(0);await ammoCapture(c,'Q-magazine');await ammoCast(2);await ammoCapture(c,'R-magazine');}
 else{await ammoCast(c.hero==='ceobe'?1:2);await ammoCapture(c,'active-magazine');}
}
once("arg('heroes')||'mudrock'","arg('heroes')||'wisdel,typhon,exusiai,schwarz,ceobe,bagpipe'");
once("arg('devices')||'pc,mobile'","arg('devices')||'pc'");
once("kind:'playerhud194-native-browser-proof'","kind:'ammo-hud1951-native-browser-proof'");
once('async function backgrounds194(c){',[ammoCapture,ammoPrepare,ammoCast,ammoScenarios].map(f=>f.toString()).join('\n')+'\nasync function backgrounds194(c){');
once("if(!baseline&&process.argv.includes('--exercise'))await exercise(c);","await ammoScenarios(c);");
once('report.captureComplete=true;',"report.checks=report.cases.flatMap(c=>c.ammoProbes.flatMap(p=>p.checks));report.captureComplete=true;");
once('let child,browser,page;','let child,browser,page,sidecar;');
const a=source.indexOf("await page.route('**/assets/runtime-05-*.js',async r=>{"),b=source.indexOf('});await page.goto',a)+3;assert(a>0&&b>a);
source=source.slice(0,a)+"await page.route('**/assets/runtime-05-*.js',async r=>{assert.equal(U.sha256(await(await r.fetch()).body()),expected);await r.continue({url:'http://127.0.0.1:'+sidecar.address().port+'/ammo-probe.js'});});"+source.slice(b);
once('browser=await chromium.launch(',"{const anchor='\\ninitClient23();';assert.equal(source.split(anchor).length,2);assert(source.includes('/* AMMO_HUD1951_BEGIN */'));const body=Buffer.from(source.replace(anchor,'\\nwindow.__PLAYERHUD_QA194=s=>eval(s);\\n'+anchor));sidecar=http.createServer((req,res)=>{if(req.url!=='/ammo-probe.js'){res.writeHead(404);return res.end();}res.writeHead(200,{'Content-Type':'text/javascript','Content-Length':body.length,'Access-Control-Allow-Origin':'*'});res.end(body);});await new Promise(resolve=>sidecar.listen(0,'127.0.0.1',resolve));}browser=await chromium.launch(");
once('child?.kill();report.after=',"child?.kill();if(sidecar)await new Promise(resolve=>sidecar.close(resolve));report.after=");
const child=new Module(file,module);child.filename=file;child.paths=Module._nodeModulePaths(__dirname);child._compile(source,file);
