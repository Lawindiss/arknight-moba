[CmdletBinding()]
param(
    [Parameter(Mandatory)]
    [string] $PlayerDirectory,

    [string] $OutputDirectory = (Join-Path $PSScriptRoot 'dist')
)

$ErrorActionPreference = 'Stop'
$player = (Resolve-Path -LiteralPath $PlayerDirectory).ProviderPath
if (-not (Test-Path -LiteralPath (Join-Path $player 'AshLAN.exe') -PathType Leaf) -or
    -not (Test-Path -LiteralPath (Join-Path $player 'UnityPlayer.dll') -PathType Leaf) -or
    -not (Test-Path -LiteralPath (Join-Path $player 'AshLAN_Data') -PathType Container)) {
    throw 'PlayerDirectory must contain a complete AshLAN Windows Unity build.'
}

$output = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($OutputDirectory)
$playerPrefix = $player.TrimEnd('\', '/') + [IO.Path]::DirectorySeparatorChar
$outputPrefix = $output.TrimEnd('\', '/') + [IO.Path]::DirectorySeparatorChar
if ($outputPrefix.StartsWith($playerPrefix, [StringComparison]::OrdinalIgnoreCase)) {
    throw 'OutputDirectory must be outside PlayerDirectory.'
}

Add-Type -AssemblyName System.IO.Compression.FileSystem
$null = [IO.Directory]::CreateDirectory($output)
$package = Join-Path $output 'ashlan-windows-x64.zip'
if (Test-Path -LiteralPath $package) {
    throw "An archive already exists at $package. Choose a different output directory."
}

$temporary = Join-Path $output ('.ashlan-' + [Guid]::NewGuid().ToString('N') + '.tmp')
try {
    [IO.Compression.ZipFile]::CreateFromDirectory($player, $temporary, [IO.Compression.CompressionLevel]::Optimal, $false)
    if ((Get-Item -LiteralPath $temporary).Length -ge 2GB) {
        throw 'The archive exceeds the GitHub Release attachment size limit (less than 2 GiB).'
    }
    [IO.File]::Move($temporary, $package)
    Get-FileHash -LiteralPath $package -Algorithm SHA256
}
finally {
    if (Test-Path -LiteralPath $temporary) {
        Remove-Item -LiteralPath $temporary
    }
}
