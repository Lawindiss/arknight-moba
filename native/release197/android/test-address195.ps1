if ($PSVersionTable.PSEdition -ne 'Desktop' -or $PSVersionTable.PSVersion.Major -ne 5 -or $PSVersionTable.PSVersion.Minor -ne 1) { throw 'Release tooling requires native Windows PowerShell 5.1.' }
$env:PSModulePath = Join-Path $PSHOME 'Modules'
Import-Module Microsoft.PowerShell.Management,Microsoft.PowerShell.Utility -Force -ErrorAction Stop
$ErrorActionPreference='Stop'
if(Test-Path -LiteralPath (Join-Path $PSScriptRoot 'verification/native-address-tests195.json')){throw 'Test report already exists; use fresh outputs'}
if([IO.Path]::GetFullPath($PSScriptRoot) -ne '__ARK_BUILD_STAGE_WIN__\android'){throw 'Unexpected Android test workspace'}
$taskRoot=$PSScriptRoot
$taskJdk=if($env:JAVA_HOME){$env:JAVA_HOME}else{throw 'JAVA_HOME is required'}
$taskSource=Join-Path $taskRoot 'app/src/main/java/cn/prts/arknightmoba/HostAddress.java'
$taskTests=Join-Path $taskRoot 'tests/HostAddressTest.java'
if(-not(Test-Path -LiteralPath $taskTests)){$taskTests=Join-Path $taskRoot 'verification/native-address/HostAddressTest.java'}
$taskClasses=Join-Path $taskRoot ('verification/native-address/classes-'+[guid]::NewGuid().ToString('N'))
$taskSourceHash=(Get-FileHash -LiteralPath $taskSource -Algorithm SHA256).Hash.ToLowerInvariant()
if(Test-Path -LiteralPath $taskClasses){throw 'Fresh test class directory required'}
New-Item -ItemType Directory -Path $taskClasses | Out-Null
& (Join-Path $taskJdk 'bin/javac.exe') -encoding UTF-8 --release 8 -d $taskClasses $taskSource $taskTests
if($LASTEXITCODE -ne 0){throw 'HostAddress test compilation failed'}
$taskOutput=& (Join-Path $taskJdk 'bin/java.exe') -cp $taskClasses cn.prts.arknightmoba.HostAddressTest
$taskExitCode=$LASTEXITCODE
$taskReport=($taskOutput -join "`n") | ConvertFrom-Json
if((Get-FileHash -LiteralPath $taskSource -Algorithm SHA256).Hash.ToLowerInvariant() -ne $taskSourceHash){throw 'HostAddress source changed while testing; rerun against the new source'}
$taskReport | Add-Member revision '193'
$taskReport | Add-Member version '1.9.7'
$taskReport | Add-Member build 'ark-moba-release-197'
$taskReport | Add-Member createdAt ([DateTime]::UtcNow.ToString('o'))
$taskReport | Add-Member actualAndroidDeviceTested $false
$taskReport | Add-Member platform 'Android-pure-Java'
$taskReport | Add-Member sourceSHA256 $taskSourceHash
$taskReport | Add-Member testSHA256 (Get-FileHash -LiteralPath $taskTests -Algorithm SHA256).Hash.ToLowerInvariant()
$taskReport | Add-Member compiledClasses $taskClasses
$taskReport | Add-Member actualAppSource $taskSource
$taskReport | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath (Join-Path $taskRoot 'verification/native-address-tests195.json') -Encoding UTF8
[pscustomobject]@{tests=$taskReport.tests;passed=$taskReport.passed;failed=$taskReport.failed;sourceSHA256=$taskSourceHash} | ConvertTo-Json -Compress
if($taskExitCode -ne 0){exit $taskExitCode}
