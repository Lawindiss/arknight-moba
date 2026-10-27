'use strict';
// Positive allowlist only. This creates sources, never a game stage or a build.
const fs=require('node:fs'),path=require('node:path'),crypto=require('node:crypto'),assert=require('node:assert/strict'),vm=require('node:vm');
const source='D:/CodexBuild/ark-moba-art193-hud',target='D:/CodexBuild/ark-moba-art194',hash=b=>crypto.createHash('sha256').update(b).digest('hex');
assert(!fs.existsSync(target),'Fresh 194 template directory required; never replace an existing stage');
const exact=['stage-game193.cjs','ready193.cjs','freeze-game193.cjs','build-pc193.ps1','package193.ps1','release-zip193.ps1','finalize-release193.cjs','package-final/Launcher.cs','package-final/launcher-art/splash-cover.png','verification/audit-ready193.cjs','verification/smoke-pc193.cjs','verification/verify-pc193.py','android/app/src/main/AndroidManifest.xml','android/build.ps1','android/freeze-source193.cjs','android/normalize-apk.py','android/prepare-assets.cjs','android/test-address193.ps1','android/test-local-assets193.ps1','android/test-renderer193.ps1','android/test-replay193.ps1','android/verification/verify-apk193.py','android/verify-static193.cjs'];
function list(dir){return fs.readdirSync(path.join(source,dir),{withFileTypes:true}).flatMap(e=>{const n=path.posix.join(dir,e.name);assert(!e.isSymbolicLink());return e.isDirectory()?list(n):[n];});}
const names=[...exact,...['android/app/src/main/java','android/app/src/main/res','android/app/src/main/assets/shell','android/tests'].flatMap(list)].sort();
assert.equal(new Set(names).size,names.length);
const before=Object.fromEntries(names.map(n=>[n,hash(fs.readFileSync(path.join(source,n)))]));
function versionText(s){
 return s.replaceAll('ark-moba-art193-hud','ark-moba-art194').replaceAll('ark-moba-release-193','ark-moba-release-194').replace(/(?<![0-9.])1\.9\.3(?![0-9])/g,'1.9.4').replace(/\b1930100\b/g,'1940100').replace(/193(?=\.(?:cjs|ps1|py|json|txt)\b)/g,'194').replace(/193(?=-[a-z])/g,'194').replace(/\bv193\b/g,'v194').replace(/\bJian193\b/g,'Jian194').replaceAll('Stage193','Stage194').replaceAll('Stage193','Stage194').replaceAll('notice193','notice194')
 // These remain actual inherited source verifiers, not fictitious new scripts.
 .replaceAll('tools/test-texas194-visuals.cjs','tools/test-texas193-visuals.cjs');
}
function outName(n){return n.replace(/193(?=\.(?:cjs|ps1|py)\b)/g,'194');}
const psHost="if ($PSVersionTable.PSEdition -ne 'Desktop' -or $PSVersionTable.PSVersion.Major -ne 5 -or $PSVersionTable.PSVersion.Minor -ne 1) { throw 'Release tooling requires native Windows PowerShell 5.1.' }\r\n$env:PSModulePath = Join-Path $PSHOME 'Modules'\r\nImport-Module Microsoft.PowerShell.Management,Microsoft.PowerShell.Utility -Force -ErrorAction Stop\r\n";
const records=[];
for(const n of names){
 assert(!/(?:^|\/)(?:game|build|cache|outputs|release|extracted|resource-files|temp|\.gradle)(?:\/|$)/i.test(n));assert(!/\.(?:json|jks|keystore|apk|zip|exe|class|log)$/i.test(n));
 const b=fs.readFileSync(path.join(source,n)),dest=outName(n),full=path.join(target,dest);fs.mkdirSync(path.dirname(full),{recursive:true});let output=b;
 if(!n.endsWith('.png')){let s=versionText(b.toString('utf8').replace(/^\uFEFF/,''));
  if(n.endsWith('.ps1')){const at=s.indexOf("$ErrorActionPreference");assert(at>=0);s=s.slice(0,at)+psHost+s.slice(at);output=Buffer.from('\uFEFF'+s.replace(/\r?\n/g,'\r\n'));}
  else output=Buffer.from(s);
 }
 fs.writeFileSync(full,output,{flag:'wx'});records.push({source:n,file:dest,sourceSHA256:before[n],sha256:hash(output),bytes:output.length});if(dest.endsWith('.cjs'))new vm.Script(output.toString('utf8'),{filename:dest});
}
// Native comparison and signing use the actual immediately preceding release.
const staticFile=path.join(target,'android/verify-static194.cjs');let stat=fs.readFileSync(staticFile,'utf8');stat=stat.replace("base='D:/CodexBuild/ark-moba-art192/android'","base='D:/CodexBuild/ark-moba-art193-hud/android'").replace(".replaceAll('1.9.2','1.9.4').replaceAll('android:versionCode=\"1920100\"','android:versionCode=\"1940100\"')",".replaceAll('1.9.3','1.9.4').replaceAll('android:versionCode=\"1930100\"','android:versionCode=\"1940100\"')");fs.writeFileSync(staticFile,stat);
for(const file of ['android/verification/verify-apk194.py','finalize-release194.cjs']){const p=path.join(target,file);let s=fs.readFileSync(p,'utf8');s=s.replaceAll('D:/CodexBuild/ark-moba-art192/android/outputs/Arknight-MOBA-v1.9.2-android.1.apk','D:/CodexBuild/ark-moba-art193-hud/android/outputs/Arknight-MOBA-v1.9.3-android.1.apk').replaceAll('D:/CodexBuild/ark-moba-art192/game/assets-manifest.json','D:/CodexBuild/ark-moba-art193-hud/game/assets-manifest.json').replaceAll('signingIdentityMatchesV192','signingIdentityMatchesV193').replaceAll('differs from v192','differs from v193');fs.writeFileSync(p,s);}
for(const[n,h]of Object.entries(before))assert.equal(hash(fs.readFileSync(path.join(source,n))),h,'Immutable193 source changed: '+n);
const readme='灰烬交汇 v1.9.4\r\n本轮修复锏立绘与原版技能音效、缄默德克萨斯模型及行走和技能反馈、操作及训练设置、泉水与结构防御逻辑，并接入双方原版SK兵线表现。\r\n实际改动和验证以最终通过审核的版本说明为准。\r\n';fs.writeFileSync(path.join(target,'package-final/更新说明.txt'),'\uFEFF'+readme,{flag:'wx'});
const report={passed:true,source,target,templateOnly:true,stageCreated:false,buildExecuted:false,releaseAccepted:false,oldGameCopied:false,oldProofsCopied:false,keysCopied:false,sourceUnchanged:true,files:records,createdAt:new Date().toISOString()};fs.writeFileSync(path.join(target,'verification/template-source194.json'),JSON.stringify(report,null,2)+'\n',{flag:'wx'});console.log(JSON.stringify({passed:true,target,files:records.length,templateOnly:true,sourceUnchanged:true}));
