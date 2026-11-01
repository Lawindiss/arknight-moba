if ($PSVersionTable.PSEdition -ne 'Desktop' -or $PSVersionTable.PSVersion.Major -ne 5 -or $PSVersionTable.PSVersion.Minor -ne 1) { throw 'Release tooling requires native Windows PowerShell 5.1.' }
$env:PSModulePath = Join-Path $PSHOME 'Modules'
Import-Module Microsoft.PowerShell.Management,Microsoft.PowerShell.Utility -Force -ErrorAction Stop
$ErrorActionPreference='Stop'
if([IO.Path]::GetFullPath($PSScriptRoot) -ne '__ARK_BUILD_STAGE_WIN__\android'){throw 'Unexpected Android test workspace'}
$taskReportPath=Join-Path $PSScriptRoot 'verification/native-renderer195.json'
if(Test-Path -LiteralPath $taskReportPath){throw 'Test report already exists; use fresh outputs'}
$taskClasses=Join-Path $PSScriptRoot 'verification/renderer-native195/classes'
if(Test-Path -LiteralPath $taskClasses){throw 'Fresh test class directory required'}
New-Item -ItemType Directory -Path $taskClasses | Out-Null
$taskJdk=if($env:JAVA_HOME){$env:JAVA_HOME}else{throw 'JAVA_HOME is required'}
$taskSource=Join-Path $PSScriptRoot 'app/src/main/java/cn/prts/arknightmoba/RendererDiagnostics.java'
$taskTest=Join-Path $PSScriptRoot 'tests/RendererDiagnosticsTest.java'
$taskSourceHash=(Get-FileHash -LiteralPath $taskSource -Algorithm SHA256).Hash.ToLowerInvariant()
$taskTestHash=(Get-FileHash -LiteralPath $taskTest -Algorithm SHA256).Hash.ToLowerInvariant()
& (Join-Path $taskJdk 'bin/javac.exe') --release 8 -encoding UTF8 -d $taskClasses $taskSource $taskTest
if($LASTEXITCODE -ne 0){throw 'Native renderer test compilation failed'}
$taskOutput=& (Join-Path $taskJdk 'bin/java.exe') -cp $taskClasses cn.prts.arknightmoba.RendererDiagnosticsTest
if($LASTEXITCODE -ne 0){throw 'Native renderer diagnostic test failed'}
if((Get-FileHash -LiteralPath $taskSource -Algorithm SHA256).Hash.ToLowerInvariant() -ne $taskSourceHash){throw 'Renderer diagnostic source changed while testing'}
if((Get-FileHash -LiteralPath $taskTest -Algorithm SHA256).Hash.ToLowerInvariant() -ne $taskTestHash){throw 'Renderer diagnostic tests changed while testing'}
$taskResult=($taskOutput -join "`n") | ConvertFrom-Json
if(-not $taskResult.passed -or $taskResult.failed -ne 0){throw 'Incomplete native renderer checks'}
$taskResult | Add-Member -NotePropertyName version -NotePropertyValue '1.9.7'
$taskResult | Add-Member -NotePropertyName build -NotePropertyValue 'ark-moba-release-197'
$taskResult | Add-Member -NotePropertyName createdAt -NotePropertyValue ([DateTime]::UtcNow.ToString('o'))
if($taskResult.actualAndroidDeviceTested -ne $false){throw 'Native Java tests must not claim Android device validation'}
$taskResult | Add-Member -NotePropertyName sourceSHA256 -NotePropertyValue $taskSourceHash
$taskResult | Add-Member -NotePropertyName testSHA256 -NotePropertyValue $taskTestHash
$taskResult | Add-Member -NotePropertyName compiledClasses -NotePropertyValue $taskClasses
$taskResult | ConvertTo-Json -Depth 6 | Set-Content -LiteralPath $taskReportPath -Encoding UTF8
$taskResult | ConvertTo-Json -Compress
