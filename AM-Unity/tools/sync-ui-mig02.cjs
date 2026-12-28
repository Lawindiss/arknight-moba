'use strict';
// UNITY-MIG-02-R1/R2. node tools/sync-ui-mig02.cjs <path-to-ark-moba-sync197> [--write]
// Requires the source project's Playwright and local Edge. No HTTP server, downloads or account.
const fs=require('node:fs'), path=require('node:path'), crypto=require('node:crypto'), assert=require('node:assert/strict');
const root=path.resolve(process.argv[2]||'D:/CodexBuild/ark-moba-sync197');
const writing=process.argv.includes('--write');
const resources=path.resolve(__dirname,'../unity/Assets/Resources');
const sha=b=>crypto.createHash('sha256').update(b).digest('hex');
const read=(file,hash)=>{
  const bytes=fs.readFileSync(file);
  if(hash)assert.equal(sha(bytes),hash,'Source mismatch: '+file);
  return bytes;
};
const release=name=>path.join(root,'docs/releases/2.5.4-'+name+'.json');
const source=JSON.parse(read(release('source'),'b73edbce3e73d0ffd2224498aa2d537bfad1d2c213d71600207e2a94275ed368'));
const inventory=JSON.parse(read(release('files'),source.fileInventorySHA256)).files;
const get=name=>{
  assert(Object.hasOwn(inventory,name),'Unlisted source: '+name);
  return read(path.join(root,source.game,name),inventory[name].sha256);
};
const roster=JSON.parse(get('lan-config.json')).heroes;
assert.equal(Object.keys(roster).length,45);
const changes=new Map();
function plan(file,data){
  data=Buffer.from(data);
  if(changes.has(file))assert(data.equals(changes.get(file)),'Conflicting output '+file);
  if(!fs.existsSync(file)||!read(file).equals(data))changes.set(file,data);
}
function texture(id,bytes){
  const file=path.join(resources,id+'.png');
  assert.equal(bytes.toString('hex',0,8),'89504e470d0a1a0a',id);
  assert(bytes.readUInt32BE(16)>=16&&bytes.readUInt32BE(20)>=16,id);
  plan(file,bytes);
  // Preserve every existing GUID. New assets inherit the same import settings as the matching slot.
  if(!fs.existsSync(file+'.meta')){
    const template=read(path.join(resources,'FrontEnd/flash.png.meta')).toString().replace('alphaUsage: 0','alphaUsage: 1').replace('alphaIsTransparency: 0','alphaIsTransparency: 1');
    assert(/^guid: [a-f0-9]{32}/m.test(template));
    plan(file+'.meta',template.replace(/^guid: [a-f0-9]{32}/m,'guid: '+sha('AM-Unity:254:'+id).slice(0,32)));
  }
}
async function collect(browser){
  // Observe the final registry after all native and hotfix overrides, not the early HEROES literal.
  const origin='http://127.0.0.1:8012', page=await browser.newPage({serviceWorkers:'block'});
  const runtime='assets/'+source.runtime;
  const js=get(runtime).toString().replace('const HEROES={','globalThis.readMedia254=()=>[HEROES,AVATARS,DRAFT_PRESENTATION149V.heroes,deploymentFocal179,SKILL_VFX_DATA];const HEROES={');
  page.on("pageerror",e=>console.log("registry-error",e.message.slice(0,130)));
  await page.route('**/*',async route=>{
    const u=new URL(route.request().url()), name=u.pathname.slice(1);
    if(u.origin!==origin||!Object.hasOwn(inventory,name))return route.abort();
    if(name===runtime)return route.fulfill({contentType:'application/javascript',body:js});
    const body=get(name);
    return route.fulfill({body,contentType:({'html':'text/html','js':'application/javascript','json':'application/json',
      'png':'image/png','svg':'image/svg+xml','webp':'image/webp'})[name.split('.').pop()]||'application/octet-stream'});
  });
  await page.goto(origin+'/moba_single.html',{waitUntil:'domcontentloaded'});
  await page.waitForFunction(()=>globalThis.readMedia254?.()[0].duke234,null,{timeout:20000});
  await page.waitForFunction(()=>window.__DEPLOYMENT_E2203 && window.__PORTRAIT_RELEASE201 && window.__DRAFT_PRESENTATION_RELEASE201?.portraits?.chongyue,null,{timeout:8500}).catch(()=>{});
  const h=await page.evaluate(()=>{
 const [heroes,avatars,common,focal,skills]=globalThis.readMedia254();
 return Object.keys(heroes).map(id=>{
  const def=window.__DEPLOYMENT_E2203?.definitions?.[id],bp=window.__DRAFT_PRESENTATION_RELEASE201?.portraits?.[id];
  const fallback=window.__PORTRAIT_RELEASE201?.inspect?.().find(x=>x.key===id&&!x.avatarFallback);
  const orig=common[id], portrait=orig?.portrait??'';
  return {id, labels:skills[id]?.map(s=>s.name),original:typeof portrait==='string'?portrait:portrait.href, name:heroes[id].name,focus:def?.focus?.pc||focal(id),eye:def?.eye,skin:orig?.skin,elite:orig?.elite,art:def?.pc||bp?.portrait||fallback?.src,dimensions:[fallback?.w,fallback?.h],position:bp?.portraitPosition};
 });
});
await page.close();
return h;
}
async function run(){
 const {chromium}=require(path.join(root,'tools/browser-dependencies.cjs'));
 const browser=await chromium.launch({channel:'msedge',headless:true,args:['--mute-audio','--disable-background-networking']});
 try{
 // In an HD-only rebuild the checked-in manifest is authoritative for the crop,
 // object and skill labels. Every source file still has to match the 2.5.4 inventory.
 const pinned=JSON.parse(read(path.join(resources,'PrtsArt.json'))).heroes;
 const known=new Map(pinned.map(e=>[e.id,{id:e.id,labels:e.skills,focus:[e.x,e.y,e.z],art:e.source}]));
 const rows=process.argv.includes('--frozen-art')?[...known.values()]:(await collect(browser)).map(row=>
   row.art?row:known.get(row.id));
 assert(rows.every(row=>row?.art&&row.focus?.length===3)&&new Set(rows.map(row=>row.id)).size===45,'Incomplete portrait bindings');
 const manifest={summons:[],heroes:[]};
 const screen=await browser.newPage();
 for(const [id,file] of Object.entries(source.summonerIcons)){
  const svg=get(file);assert.equal(sha(svg),path.basename(file,'.svg'));
  const rendered=await screen.evaluate(async src=>{
    const canvas=document.createElement('canvas');canvas.width=canvas.height=256;
    const im=new Image();im.src='data:image/svg+xml;base64,'+src;await im.decode();
    canvas.getContext('2d').drawImage(im,0,0,256,256);
    return canvas.toDataURL().split(',')[1];
  },svg.toString('base64'));
  const bytes=Buffer.from(rendered,'base64');
  const loc=path.join(resources,'FrontEnd',id+'.png');
  assert(fs.existsSync(loc+'.meta'));
  plan(loc,bytes);
  manifest.summons.push({id,source:file,sha256:sha(bytes)});
 }
 console.log('icons',manifest.summons.length);
 assert.equal(rows.length,45);
 for(const row of rows) {
   const raw=get(row.art);
   const png=await screen.evaluate(async src=>{
      const im=new Image(); im.src='data:image/'+src.type+';base64,'+src.data; await im.decode();
      // Keep the verified portrait pixels. Zoom and crop are separate per display surface.
      const c=document.createElement('canvas');
      c.width=im.naturalWidth;c.height=im.naturalHeight;
      c.getContext('2d').drawImage(im,0,0);
      return c.toDataURL().split(',')[1];
   },{type:path.extname(row.art).slice(1),data:raw.toString('base64')});
   const data=Buffer.from(png,'base64');
   texture('PrtsArt/'+row.id,data);
   const [x,y,z]=row.focus;
   manifest.heroes.push({id:row.id,x,y,z,skills:row.labels,source:row.art,sha256:sha(data)});
 }
 console.log('portraits',manifest.heroes.length);
 plan(path.join(resources,'PrtsArt.json'),Buffer.from(JSON.stringify(manifest,null,2)+'\n'));
 if(!writing && changes.size) throw new Error('UI output differs: '+[...changes.keys()].slice(0,5));
 if(writing)for(const [name,data] of changes){fs.mkdirSync(path.dirname(name),{recursive:true});fs.writeFileSync(name,data);}
 console.log('files changed',changes.size);
 }finally{await browser.close()}
}
run().catch(e=>{console.error(e);process.exitCode=1});