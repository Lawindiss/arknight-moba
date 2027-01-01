'use strict';
// Run each game in its own VM. Frozen resource dirs must contain game/lan-core.cjs
// and the five Unity sources loaded by match-lab.cjs. A rerun checks fingerprints.
const fs=require('node:fs'), path=require('node:path'), os=require('node:os');
const {spawn}=require('node:child_process');
const assert=require('node:assert/strict');
const [tree,output,n='3',...selection]=process.argv.slice(2);
assert.ok(tree && output,'node p0-batch.cjs <frozen root> <results dir> [workers] [--short | --full | --more-rooms | --watch-rooms | --more-solo | --watch-solo] [id ...]');
const short=selection[0]==='--short',full=selection[0]==='--full',extended=selection[0]==='--more-rooms';
const watch=['--watch-rooms','--watch-solo'].includes(selection[0]);
const solo=['--more-solo','--watch-solo'].includes(selection[0]);
if(short||full||extended||watch||solo)selection.shift();
const workers=Number(n);
assert.ok(Number.isInteger(workers)&&workers>=1&&workers<=8);
const otherRooms=[2,3,4,5,16,17,18,19];
const rooms=[0,1,8,9,...otherRooms];
const singles=Array.from({length:24},(_,i)=>i).filter(i=>!rooms.includes(i));
const jobs=selection.length?selection.map(Number):solo?singles.slice():watch?rooms.slice():extended?otherRooms.slice():
  [0,1,8,9,...Array.from({length:24},(_,i)=>i).filter(i=>![0,1,8,9].includes(i))];
if(extended)assert.ok(jobs.every(id=>otherRooms.includes(id)),'only the other 40 Hz matches may be extended');
if(solo)assert.ok(jobs.every(id=>singles.includes(id)),'only single-player games can be extended with this flag');
else if(watch)assert.ok(jobs.every(id=>rooms.includes(id)),'only 40 Hz matches can be monitored with --watch-rooms');
assert.ok(new Set(jobs).size===jobs.length&&jobs.every(i=>Number.isInteger(i)&&i>=0&&i<24));
process.env.ASH_BALANCE_BASELINE='0';
process.env.ASH_BALANCE_ROOT=path.resolve(tree);
const {digests}=require('./match-lab.cjs');
fs.mkdirSync(output,{recursive:true});
async function worker(){
  while(jobs.length){
    const id=jobs.shift(), log=path.join(output,id+'.log'),file=path.join(output,id+'.json');
    const limit=full||solo||watch||extended||(!short&&[0,1,8,9].includes(id))?1800:600;
    function check(record){
      assert.deepEqual(record.digests,digests);assert.equal(record.id,id);assert.equal(record.limit,limit);
      assert.equal(record.solo,singles.includes(id));
      if(watch)assert.equal(record.p0.enabled,false,'use --watch-* only for the original build');
      if(solo&&!watch)assert.ok(record.p0.enabled,'original solo build requires --watch-solo');
      if(full)assert.equal(record.p0.enabled,true,'full integrated runs require P0 lane monitoring');
      if((full||watch||solo)&&record.frames.at(-1).t>600)
        assert.ok(record.p0.lateWaveUnits>0&&Array.isArray(record.p0.loops)&&Array.isArray(record.p0.lateStalls));
    }
    if(fs.existsSync(file)){
      const old=JSON.parse(fs.readFileSync(file,'utf8'));
      check(old);
      continue;
    }
    const child=spawn(process.execPath,[path.join(__dirname,'p0-scrim.cjs'),tree,String(id),String(limit),...watch?['--watch']:[]],{
      windowsHide:true,env:{...process.env,ASH_P0_DIAGNOSTICS_DIR:path.resolve(output,'alerts')}});
    try{os.setPriority(child.pid,os.constants.priority.PRIORITY_BELOW_NORMAL);}catch{}
    let raw='';
    child.stdout.setEncoding('utf8').on('data',b=>{raw+=b;});
    child.stderr.pipe(fs.createWriteStream(log));
    await new Promise((resolve,reject)=>{
      child.on('error',reject);
      child.on('close',code=>code===0?resolve():reject(Error('match '+id+' failed, see '+log)));
    });
    const data=JSON.parse(raw);
    check(data);
    fs.writeFileSync(file,raw,{flag:'wx'});
    console.log(new Date().toISOString(),id,data.frames.at(-1).t,data.towers.length,data.p0.stalls.length);
  }
}
Promise.all(Array.from({length:workers},worker)).catch(e=>{console.error(e);jobs.length=0;process.exitCode=1;});
