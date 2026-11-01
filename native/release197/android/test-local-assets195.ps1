if ($PSVersionTable.PSEdition -ne 'Desktop' -or $PSVersionTable.PSVersion.Major -ne 5 -or $PSVersionTable.PSVersion.Minor -ne 1) { throw 'Release tooling requires native Windows PowerShell 5.1.' }
$env:PSModulePath = Join-Path $PSHOME 'Modules'
Import-Module Microsoft.PowerShell.Management,Microsoft.PowerShell.Utility -Force -ErrorAction Stop
$ErrorActionPreference='Stop'
if(Test-Path -LiteralPath (Join-Path $PSScriptRoot 'verification/local-assets195.json')){throw 'Test report already exists; use fresh outputs'}
if([IO.Path]::GetFullPath($PSScriptRoot) -ne '__ARK_BUILD_STAGE_WIN__\android'){throw 'Unexpected Android test workspace'}
$taskAndroid=$PSScriptRoot
$taskJava=(Join-Path $env:JAVA_HOME 'bin')
$taskSource=Join-Path $taskAndroid 'app/src/main/java/cn/prts/arknightmoba/LocalAssetStore.java'
$taskTest=Join-Path $taskAndroid 'tests/LocalAssetStoreTest.java'
$taskSourceHash=(Get-FileHash -LiteralPath $taskSource -Algorithm SHA256).Hash.ToLowerInvariant()
$taskTestHash=(Get-FileHash -LiteralPath $taskTest -Algorithm SHA256).Hash.ToLowerInvariant()
$taskReport=Get-Content -LiteralPath (Join-Path $taskAndroid 'verification/build-release.json') -Raw -Encoding UTF8 | ConvertFrom-Json
$taskSnapshot=Get-Content -LiteralPath (Join-Path $taskAndroid 'verification/asset-snapshot.json') -Raw -Encoding UTF8 | ConvertFrom-Json
if($taskReport.version -ne '1.9.7' -or -not $taskReport.signatureVerified){throw 'Unverified APK build'}
if((Get-FileHash -LiteralPath $taskReport.apk).Hash.ToLowerInvariant() -ne $taskReport.sha256){throw 'APK changed'}
$taskClasses=Join-Path $taskAndroid 'verification/local-assets195/classes'
if(Test-Path -LiteralPath $taskClasses){throw 'Fresh test class directory required'}
New-Item -ItemType Directory -Path $taskClasses | Out-Null
& (Join-Path $taskJava 'javac.exe') --release 8 -encoding UTF8 -d $taskClasses $taskSource $taskTest
if($LASTEXITCODE -ne 0){throw 'Fallback asset reader test did not compile'}
$taskOutput=& (Join-Path $taskJava 'java.exe') -cp $taskClasses cn.prts.arknightmoba.LocalAssetStoreTest $taskReport.apk $taskSnapshot.assets
if($LASTEXITCODE -ne 0){throw 'Fallback asset reader test failed'}
$taskResult=$taskOutput | ConvertFrom-Json
if($taskResult.failed -ne 0 -or $taskResult.passed -ne $taskResult.tests){throw 'Incomplete fallback checks'}
if((Get-FileHash -LiteralPath $taskSource -Algorithm SHA256).Hash.ToLowerInvariant() -ne $taskSourceHash){throw 'Local asset source changed while testing'}
if((Get-FileHash -LiteralPath $taskTest -Algorithm SHA256).Hash.ToLowerInvariant() -ne $taskTestHash){throw 'Local asset test changed while testing'}
$taskResult | Add-Member -NotePropertyName version -NotePropertyValue $taskReport.version
$taskResult | Add-Member -NotePropertyName build -NotePropertyValue 'ark-moba-release-197'
$taskResult | Add-Member -NotePropertyName createdAt -NotePropertyValue ([DateTime]::UtcNow.ToString('o'))
$taskResult | Add-Member -NotePropertyName actualAndroidDeviceTested -NotePropertyValue $false
$taskResult | Add-Member -NotePropertyName sourceSHA256 -NotePropertyValue $taskSourceHash
$taskResult | Add-Member -NotePropertyName testSHA256 -NotePropertyValue $taskTestHash
$taskResult | Add-Member -NotePropertyName sha256 -NotePropertyValue $taskReport.sha256
$taskResult | ConvertTo-Json -Depth 10 | Set-Content -LiteralPath (Join-Path $taskAndroid 'verification/local-assets195.json') -Encoding UTF8
$taskResult | ConvertTo-Json -Compress -Depth 5
