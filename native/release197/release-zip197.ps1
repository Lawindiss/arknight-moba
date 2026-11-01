if ($PSVersionTable.PSEdition -ne 'Desktop' -or $PSVersionTable.PSVersion.Major -ne 5 -or $PSVersionTable.PSVersion.Minor -ne 1) { throw 'Release tooling requires native Windows PowerShell 5.1.' }
$env:PSModulePath = Join-Path $PSHOME 'Modules'
Import-Module Microsoft.PowerShell.Management,Microsoft.PowerShell.Utility -Force -ErrorAction Stop
$ErrorActionPreference='Stop'
$taskRoot=[IO.Path]::GetFullPath($PSScriptRoot)
if($taskRoot -ne '__ARK_BUILD_STAGE_WIN__'){throw 'Unexpected build workspace'}
$validation=Get-Content -Raw -Encoding UTF8 -LiteralPath (Join-Path $taskRoot 'package-final/validation.json') | ConvertFrom-Json
if(-not $validation.passed -or $validation.version -ne '1.9.7' -or $validation.build -ne 'ark-moba-release-197' -or -not $validation.extractPassed){throw 'Package validation not complete'}
$repoRoot='__ARK_RUNTIME_ROOT__'
& '__ARK_NODE_EXE__' (Join-Path $taskRoot 'freeze-game197.cjs') --verify
if($LASTEXITCODE -ne 0){throw 'Frozen game sources changed'}
foreach($pair in @(@('verification/game-freeze197.json','freezeSHA256'),@('verification/final-ready197.json','readinessSHA256'),@('game/assets-manifest.json','manifestSHA256'))){if((Get-FileHash -LiteralPath (Join-Path $taskRoot $pair[0])).Hash.ToLowerInvariant() -ne $validation.($pair[1])){throw "Package proof mismatch: $($pair[0])"}}
$root=Join-Path $taskRoot 'package-final/release'
$out=Join-Path $taskRoot '灰烬交汇_v1.9.7_资源优化版_PC.zip'
foreach($p in @($root,$out)){if(-not [IO.Path]::GetFullPath($p).StartsWith($taskRoot+[IO.Path]::DirectorySeparatorChar,[StringComparison]::OrdinalIgnoreCase)){throw 'Path escaped stage'}}
if(Test-Path -LiteralPath $out){throw 'Release archive already exists'}
if(Test-Path -LiteralPath (Join-Path $taskRoot 'verification/distribution197.json')){throw 'Distribution report already exists; use fresh outputs'}
if((Get-FileHash -LiteralPath (Join-Path $root 'ARK moba.exe')).Hash.ToLowerInvariant() -ne $validation.sha256){throw 'Validated EXE changed'}
if((Get-FileHash -LiteralPath (Join-Path $root 'RadminVPN/Radmin_VPN_2.1.4951.1.exe')).Hash.ToLowerInvariant() -ne $validation.radminSHA256){throw 'Validated Radmin payload changed'}
$releaseFiles=@(Get-ChildItem -LiteralPath $root -Recurse -Force -File)
if($releaseFiles.Count -ne 2){throw 'Release folder must contain only the game executable and Radmin installer'}
Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem
$archive=[IO.Compression.ZipFile]::Open($out,[IO.Compression.ZipArchiveMode]::Create)
try{foreach($name in @('ARK moba.exe','RadminVPN/Radmin_VPN_2.1.4951.1.exe')){[IO.Compression.ZipFileExtensions]::CreateEntryFromFile($archive,(Join-Path $root $name),$name,[IO.Compression.CompressionLevel]::Optimal) | Out-Null}}finally{$archive.Dispose()}
$archive=[IO.Compression.ZipFile]::OpenRead($out)
try{if($archive.Entries.Count -ne 2){throw 'Unexpected distribution contents'};foreach($entry in $archive.Entries){$stream=$entry.Open();$algorithm=[Security.Cryptography.SHA256]::Create();try{$h=([BitConverter]::ToString($algorithm.ComputeHash($stream))).Replace('-','').ToLowerInvariant()}finally{$stream.Dispose();$algorithm.Dispose()};if($h -ne (Get-FileHash -LiteralPath (Join-Path $root $entry.FullName)).Hash.ToLowerInvariant()){throw 'ZIP content mismatch'}}}finally{$archive.Dispose()}
$result=[ordered]@{passed=$true;version='1.9.7';build='ark-moba-release-197';file=$out;bytes=(Get-Item -LiteralPath $out).Length;sha256=(Get-FileHash -LiteralPath $out).Hash.ToLowerInvariant();freezeSHA256=$validation.freezeSHA256;packageValidationSHA256=(Get-FileHash -LiteralPath (Join-Path $taskRoot 'package-final/validation.json')).Hash.ToLowerInvariant();entries=@('ARK moba.exe','RadminVPN/Radmin_VPN_2.1.4951.1.exe')}
& '__ARK_NODE_EXE__' (Join-Path $taskRoot 'freeze-game197.cjs') --verify
if($LASTEXITCODE -ne 0){throw 'Frozen game sources changed while creating distribution archive'}
$result | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $taskRoot 'verification/distribution197.json') -Encoding utf8
$result | ConvertTo-Json
