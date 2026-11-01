'use strict';
// Reuse the accepted native PC launcher/toolchain. Change only release identity,
// then require fresh readiness + frozen game hashes before compilation.
const fs=require('node:fs'),path=require('node:path'),crypto=require('node:crypto'),assert=require('node:assert/strict');
const source='D:/CodexBuild/ark-moba-art1955',target='D:/CodexBuild/ark-moba-art197';
const sha=b=>crypto.createHash('sha256').update(b).digest('hex'),proof=[];
const receipt=path.join(target,'verification/pc-source197.json'),prior=fs.existsSync(receipt)?JSON.parse(fs.readFileSync(receipt,'utf8')):null;
fs.mkdirSync(path.join(target,'package-final/launcher-art'),{recursive:true});fs.mkdirSync(path.join(target,'verification'),{recursive:true});
function adapt(name){const input=fs.readFileSync(path.join(source,name),'utf8');let output=input.replaceAll('ark-moba-art1955','ark-moba-art197').replaceAll('ark-moba-release-1955','ark-moba-release-197').replaceAll('1.9.5','1.9.7').replaceAll('资源优化1955','全面优化197');
 for(const[a,b]of [['package195.ps1','package197.ps1'],['release-zip195.ps1','release-zip197.ps1'],['freeze-game195.cjs','freeze-game197.cjs'],['final-ready195.json','final-ready197.json'],['game-freeze195.json','game-freeze197.json'],['pc-host195.json','pc-host197.json'],['host-test195-v1','host-test197-v1'],['distribution195.json','distribution197.json']])output=output.replaceAll(a,b);
 if(name==='verification/smoke-pc195.cjs')output=output.replace("['jian','texas2','zuole','ceobe','ines','wisdel','logos']","['jian','texas2','zuole','ceobe','ines','wisdel','logos','viviana']");
 if(name==='package-final/Launcher.cs'){assert.equal(output.split('--disable-extensions --disable-sync').length,2);output=output.replace('--disable-extensions --disable-sync','--disable-extensions --disable-sync --disable-back-forward-cache');}
 const destName=name.replace('package195.ps1','package197.ps1').replace('release-zip195.ps1','release-zip197.ps1').replace('smoke-pc195.cjs','smoke-pc197.cjs');
 const dest=path.join(target,destName);if(fs.existsSync(dest)&&fs.readFileSync(dest,'utf8')!==output){assert.equal(sha(fs.readFileSync(dest)),prior?.files.find(f=>f.target===destName)?.sha256,'Refusing to overwrite independent PC source');}fs.writeFileSync(dest,output);
 proof.push({source:name,target:destName,sourceSHA256:sha(input),sha256:sha(output)});
}
for(const p of ['package-final/Launcher.cs','package195.ps1','release-zip195.ps1','verification/smoke-pc195.cjs'])adapt(p);
const splash='package-final/launcher-art/splash-cover.png';if(!fs.existsSync(path.join(target,splash)))fs.copyFileSync(path.join(source,splash),path.join(target,splash),fs.constants.COPYFILE_EXCL);assert.equal(sha(fs.readFileSync(path.join(source,splash))),sha(fs.readFileSync(path.join(target,splash))));
fs.writeFileSync(path.join(target,'package-final/更新说明.txt'),'灰烬交汇 1.9.7\r\nPC / Android 统一优化构建\r\n包含薇薇安娜和此前已实装角色、地图与补充特效。\r\n按选人与对局阵容准备模型和音效；减少界面重复写入与后处理显存；高分屏可在设置中选择清晰度。\r\nAndroid 延续资源拆分和离局 WebView 回收，修复重复暂停后的音频恢复。\r\n');
fs.writeFileSync(path.join(target,'verification/pc-source197.json'),JSON.stringify({passed:true,source,target,files:proof},null,2));console.log(JSON.stringify({passed:true,files:proof.length}));
