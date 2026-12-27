'use strict';
// node tools/bake-actors254.cjs --spec=tools/summons254.json --out=../../MIG-02/summons
// node tools/sync-summons254.cjs [--check]
const fs=require('node:fs'),path=require('node:path'),assert=require('node:assert/strict'),crypto=require('node:crypto');
const spec=require('./summons254.json'),check=process.argv.includes('--check');
const stage=path.resolve(__dirname,'../../../MIG-02/summons'),units=path.resolve(__dirname,'../unity/Assets/Resources/Units');
const sha=b=>crypto.createHash('sha256').update(b).digest('hex');
function sync(file,data){
  const dest=path.join(units,file);
  if(check)assert.equal(sha(fs.readFileSync(dest)),sha(data),file);
  else fs.writeFileSync(dest,data);
}
for(const actor of spec.actors){
  const report=JSON.parse(fs.readFileSync(path.join(stage,'Review',actor.id+'.json')));
  assert.equal(report.id,actor.id);
  assert.deepEqual(report.clipChecks.map(x=>x.name),actor.names);
  assert(report.clipChecks.every(x=>!x.border&&x.occupied>0));
  for(const ext of ['json','png']){
    const name=actor.id+'.'+ext,b=fs.readFileSync(path.join(stage,'Actors',name));
    assert.equal(sha(b),ext==='json'?report.metadata:report.png);
    sync(name,b);
    const template=fs.readFileSync(path.join(units,'medicalDrone.'+ext+'.meta'),'utf8');
    const meta=template.replace(/^guid: .+$/m,'guid: '+sha('UNITY-MIG-02-R3/'+name).slice(0,32));
    sync(name+'.meta',meta);
  }
  console.log(actor.id,report.clipChecks.map(x=>x.name+':'+x.occupied).join(' '));
}
// ASSETS_INES149.art.ines_x_05, the original 2.5.4 shadow sentry plane.
const root=process.env.ASH254_GAME || 'D:/CodexBuild/ark-moba-sync197/.local/rel254/b3/game';
const bladeHash='09ecc9fe851b1a360d5c8f58c8c7327d4838116f4cbc3a269fe71ded7de45372';
const blade=fs.readFileSync(path.join(root,'assets',bladeHash+'.png'));
assert.equal(sha(blade),bladeHash);
assert.equal(blade.readUInt32BE(16),256);assert.equal(blade.readUInt32BE(20),256);
sync('inesBlade149.png',blade);
sync('inesBlade149.png.meta',fs.readFileSync(path.join(units,'medicalDrone.png.meta'),'utf8')
  .replace(/^guid: .+$/m,'guid: '+sha('UNITY-MIG-02-R3/inesBlade149.png').slice(0,32)));
console.log('inesBlade149 static',bladeHash);
