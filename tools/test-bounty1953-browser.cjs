'use strict';
// Actual installed game and Match settlement, using the maintained HUD camera harness.
const fs=require('node:fs'),path=require('node:path'),assert=require('node:assert/strict'),Module=require('node:module'),vm=require('node:vm'),crypto=require('node:crypto');
const file=path.join(__dirname,'test-playerhud194-browser.cjs');let source=fs.readFileSync(file,'utf8');
function once(a,b){assert.equal(source.split(a).length,2,'Maintained bounty browser anchor '+a.slice(0,80));source=source.replace(a,b);}
async function bountyScenarios(c){
 const inside=async(fn,...args)=>E('('+fn.toString()+')('+args.map(a=>JSON.stringify(a)).join(',')+')');
 function check(name,condition){assert(condition,name);(c.bountyChecks??=[]).push({name,passed:true});save();}
 const quote=await inside(function(){const m=local23,p=m.players.find(u=>u.id===LAN.id),q=m.players.find(u=>u.id!==LAN.id);gameSpeed=0;if(typeof m.bountyView1953!=='function')throw Error('Actual bounty core not installed');return{p:m.bountyView1953(p),q:m.bountyView1953(q),enabled:m.c.devSandbox!==true&&m.c.training176!==true};});
 check('Actual normal Match has enabled bounty rules and a baseline quote',quote.enabled&&quote.p.base===300&&quote.p.bonus===0&&quote.p.total===300);
 c.firstKill=await inside(function(){const m=local23,p=m.players.find(u=>u.id===LAN.id),q=m.players.find(u=>u.id!==LAN.id),before=p.gold,price=m.bountyView1953(q);q.hp=1;q.shield=0;m.damage(p,q,1e7,false,true,null);if(q.alive)throw Error('Actual core damage must kill target');syncLocal23('tick');LAN.lastRx=performance.now();scoreToggle(true);scoreUpdate(true);return{before,after:p.gold,price,quote:m.bountyView1953(p),events:m.events.filter(e=>e.type==='heroKill36'),badges:document.querySelectorAll('#scoreRows .bountyScore1953').length};});
 check('First actual kill awards base gold and sub-150 bounty stays hidden',c.firstKill.after-c.firstKill.before===c.firstKill.price.total&&c.firstKill.quote.display===0&&c.firstKill.badges===0);
 c.accrual=await inside(function(){const m=local23,p=m.players.find(u=>u.id===LAN.id),q=m.players.find(u=>u.id!==LAN.id),steps=[];while(m.bountyView1953(p).display<150&&steps.length<40){m.t+=1;q.alive=true;q.hp=q.maxHp;q.shield=0;q.respawn=0;q.buffs={};m.clearHeroCredit170(q);const before=p.gold,price=m.bountyView1953(q);m.damage(p,q,1e7,false,true,null);if(q.alive)throw Error('Actual repeated death must settle');syncLocal23('tick');LAN.lastRx=performance.now();scoreUpdate(true);steps.push({price,awarded:p.gold-before,quote:m.bountyView1953(p),badges:document.querySelectorAll('#scoreRows .bountyScore1953').length});}return{steps,player:m.bountyView1953(p),snapshot:LAN.snapshot.roster.find(u=>u.id===p.id).bounty1953};});
 check('Eligible actual kill income accrues displayed bounty without client ledger edits',c.accrual.steps.length>0&&c.accrual.steps.every(s=>s.price.total===s.awarded)&&c.accrual.player.display>=150&&c.accrual.snapshot.total===c.accrual.player.total);
 check('Positive bounties below 150 remain hidden in the actual scoreboard',c.accrual.steps.some(s=>s.quote.bonus>0&&s.quote.bonus<150)&&c.accrual.steps.filter(s=>s.quote.bonus<150).every(s=>s.badges===0));
 c.scoreboard=await inside(function(){scoreToggle(true);scoreUpdate(true);const row=document.querySelector('[data-score-id156="'+LAN.id+'"]'),badge=row?.querySelector('.bountyScore1953'),board=document.getElementById('matchBoard'),rect=e=>{const r=e.getBoundingClientRect();return{x:r.x,y:r.y,w:r.width,h:r.height,right:r.right,bottom:r.bottom};};return{text:badge?.textContent,title:badge?.title,badge:badge?rect(badge):null,cell:row?rect(row.children[0]):null,board:rect(board),scrollWidth:board.scrollWidth,clientWidth:board.clientWidth,viewport:{w:innerWidth,h:innerHeight},rows:document.querySelectorAll('[data-score-id156]').length,badges:document.querySelectorAll('#scoreRows .bountyScore1953').length,style:getComputedStyle(badge).fontSize};});
 check('Existing scoreboard shows authoritative +bounty with exact total tooltip',c.scoreboard.text==='+'+c.accrual.player.display+' 赏金'&&c.scoreboard.title.includes('击败奖励 '+c.accrual.player.total+' 龙门币')&&c.scoreboard.badges===1);
 check('Compact badge stays inside its original table cell and viewport',c.scoreboard.badge.w>0&&c.scoreboard.badge.h<=19&&c.scoreboard.badge.x>=c.scoreboard.cell.x-1&&c.scoreboard.badge.right<=c.scoreboard.cell.right+1&&c.scoreboard.badge.right<=c.scoreboard.viewport.w&&c.scoreboard.board.x>=0&&c.scoreboard.board.right<=c.scoreboard.viewport.w+1);
 c.scoreboardScreenshot=path.join(out,c.device+'-bounty-scoreboard.png');await page.screenshot({path:c.scoreboardScreenshot});
 c.payout=await inside(function(){const m=local23,p=m.players.find(u=>u.id===LAN.id),q=m.players.find(u=>u.id!==LAN.id);scoreToggle(false);clearAnn163();m.t+=1;q.alive=true;q.hp=q.maxHp;q.shield=0;q.respawn=0;q.buffs={};m.clearHeroCredit170(q);const price=m.bountyView1953(p),before=q.gold;p.hp=1;p.shield=0;m.damage(q,p,1e7,false,true,null);if(p.alive)throw Error('Actual bounty-holder death must settle');const e=m.events.filter(e=>e.type==='heroKill36'&&e.to===p.id).at(-1);syncLocal23('tick');LAN.lastRx=performance.now();updateEntities23();drawUI();const log=document.querySelector('#killLog163>div'),badge=log?.querySelector('.bountyKill1953');return{before,after:q.gold,price,event:e,badge:badge?.textContent,log:log?.textContent,banner:document.getElementById('killBanner163').textContent,afterQuote:m.bountyView1953(p)};});
 check('Killing the actual bounty holder pays base plus bonus exactly once',c.payout.after-c.payout.before===c.payout.price.total&&c.payout.event.bounty1953.total===c.payout.price.total&&c.payout.event.bounty1953.bonus===c.payout.price.bonus&&c.payout.event.kill163.shutdown===true);
 check('Native kill log and existing banner show the actual shutdown bonus',c.payout.badge==='+'+c.payout.price.bonus&&c.payout.banner.includes('赏金 +'+c.payout.price.bonus));
 c.shutdownScreenshot=path.join(out,c.device+'-bounty-shutdown.png');await page.screenshot({path:c.shutdownScreenshot});
 c.postKill=await inside(function(){scoreToggle(true);scoreUpdate(true);const row=document.querySelector('[data-score-id156="'+LAN.id+'"]');return{badge:row?.querySelector('.bountyScore1953')?.textContent||null,quote:LAN.snapshot.roster.find(u=>u.id===LAN.id).bounty1953};});
 check('Collected bounty clears from the dead holder after authoritative snapshot',c.postKill.badge===null&&c.postKill.quote.bonus===0);
 await inside(function(){scoreToggle(false);});
 if(c.device==='mobile'){
  // A separate real Match lets the local, living recipient see the shutdown banner.
  await fresh(c.hero);
  c.liveRecipient=await inside(function(){
   const m=local23,recipient=m.players.find(u=>u.id===LAN.id),holder=m.players.find(u=>u.id!==LAN.id),steps=[];
   gameSpeed=0;
   function revive(p){p.alive=true;p.hp=p.maxHp;p.shield=0;p.respawn=0;p.buffs={};m.clearHeroCredit170(p);}
   while(m.bountyView1953(holder).display<150&&steps.length<40){m.t+=1;revive(recipient);const price=m.bountyView1953(recipient),before=holder.gold;m.damage(holder,recipient,1e7,false,true,null);if(recipient.alive)throw Error('Live-recipient setup death must settle');steps.push({price,awarded:holder.gold-before,quote:m.bountyView1953(holder)});syncLocal23('tick');}
   if(m.bountyView1953(holder).display<150)throw Error('Live-recipient setup must earn visible bounty');
   clearAnn163();m.t+=1;revive(recipient);holder.hp=1;holder.shield=0;
   const price=m.bountyView1953(holder),before=recipient.gold;m.damage(recipient,holder,1e7,false,true,null);
   const e=m.events.filter(e=>e.type==='heroKill36'&&e.to===holder.id).at(-1);
   syncLocal23('tick');LAN.lastRx=performance.now();updateEntities23();lanFrame(0,performance.now());drawUI();tacticalHudUpdate(true);MOBILE149O.lastHud=-1;mobileHud149o(performance.now());
   return{steps,price,before,after:recipient.gold,recipientAlive:recipient.alive,holderAlive:holder.alive,event:e};
  });
  await wait(150);
  c.liveRecipient.ui=await inside(function(){const e=document.getElementById('killBanner163'),r=e.getBoundingClientRect(),b=document.querySelector('#killLog163 .bountyKill1953');return{banner:e.textContent,badge:b?.textContent,rect:{x:r.x,y:r.y,w:r.width,h:r.height,right:r.right,bottom:r.bottom},viewport:{w:innerWidth,h:innerHeight},localAlive:LAN.me.alive};});
  check('A living mobile recipient earns the real enemy shutdown payout',c.liveRecipient.recipientAlive&&!c.liveRecipient.holderAlive&&c.liveRecipient.after-c.liveRecipient.before===c.liveRecipient.price.total&&c.liveRecipient.steps.every(s=>s.awarded===s.price.total)&&c.liveRecipient.event.kill163.shutdown===true);
  check('Living-recipient mobile announcement contains the exact awarded bounty',c.liveRecipient.ui.localAlive&&c.liveRecipient.ui.banner.includes('赏金 +'+c.liveRecipient.price.bonus)&&c.liveRecipient.ui.badge==='+'+c.liveRecipient.price.bonus&&c.liveRecipient.ui.rect.right<=c.liveRecipient.ui.viewport.w);
  c.liveRecipientScreenshot=path.join(out,c.device+'-bounty-live-recipient.png');await page.screenshot({path:c.liveRecipientScreenshot});
 }
}
once("arg('out')||path.join(__dirname,'../reports/playerhud194/browser')","arg('out')||path.join(__dirname,'../reports/bounty1953/browser')");
once("Number(arg('port')||8973)","Number(arg('port')||8976)");
once("(arg('devices')||'pc,mobile')","(arg('platform')||arg('devices')||'pc,mobile')");
once("arg('heroes')||'mudrock'","arg('heroes')||'wisdel'");
once("kind:'playerhud194-native-browser-proof'","kind:'bounty1953-native-browser-proof',installedOnly:true,passed:false,actualMatchKills:true");
once('async function backgrounds194(c){',bountyScenarios.toString()+'\nasync function backgrounds194(c){');
once("if(!baseline&&process.argv.includes('--exercise'))await exercise(c);","await bountyScenarios(c);");
once('report.captureComplete=true;','report.passed=true;report.captureComplete=true;');
once('let child,browser,page;','let child,browser,page,sidecar;');
once('(async()=>{child=cp.spawn','(async()=>{await new Promise((resolve,reject)=>{const probe=require("node:net").createServer();probe.once("error",reject);probe.listen({host:"127.0.0.1",port,exclusive:true},()=>probe.close(resolve));});child=cp.spawn');
const a=source.indexOf("await page.route('**/assets/runtime-05-*.js',async r=>{"),b=source.indexOf('});await page.goto',a)+3;assert(a>0&&b>a);
source=source.slice(0,a)+"await page.route('**/assets/runtime-05-*.js',async r=>{assert.equal(U.sha256(await(await r.fetch()).body()),expected);await r.continue({url:'http://127.0.0.1:'+sidecar.address().port+'/bounty-probe.js'});});"+source.slice(b);
once('browser=await chromium.launch(',"{const anchor='\\ninitClient23();';assert.equal(source.split(anchor).length,2);const body=Buffer.from(source.replace(anchor,'\\nwindow.__PLAYERHUD_QA194=s=>eval(s);\\n'+anchor));sidecar=http.createServer((req,res)=>{if(req.url!=='/bounty-probe.js'){res.writeHead(404);return res.end();}res.writeHead(200,{'Content-Type':'text/javascript','Content-Length':body.length,'Access-Control-Allow-Origin':'*'});res.end(body);});await new Promise(resolve=>sidecar.listen(0,'127.0.0.1',resolve));}browser=await chromium.launch(");
once('child?.kill();report.after=',"child?.kill();if(sidecar)await new Promise(resolve=>sidecar.close(resolve));report.after=");
new vm.Script(source,{filename:__filename});
if(process.argv.includes('--syntax-only'))console.log(JSON.stringify({passed:true,harnessSHA256:crypto.createHash('sha256').update(source).digest('hex'),browserStarted:false}));
else{const child=new Module(file,module);child.filename=file;child.paths=Module._nodeModulePaths(__dirname);child._compile(source,file);}
