'use strict';
const fs=require('fs'),path=require('path'),crypto=require('crypto'),assert=require('assert/strict');
const root=__dirname,out=root+'/verification/source-freeze197.json';assert.equal(path.resolve(root).toLowerCase(),path.resolve('__ARK_BUILD_STAGE__/android').toLowerCase());
require('child_process').execFileSync(process.execPath,[root+'/generate-audio197.cjs','--verify'],{stdio:'inherit'});
const hash=p=>crypto.createHash('sha256').update(fs.readFileSync(p)).digest('hex');
function walk(dir){return fs.readdirSync(root+'/'+dir,{withFileTypes:true}).flatMap(e=>e.isDirectory()?walk(dir+'/'+e.name):[dir+'/'+e.name]);}
const names=[...walk('app/src/main/java'),...walk('app/src/main/res'),...walk('app/src/main/assets/shell'),...walk('tests'),'app/src/main/AndroidManifest.xml',...fs.readdirSync(root).filter(n=>/\.(?:cjs|ps1|py)$/.test(n))].sort();
const files=Object.fromEntries(names.map(n=>[n,hash(root+'/'+n)]));
if(process.argv.includes('--capture')){assert(!fs.existsSync(out));fs.mkdirSync(path.dirname(out),{recursive:true});fs.writeFileSync(out,JSON.stringify({version:'1.9.7',build:'ark-moba-release-197',createdAt:new Date().toISOString(),files},null,2));}
else{const before=JSON.parse(fs.readFileSync(out,'utf8'));assert.equal(before.build,'ark-moba-release-197');assert.deepEqual(files,before.files,'Frozen Android source changed');}
console.log(JSON.stringify({passed:true,sourceFiles:names.length,version:'1.9.7'}));
