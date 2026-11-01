param([string]$SdkRoot = $env:ANDROID_SDK_ROOT, [switch]$DebugBuild, [switch]$SkipAssets, [switch]$RefreshGameAssets)
if ($PSVersionTable.PSEdition -ne 'Desktop' -or $PSVersionTable.PSVersion.Major -ne 5 -or $PSVersionTable.PSVersion.Minor -ne 1) { throw 'Release tooling requires native Windows PowerShell 5.1.' }
$env:PSModulePath = Join-Path $PSHOME 'Modules'
Import-Module Microsoft.PowerShell.Management,Microsoft.PowerShell.Utility -Force -ErrorAction Stop
$ErrorActionPreference = 'Stop'
# ZipArchive Update must use the proven .NET Framework path. PS7/.NET10 corrupts existing APK CRC headers.
if ($PSVersionTable.PSEdition -ne 'Desktop' -or $PSVersionTable.PSVersion.Major -ne 5 -or $PSVersionTable.PSVersion.Minor -ne 1) { throw 'Android release builds require Windows PowerShell 5.1; do not run this script in pwsh.' }
$apkBuildScriptBytes = [IO.File]::ReadAllBytes($PSCommandPath)
if ($apkBuildScriptBytes.Length -lt 3 -or $apkBuildScriptBytes[0] -ne 239 -or $apkBuildScriptBytes[1] -ne 187 -or $apkBuildScriptBytes[2] -ne 191) { throw 'The Windows PowerShell 5.1 build script must retain its UTF-8 BOM.' }
$apkRoot = [IO.Path]::GetFullPath($PSScriptRoot)
$apkReleaseStage195=$apkRoot -eq '__ARK_BUILD_STAGE_WIN__\android'
if(-not $apkReleaseStage195){throw 'Unexpected APK release-tool workspace'}
$apkTemporary = Join-Path $apkRoot 'cache/temp'
if(Test-Path -LiteralPath $apkTemporary){throw 'Fresh Android cache/temp required; use a new stage after a failed build'}
$apkJavaRoot = if ($env:JAVA_HOME) { $env:JAVA_HOME } else { throw 'JAVA_HOME is required' }
$apkBuild = Join-Path $apkRoot $(if ($DebugBuild) { 'build\debug' } else { 'build\release' })
$apkOutputName = if ($DebugBuild) { 'Arknight-MOBA-v1.9.7-android.1-debug.apk' } else { 'Arknight-MOBA-v1.9.7-android.1.apk' }
$apkOutput = Join-Path $apkRoot ('outputs\'+$apkOutputName)
$apkBuildReport = Join-Path $apkRoot ('verification\build-'+$(if($DebugBuild){'debug'}else{'release'})+'.json')
foreach($apkFresh in @($apkBuild,$apkOutput,($apkOutput+'.idsig'),$apkBuildReport)){if(Test-Path -LiteralPath $apkFresh){throw "Fresh Android output required: $apkFresh"}}
$apkTools = Join-Path $SdkRoot 'build-tools\35.0.0'
$apkPlatform = Join-Path $SdkRoot 'platforms\android-35\android.jar'
foreach ($apkRequired in @($apkPlatform, (Join-Path $apkTools 'aapt2.exe'), (Join-Path $apkJavaRoot 'bin\javac.exe'))) {
    if (-not (Test-Path -LiteralPath $apkRequired)) { throw "Missing tool: $apkRequired" }
}
function Invoke-ApkTool([string]$Executable, [string[]]$Arguments) {
    & $Executable @Arguments
    if ($LASTEXITCODE -ne 0) { throw "Android tool failed with exit code $LASTEXITCODE" }
}
Invoke-ApkTool '__ARK_NODE_EXE__' @((Join-Path $apkRoot 'freeze-source197.cjs'),'--verify')
if($apkReleaseStage195){Invoke-ApkTool '__ARK_NODE_EXE__' @((Join-Path $apkRoot '../freeze-game197.cjs'),'--verify')}
$apkSourceFreezePath = Join-Path $apkRoot 'verification/source-freeze197.json'
$apkSourceFreezeHash = (Get-FileHash -LiteralPath $apkSourceFreezePath -Algorithm SHA256).Hash.ToLowerInvariant()
$apkGameFreezePath = Join-Path $apkRoot '../verification/game-freeze197.json'
$apkGameFreezeHash = (Get-FileHash -LiteralPath $apkGameFreezePath -Algorithm SHA256).Hash.ToLowerInvariant()
if (-not $SkipAssets -and ($RefreshGameAssets -or -not (Test-Path -LiteralPath (Join-Path $apkRoot 'app/src/main/assets/game/assets-manifest.json')))) { Invoke-ApkTool '__ARK_NODE_EXE__' @((Join-Path $apkRoot 'prepare-assets.cjs')) }
Invoke-ApkTool '__ARK_NODE_EXE__' @((Join-Path $apkRoot 'prepare-assets.cjs'),'--verify-cache')
$apkSourceFiles = @(Get-ChildItem -LiteralPath (Join-Path $apkRoot 'app\src\main\java'),(Join-Path $apkRoot 'app\src\main\res'),(Join-Path $apkRoot 'app\src\main\assets\shell') -Recurse -File) + @(Get-Item -LiteralPath (Join-Path $apkRoot 'app\src\main\AndroidManifest.xml'),(Join-Path $apkRoot 'build.ps1'),(Join-Path $apkRoot 'prepare-assets.cjs'),(Join-Path $apkRoot 'normalize-apk.py'))
$apkSnapshot = Join-Path $apkRoot 'verification/asset-snapshot.json'
$apkSnapshotHash = (Get-FileHash -LiteralPath $apkSnapshot -Algorithm SHA256).Hash.ToLowerInvariant()
$apkSourceHashes = @{}
foreach ($apkSourceFile in $apkSourceFiles) { $apkSourceHashes[$apkSourceFile.FullName.Substring($apkRoot.Length+1).Replace('\','/')] = (Get-FileHash -LiteralPath $apkSourceFile.FullName -Algorithm SHA256).Hash.ToLowerInvariant() }
# Resolve and constrain this stage's fresh output; never delete an existing tree.
$apkResolvedBuild = [IO.Path]::GetFullPath($apkBuild)
$apkExpectedBuild = [IO.Path]::GetFullPath((Join-Path $apkRoot 'build')) + [IO.Path]::DirectorySeparatorChar
if (-not $apkResolvedBuild.StartsWith($apkExpectedBuild,[StringComparison]::OrdinalIgnoreCase)) { throw 'Build path escaped project.' }
if (Test-Path -LiteralPath $apkResolvedBuild) { throw 'Build output already exists; use a fresh stage, never delete it automatically' }
New-Item -ItemType Directory -Path $apkTemporary | Out-Null
$env:TEMP = $apkTemporary
$env:TMP = $apkTemporary
New-Item -ItemType Directory -Force -Path $apkBuild, (Join-Path $apkBuild 'generated'), (Join-Path $apkBuild 'classes'), (Join-Path $apkBuild 'dex'), (Join-Path $apkRoot 'outputs') | Out-Null
$apkManifestText = Get-Content -LiteralPath (Join-Path $apkRoot 'app\src\main\AndroidManifest.xml') -Raw
if (-not $apkManifestText.Contains('android:debuggable="false"')) { throw 'Manifest must explicitly default to non-debuggable.' }
if ($DebugBuild) { $apkManifestText = $apkManifestText.Replace('android:debuggable="false"', 'android:debuggable="true"') }
$apkManifest = Join-Path $apkBuild 'AndroidManifest.xml'
[IO.File]::WriteAllText($apkManifest, $apkManifestText, [Text.UTF8Encoding]::new($false))
$apkCompiled = Join-Path $apkBuild 'resources.zip'
Invoke-ApkTool (Join-Path $apkTools 'aapt2.exe') @('compile','--dir',(Join-Path $apkRoot 'app\src\main\res'),'-o',$apkCompiled)
$apkUnsigned = Join-Path $apkBuild 'unsigned.apk'
Invoke-ApkTool (Join-Path $apkTools 'aapt2.exe') @('link','-o',$apkUnsigned,'-I',$apkPlatform,'--manifest',$apkManifest,'--java',(Join-Path $apkBuild 'generated'),'-A',(Join-Path $apkRoot 'app\src\main\assets'),'-R',$apkCompiled,'--min-sdk-version','26','--target-sdk-version','35','--version-code','1970100','--version-name','1.9.7','--auto-add-overlay')
$apkSources = @(Get-ChildItem -LiteralPath (Join-Path $apkRoot 'app\src\main\java'),(Join-Path $apkBuild 'generated') -Filter '*.java' -Recurse | ForEach-Object { $_.FullName })
Invoke-ApkTool (Join-Path $apkJavaRoot 'bin\javac.exe') (@('-encoding','UTF-8','-source','8','-target','8','-classpath',$apkPlatform,'-d',(Join-Path $apkBuild 'classes')) + $apkSources)
$apkClasses = Join-Path $apkBuild 'classes.jar'
Invoke-ApkTool (Join-Path $apkJavaRoot 'bin\jar.exe') @('cf',$apkClasses,'-C',(Join-Path $apkBuild 'classes'),'.')
Invoke-ApkTool (Join-Path $apkJavaRoot 'bin\java.exe') @('-cp',(Join-Path $apkTools 'lib\d8.jar'),'com.android.tools.r8.D8','--lib',$apkPlatform,'--min-api','26','--output',(Join-Path $apkBuild 'dex'),$apkClasses)
Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem
$apkZip = [IO.Compression.ZipFile]::Open($apkUnsigned,[IO.Compression.ZipArchiveMode]::Update)
try { foreach ($apkDex in (Get-ChildItem -LiteralPath (Join-Path $apkBuild 'dex') -Filter '*.dex')) { [IO.Compression.ZipFileExtensions]::CreateEntryFromFile($apkZip,$apkDex.FullName,$apkDex.Name,[IO.Compression.CompressionLevel]::Optimal) | Out-Null } } finally { $apkZip.Dispose() }
# Canonicalize raw Windows ZIP paths before zipalign/signing. Python ZIP_STORED
# is required here: .NET Framework NoCompression can still emit DEFLATE method 8.
$apkNormalized = Join-Path $apkBuild 'normalized.apk'
$apkPython = if ($env:ARK_PYTHON) { $env:ARK_PYTHON } else { 'python' }

Invoke-ApkTool $apkPython @((Join-Path $apkRoot 'normalize-apk.py'),$apkUnsigned,$apkNormalized)
$apkAligned = Join-Path $apkBuild 'aligned.apk'
Invoke-ApkTool (Join-Path $apkTools 'zipalign.exe') @('-p','4',$apkNormalized,$apkAligned)
# Keep the stable signing identity outside the repository and release archive.
$apkKeys = if ($env:ARK_SIGNING_DIR) { $env:ARK_SIGNING_DIR } else { Join-Path $env:USERPROFILE '.android\ark-moba-signing' }
$apkKeyFile = Join-Path $apkKeys 'release.jks'
$apkSecretFile = Join-Path $apkKeys 'signing.json'
if (-not (Test-Path -LiteralPath $apkKeyFile) -or -not (Test-Path -LiteralPath $apkSecretFile)) { throw 'Existing release signing identity is required; restore its matching release.jks and signing.json. Do not generate a replacement key.' }
$apkSecrets = Get-Content -LiteralPath $apkSecretFile -Raw | ConvertFrom-Json
$env:ARK_APK_STOREPASS = $apkSecrets.password
try {
    Invoke-ApkTool (Join-Path $apkJavaRoot 'bin\java.exe') @('-jar',(Join-Path $apkTools 'lib\apksigner.jar'),'sign','--ks',$apkKeyFile,'--ks-key-alias',$apkSecrets.alias,'--ks-pass','env:ARK_APK_STOREPASS','--key-pass','env:ARK_APK_STOREPASS','--out',$apkOutput,$apkAligned)
    Invoke-ApkTool (Join-Path $apkJavaRoot 'bin\java.exe') @('-jar',(Join-Path $apkTools 'lib\apksigner.jar'),'verify','--verbose','--print-certs',$apkOutput)
    Invoke-ApkTool (Join-Path $apkTools 'zipalign.exe') @('-c','4',$apkOutput)
    $apkSize = (Get-Item -LiteralPath $apkOutput).Length
    $apkHash = (Get-FileHash -LiteralPath $apkOutput -Algorithm SHA256).Hash.ToLowerInvariant()
    foreach ($apkSourceFile in $apkSourceFiles) {
        $apkRelative = $apkSourceFile.FullName.Substring($apkRoot.Length+1).Replace('\','/')
        if ((Get-FileHash -LiteralPath $apkSourceFile.FullName -Algorithm SHA256).Hash.ToLowerInvariant() -ne $apkSourceHashes[$apkRelative]) { throw "Source changed while building: $apkRelative; rebuild before delivery." }
    }
    if ((Get-FileHash -LiteralPath $apkSnapshot -Algorithm SHA256).Hash.ToLowerInvariant() -ne $apkSnapshotHash) { throw 'Verified game snapshot changed while building; rebuild before delivery.' }
    Invoke-ApkTool '__ARK_NODE_EXE__' @((Join-Path $apkRoot 'freeze-source197.cjs'),'--verify')
    if($apkReleaseStage195){Invoke-ApkTool '__ARK_NODE_EXE__' @((Join-Path $apkRoot '../freeze-game197.cjs'),'--verify')}
    if ((Get-FileHash -LiteralPath $apkSourceFreezePath -Algorithm SHA256).Hash.ToLowerInvariant() -ne $apkSourceFreezeHash) { throw 'Frozen source report changed while building.' }
    if ((Get-FileHash -LiteralPath $apkGameFreezePath -Algorithm SHA256).Hash.ToLowerInvariant() -ne $apkGameFreezeHash) { throw 'Frozen v195 game report changed while building.' }
    New-Item -ItemType Directory -Force -Path (Join-Path $apkRoot 'verification') | Out-Null
    @{ buildHost='Windows PowerShell 5.1'; buildHostVersion=$PSVersionTable.PSVersion.ToString(); buildCLRVersion=[Environment]::Version.ToString(); buildScriptSHA256=(Get-FileHash -LiteralPath (Join-Path $apkRoot 'build.ps1') -Algorithm SHA256).Hash.ToLowerInvariant(); buildScriptUTF8BOM=$true; version='1.9.7'; build='ark-moba-release-197'; versionCode=1970100; companionVersion='1.9.7'; created=[DateTime]::UtcNow.ToString('o'); debug=[bool]$DebugBuild; apk=$apkOutput; bytes=$apkSize; sha256=$apkHash; assetSnapshotSHA256=$apkSnapshotHash; sourceFreezeSHA256=$apkSourceFreezeHash; gameFreezeSHA256=$apkGameFreezeHash; sources=$apkSourceHashes; signatureVerified=$true; alignmentVerified=$true; actualAndroidDeviceTested=$false } | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath (Join-Path $apkRoot ('verification\build-'+$(if($DebugBuild){'debug'}else{'release'})+'.json')) -Encoding utf8
    Write-Output "APK ready: $apkOutput"
    Write-Output "Bytes: $apkSize; SHA256: $apkHash"
} finally { Remove-Item Env:ARK_APK_STOREPASS -ErrorAction SilentlyContinue }
