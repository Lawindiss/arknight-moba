'use strict';
// UNITY-MIG-01-R2. node tools/sync-battle-media254.cjs <path-to-ark-moba-sync197> [--write]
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
const mediaPath=path.join(resources,'BattleMedia.json');
const media=JSON.parse(read(mediaPath));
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
    const sample=id.startsWith('Icons/') ? media.heroes.find(h=>h.id==='ulpian').icon : 'SkillIcons/ulpian_0';
    const template=read(path.join(resources,sample+'.png.meta')).toString();
    assert(/^guid: [a-f0-9]{32}/m.test(template));
    plan(file+'.meta',template.replace(/^guid: [a-f0-9]{32}/m,'guid: '+sha('AM-Unity:254:'+id).slice(0,32)));
  }
}
async function collect(browser){
  // Observe the final registry after all native and hotfix overrides, not the early HEROES literal.
  const origin='http://127.0.0.1:8012', page=await browser.newPage({serviceWorkers:'block'});
  const runtime='assets/'+source.runtime;
  const js=get(runtime).toString().replace('const HEROES={','globalThis.readMedia254=()=>[HEROES,AVATARS];const HEROES={');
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
  const rows=await page.evaluate(()=>{
    const [heroes,avatars]=globalThis.readMedia254();
    return Object.entries(heroes).map(([id,h])=>({id,avatar:avatars[id],icons:[...h.icons]}));
  });
  await page.close();
  assert.deepEqual(rows.map(h=>h.id).sort(),Object.keys(roster).sort());
  return rows;
}
async function run(){
  const {chromium}=require(path.join(root,'tools/browser-dependencies.cjs'));
  const browser=await chromium.launch({channel:'msedge',headless:true,args:['--mute-audio','--disable-background-networking']});
  const records=[];
  try{
    const rows=await collect(browser), canvas=await browser.newPage({serviceWorkers:'block'});
    await canvas.route('**/*',r=>r.abort());
    async function emit(src,id){
      assert(/^assets\/[\w.-]+\.(png|svg)$/.test(src),'Invalid icon: '+src);
      const raw=get(src);
      // Unity's Texture2D importer takes PNG. Render supplied SVG at its own viewport, no extra scaling.
      const bytes=src.endsWith('.png')?raw:Buffer.from(await canvas.evaluate(async data=>{
        const img=new Image();img.src='data:image/svg+xml;base64,'+data;await img.decode();
        const c=document.createElement('canvas');c.width=img.naturalWidth;c.height=img.naturalHeight;
        c.getContext('2d').drawImage(img,0,0);return c.toDataURL('image/png').split(',')[1];
      },raw.toString('base64')),'base64');
      texture(id,bytes);
      return {src,sha256:sha(raw),resource:id};
    }
    for(const row of rows){
      const {id,avatar,icons}=row,hero=roster[id];
      assert(/^[a-z0-9_]+$/i.test(id)&&hero);
      if(id==='talulah'&&icons.length===3)icons.push('assets/talulah202-icon-extra.png');
      assert.equal(icons.length,hero.extraSkill202?4:3,id);
      const icon='Icons/'+path.parse(avatar).name;
      const portrait=await emit(avatar,icon), skills=[];
      for(const [slot,src] of icons.entries()){
        const skill=slot===3?hero.extraSkill202:hero.skills[slot];
        // Four legacy heroes only carry a Q/E/R label, while the automatic extra E has no label.
        const key=skill.key||(slot===3?'KeyE':'Key'+skill.label[0]);
        assert.equal(key,['KeyQ',hero.extraSkill202?'Space':'KeyE','KeyR','KeyE'][slot],id);
        skills.push({slot,key,name:skill.name,...await emit(src,'SkillIcons/'+id+'_'+slot)});
      }
      let entry=media.heroes.find(h=>h.id===id);
      if(entry)entry.icon=icon;
      else media.heroes.push({id,icon,audio:[]});
      records.push({id,name:hero.name,portrait,skills});
    }
  }finally{await browser.close()}
  plan(mediaPath,JSON.stringify(media));
  plan(path.join(__dirname,'battle-media254.json'),JSON.stringify({version:source.version,
    runtimeSHA256:source.runtimeSHA256,inventorySHA256:source.fileInventorySHA256,heroes:records},null,2)+'\n');
  console.log({heroes:records.length,skills:records.reduce((n,h)=>n+h.skills.length,0),
    changes:changes.size,writing});
  if(writing)for(const [file,bytes] of changes)fs.writeFileSync(file,bytes);
  else if(changes.size){console.log([...changes.keys()].map(x=>path.basename(x)));process.exitCode=1}
}
run().catch(err=>{console.error(err);process.exitCode=1});
