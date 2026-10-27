'use strict';
const fs=require('node:fs'),path=require('node:path'),vm=require('node:vm'),crypto=require('node:crypto');
const sha=b=>crypto.createHash('sha256').update(b).digest('hex'),ENGINE_BEGIN='/* HERO_AUDIO194_BEGIN */',ENGINE_END='/* HERO_AUDIO194_END */',BEGIN='/* JIAN_AUDIO194_BEGIN */',END='/* JIAN_AUDIO194_END */';
function insert(source,begin,end,body){const i=source.indexOf(begin),j=source.indexOf(end,i);let out;if(i>=0){if(j<i||source.indexOf(begin,i+1)>=0||source.indexOf(end,j+1)>=0)throw Error('Audio194 duplicate/missing bounded markers');out=source.slice(0,i)+body+source.slice(j+end.length);}else{if(source.includes(end))throw Error('Audio194 orphan end');const anchor='\ninitClient23();';if(source.split(anchor).length!==2)throw Error('Audio194 unique init anchor');out=source.replace(anchor,'\n'+body+'\n'+anchor);}new vm.Script(out);return out;}
function engineBlock(){return fs.readFileSync(path.join(__dirname,'engine-client.js'),'utf8').trim();}
function patchEngine(source){return insert(source,ENGINE_BEGIN,ENGINE_END,engineBlock());}
function metadata(){return JSON.parse(fs.readFileSync(path.join(__dirname,'assets.json'),'utf8'));}
function block(){const raw=fs.readFileSync(path.join(__dirname,'client.js'),'utf8').trim();if(raw.split('__JIAN_AUDIO194_META__').length!==2)throw Error('Audio194 metadata placeholder');return raw.replace('__JIAN_AUDIO194_META__',()=>JSON.stringify(metadata()));}
function patchRuntime(source){return insert(patchEngine(source),BEGIN,END,block());}
function assets(){return Object.entries(metadata().clips).map(([key,c])=>{const source=path.join(__dirname,'audio',c.sourceFile||c.file),b=fs.readFileSync(source);if(b.length!==c.bytes||sha(b)!==c.sha256)throw Error('Jian194 original PCM hash '+key);return{key,file:path.basename(c.url),url:c.url,bytes:c.bytes,sha256:c.sha256,mime:'audio/wav',source};});}
module.exports={patchRuntime,patchEngine,metadata,block,engineBlock,assets,BEGIN,END,ENGINE_BEGIN,ENGINE_END};
