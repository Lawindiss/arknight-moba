if ($PSVersionTable.PSEdition -ne 'Desktop' -or $PSVersionTable.PSVersion.Major -ne 5 -or $PSVersionTable.PSVersion.Minor -ne 1) { throw 'Release tooling requires native Windows PowerShell 5.1.' }
$env:PSModulePath = Join-Path $PSHOME 'Modules'
Import-Module Microsoft.PowerShell.Management,Microsoft.PowerShell.Utility -Force -ErrorAction Stop
$ErrorActionPreference='Stop'
if(Test-Path -LiteralPath (Join-Path $PSScriptRoot 'verification/native-replay195.json')){throw 'Test report already exists; use fresh outputs'}
if([IO.Path]::GetFullPath($PSScriptRoot) -ne '__ARK_BUILD_STAGE_WIN__\android'){throw 'Unexpected Android test workspace'}
$taskClasses=Join-Path $PSScriptRoot 'verification/replay-native/classes'
if(Test-Path -LiteralPath $taskClasses){throw 'Fresh test class directory required'}
New-Item -ItemType Directory -Path $taskClasses | Out-Null
$taskJava=(Join-Path $env:JAVA_HOME 'bin')
$taskSource=Join-Path $PSScriptRoot 'app/src/main/java/cn/prts/arknightmoba/ReplayExport.java'
$taskTest=Join-Path $PSScriptRoot 'tests/ReplayExportTest.java'
$taskSourceHash=(Get-FileHash -LiteralPath $taskSource -Algorithm SHA256).Hash.ToLowerInvariant()
$taskTestHash=(Get-FileHash -LiteralPath $taskTest -Algorithm SHA256).Hash.ToLowerInvariant()
& (Join-Path $taskJava 'javac.exe') --release 8 -encoding UTF8 -d $taskClasses $taskSource $taskTest
if($LASTEXITCODE -ne 0){throw 'Native replay test compilation failed'}
& (Join-Path $taskJava 'java.exe') -cp $taskClasses cn.prts.arknightmoba.ReplayExportTest
if($LASTEXITCODE -ne 0){throw 'Native replay test failed'}
if((Get-FileHash -LiteralPath $taskSource -Algorithm SHA256).Hash.ToLowerInvariant() -ne $taskSourceHash){throw 'Replay source changed while testing'}
if((Get-FileHash -LiteralPath $taskTest -Algorithm SHA256).Hash.ToLowerInvariant() -ne $taskTestHash){throw 'Replay test changed while testing'}
@{passed=$true;version='1.9.7';build='ark-moba-release-197';createdAt=[DateTime]::UtcNow.ToString('o');sourceSHA256=$taskSourceHash;testSHA256=$taskTestHash;compiledClasses=$taskClasses;checks=@('bounded file size','bounded chunks','complete write','invalid input','cancel');actualAndroidDeviceTested=$false} | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $PSScriptRoot 'verification/native-replay195.json') -Encoding UTF8
