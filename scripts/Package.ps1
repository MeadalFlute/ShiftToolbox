param(
    [string]$OutputDir,
    [switch]$SkipBuild
)
$ErrorActionPreference = 'Stop'
$root = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$dll = Join-Path $root 'src\ShiftToolbox\bin\Release\Mono\ShiftToolbox.dll'
$manifest = Join-Path $root 'release\manifest.xml'
$license = Join-Path $root 'LICENSE'
if (!$SkipBuild) {
    $gameDir = $env:PROBABLY_STOLEN_FULL_DIR
    if (!$gameDir) { throw 'Pass -SkipBuild or set PROBABLY_STOLEN_FULL_DIR to build first.' }
    & (Join-Path $PSScriptRoot 'Build.ps1') -GameDir $gameDir
    if ($LASTEXITCODE -ne 0) { throw 'Build failed.' }
}
foreach ($file in @($dll, $manifest, $license)) {
    if (!(Test-Path -LiteralPath $file)) { throw "Missing packaging input: $file" }
}
[xml]$package = Get-Content -LiteralPath $manifest -Raw
$modId = $package.Mod.ID
$version = $package.Mod.ModVersion
if (!$modId -or !$version) { throw 'Manifest is missing ID/ModVersion.' }
if (!(Test-Path -LiteralPath $OutputDir)) {
    $OutputDir = Join-Path $root 'out'
    [IO.Directory]::CreateDirectory($OutputDir) | Out-Null
}
$folder = 'ShiftToolbox'
$staging = Join-Path ([IO.Path]::GetTempPath()) ("shift-toolbox-package-" + [Guid]::NewGuid().ToString('N'))
$stage = Join-Path $staging $folder
[IO.Directory]::CreateDirectory($stage) | Out-Null
try {
    Copy-Item -LiteralPath $dll -Destination (Join-Path $stage 'ShiftToolbox.dll')
    Copy-Item -LiteralPath $manifest -Destination (Join-Path $stage 'manifest.xml')
    # The licence travels with every package: AGPL-3.0 requires it beside the binaries.
    Copy-Item -LiteralPath $license -Destination (Join-Path $stage 'LICENSE')
    $zip = Join-Path $OutputDir ("ShiftToolbox-" + $version + ".zip")
    if (Test-Path -LiteralPath $zip) { Remove-Item -LiteralPath $zip -Force }
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    # includeBaseDirectory names the root after $stage's leaf, so the zip stays ShiftToolbox/...
    [IO.Compression.ZipFile]::CreateFromDirectory($stage, $zip, [IO.Compression.CompressionLevel]::Optimal, $true)
    Add-Type -AssemblyName System.IO.Compression
    $archive = [IO.Compression.ZipFile]::OpenRead($zip)
    try {
        $entries = $archive.Entries | ForEach-Object { $_.FullName }
        foreach ($required in @("$folder/manifest.xml", "$folder/ShiftToolbox.dll", "$folder/LICENSE")) {
            if ($entries -notcontains $required) { throw "Package is missing $required" }
        }
        Write-Output ("Packaged entries: " + ($entries -join ', '))
    }
    finally { $archive.Dispose() }
    $sourceHash = (Get-FileHash -LiteralPath $dll -Algorithm SHA256).Hash
    $zipHash = (Get-FileHash -LiteralPath $zip -Algorithm SHA256).Hash
    Write-Output "Packaged Shift Toolbox $version ($modId): $zip"
    Write-Output "DLL SHA256=$sourceHash"
    Write-Output "ZIP SHA256=$zipHash"
}
finally {
    if (Test-Path -LiteralPath $staging) { Remove-Item -LiteralPath $staging -Recurse -Force }
}

