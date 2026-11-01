if ($PSVersionTable.PSEdition -ne 'Desktop' -or $PSVersionTable.PSVersion.Major -ne 5 -or $PSVersionTable.PSVersion.Minor -ne 1) { throw 'Release tooling requires native Windows PowerShell 5.1.' }
$env:PSModulePath = Join-Path $PSHOME 'Modules'
Import-Module Microsoft.PowerShell.Management,Microsoft.PowerShell.Utility -Force -ErrorAction Stop
$ErrorActionPreference='Stop'
$taskRoot=[IO.Path]::GetFullPath($PSScriptRoot)
if($taskRoot -ne '__ARK_BUILD_STAGE_WIN__'){throw 'Unexpected build workspace'}
$pcRoot=Join-Path $taskRoot 'package-final'
$gameRoot=Join-Path $taskRoot 'game'
$repoRoot='__ARK_RUNTIME_ROOT__'
function Verify-StagePath([string]$p){$resolved=[IO.Path]::GetFullPath($p);if(-not $resolved.StartsWith($taskRoot+[IO.Path]::DirectorySeparatorChar,[StringComparison]::OrdinalIgnoreCase)){throw "Path escaped stage: $p"};return $resolved}
$ready=Get-Content -Raw -Encoding UTF8 -LiteralPath (Join-Path $taskRoot 'verification/final-ready197.json') | ConvertFrom-Json
if(-not $ready.passed -or $ready.status -ne 'approved-for-build' -or $ready.version -ne '1.9.7' -or $ready.build -ne 'ark-moba-release-197'){throw 'Final game readiness proof is required'}
& '__ARK_NODE_EXE__' (Join-Path $taskRoot 'freeze-game197.cjs') --verify
if($LASTEXITCODE -ne 0){throw 'Frozen game sources changed'}
$release=Join-Path $pcRoot 'release'
$zip=Join-Path $pcRoot 'assets.zip'
foreach($p in @($release,$zip,(Join-Path $pcRoot 'temp'),(Join-Path $pcRoot 'resource-files'),(Join-Path $pcRoot 'extracted'),(Join-Path $pcRoot 'validation.json'))){Verify-StagePath $p | Out-Null;if(Test-Path -LiteralPath $p){throw "Fresh package output required; already exists: $p"}}
New-Item -ItemType Directory -Force -Path $release,(Join-Path $pcRoot 'temp') | Out-Null
$env:TEMP=Join-Path $pcRoot 'temp'
$env:TMP=$env:TEMP
$resources=[ordered]@{
 'game.html'=(Join-Path $gameRoot 'moba_single.html');'server.cjs'=(Join-Path $gameRoot 'lan-server.cjs');'core.cjs'=(Join-Path $gameRoot 'lan-core.cjs');'config.json'=(Join-Path $gameRoot 'lan-config.json')
 'node.bin'=(Join-Path $repoRoot '运行环境/node.exe');'host.cmd'=(Join-Path $repoRoot '启动局域网.cmd');'guide.txt'=(Join-Path $pcRoot '更新说明.txt');'splash.png'=(Join-Path $pcRoot 'launcher-art/splash-cover.png')
 'editor.html'=(Join-Path $gameRoot 'PRTS地图编辑器.html');'editor-map.js'=(Join-Path $gameRoot 'editor-map.js');'editor-guide.txt'=(Join-Path $gameRoot '地图工作室说明.txt')
}
Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem
$manifest=Get-Content -LiteralPath (Join-Path $gameRoot 'assets-manifest.json') -Raw -Encoding UTF8 | ConvertFrom-Json
$archive=[IO.Compression.ZipFile]::Open($zip,[IO.Compression.ZipArchiveMode]::Create)
try{foreach($name in $manifest.PSObject.Properties.Name){if($name -ne [IO.Path]::GetFileName($name) -or $name.Contains('..') -or $name.Contains('/') -or $name.Contains('\')){throw 'Invalid asset name'};$file=Join-Path $gameRoot "assets/$name";if((Get-Item -LiteralPath $file).Length -ne $manifest.$name.bytes){throw "Asset size mismatch: $name"};[IO.Compression.ZipFileExtensions]::CreateEntryFromFile($archive,$file,$name,[IO.Compression.CompressionLevel]::Optimal) | Out-Null} }finally{$archive.Dispose()}

$resourceDir=Join-Path $pcRoot 'resource-files'
New-Item -ItemType Directory -Path $resourceDir -Force | Out-Null
foreach($name in @($resources.Keys)){$resourceFile=Join-Path $resourceDir $name;Copy-Item -LiteralPath $resources[$name] -Destination $resourceFile;$resources[$name]=$resourceFile}
$exe=Join-Path $release 'ARK moba.exe'
$compilerArgs=@('/nologo','/codepage:65001','/target:winexe','/optimize+','/reference:System.Web.Extensions.dll','/reference:System.Windows.Forms.dll','/reference:System.Drawing.dll','/reference:System.IO.Compression.dll','/reference:System.IO.Compression.FileSystem.dll',"/out:$exe")
foreach($name in $resources.Keys){$compilerArgs+='/resource:'+$resources[$name]+','+$name}
$compilerArgs+="/resource:$zip,assets.zip"
$compilerArgs+=(Join-Path $pcRoot 'Launcher.cs')
& 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe' @compilerArgs
if($LASTEXITCODE -ne 0){throw 'Compilation failed'}
$assembly=[Reflection.Assembly]::LoadFile($exe)
$resources['assets.zip']=$zip
$hashes=[ordered]@{}
foreach($name in $resources.Keys){$expected=(Get-FileHash -LiteralPath $resources[$name]).Hash.ToLowerInvariant();$stream=$assembly.GetManifestResourceStream($name);if($null -eq $stream){throw "Missing resource $name"};$algorithm=[Security.Cryptography.SHA256]::Create();try{$actual=([BitConverter]::ToString($algorithm.ComputeHash($stream))).Replace('-','').ToLowerInvariant()}finally{$stream.Dispose();$algorithm.Dispose()};if($actual -ne $expected){throw "Embedded mismatch: $name"};$hashes[$name]=$actual}
$check=Start-Process -FilePath $exe -ArgumentList '--check' -WindowStyle Hidden -Wait -PassThru
if($check.ExitCode -ne 0){throw 'EXE check failed'}
$extracted=Join-Path $pcRoot 'extracted'
$extract=Start-Process -FilePath $exe -ArgumentList @('--extract-test',('"'+$extracted+'"')) -WindowStyle Hidden -Wait -PassThru
if($extract.ExitCode -ne 0){throw 'EXE extraction failed'}
foreach($name in @('moba_single.html','lan-core.cjs','lan-config.json','lan-server.cjs','PRTS地图编辑器.html','editor-map.js')){if((Get-FileHash -LiteralPath (Join-Path $extracted $name)).Hash -ne (Get-FileHash -LiteralPath (Join-Path $gameRoot $name)).Hash){throw "Extracted mismatch: $name"}}
foreach($name in $manifest.PSObject.Properties.Name){if((Get-FileHash -LiteralPath (Join-Path $extracted "assets/$name")).Hash -ne (Get-FileHash -LiteralPath (Join-Path $gameRoot "assets/$name")).Hash){throw "Extracted asset mismatch: $name"}}
$version=(Get-Item -LiteralPath $exe).VersionInfo.FileVersion
if($version -ne '1.9.7.0'){throw "Incorrect version: $version"}
New-Item -ItemType Directory -Path (Join-Path $release 'RadminVPN') -Force | Out-Null
Copy-Item -LiteralPath (Join-Path $repoRoot 'RadminVPN/Radmin_VPN_2.1.4951.1.exe') -Destination (Join-Path $release 'RadminVPN/Radmin_VPN_2.1.4951.1.exe')
$result=[ordered]@{passed=$true;version='1.9.7';build='ark-moba-release-197';exe=$exe;sha256=(Get-FileHash -LiteralPath $exe).Hash.ToLowerInvariant();radminSHA256=(Get-FileHash -LiteralPath (Join-Path $release 'RadminVPN/Radmin_VPN_2.1.4951.1.exe')).Hash.ToLowerInvariant();freezeSHA256=(Get-FileHash -LiteralPath (Join-Path $taskRoot 'verification/game-freeze197.json')).Hash.ToLowerInvariant();readinessSHA256=(Get-FileHash -LiteralPath (Join-Path $taskRoot 'verification/final-ready197.json')).Hash.ToLowerInvariant();manifestSHA256=(Get-FileHash -LiteralPath (Join-Path $gameRoot 'assets-manifest.json')).Hash.ToLowerInvariant();assetsVerified=$manifest.PSObject.Properties.Name.Count;embeddedResources=$hashes;extractPassed=$true}
& '__ARK_NODE_EXE__' (Join-Path $taskRoot 'freeze-game197.cjs') --verify
if($LASTEXITCODE -ne 0){throw 'Frozen game sources changed while packaging'}
$result | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath (Join-Path $pcRoot 'validation.json') -Encoding UTF8
Write-Output ($result | ConvertTo-Json -Depth 5 -Compress)

