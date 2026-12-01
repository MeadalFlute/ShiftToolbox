param([string]$GameDir = $env:PROBABLY_STOLEN_FULL_DIR)
$ErrorActionPreference = 'Stop'
if (!$GameDir) { throw 'Pass -GameDir.' }
$root = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$GameDir = (Resolve-Path -LiteralPath $GameDir).Path
if (Get-Process | Where-Object { $_.Path -eq (Join-Path $GameDir 'Probably Stolen.exe') }) { throw 'Close the game before deployment.' }
$source = Join-Path $root 'src\ShiftToolbox\bin\Release\Mono\ShiftToolbox.dll'
$manifest = Join-Path $root 'release\manifest.xml'
[xml]$packageManifest = Get-Content -LiteralPath $manifest -Raw
& dotnet build (Join-Path $root 'tests\Contracts') -c Release --nologo
if ($LASTEXITCODE -ne 0) { throw 'Contract build failed; nothing deployed.' }
& dotnet (Join-Path $root 'tests\Contracts\bin\Release\net8.0\Contracts.dll') $GameDir $source $manifest
if ($LASTEXITCODE -ne 0) { throw 'Contract/permission scan failed; nothing deployed.' }
$target = Join-Path $GameDir 'Mods\ShiftToolbox'
$backup = Join-Path $root ('out\deploy-' + (Get-Date -Format 'yyyyMMdd-HHmmss'))
[IO.Directory]::CreateDirectory($backup) | Out-Null
if (Test-Path -LiteralPath $target) { Copy-Item -LiteralPath $target -Destination (Join-Path $backup 'previous') -Recurse }
$settingsRoot = Join-Path ([Environment]::GetFolderPath('UserProfile')) 'AppData\LocalLow\Questing Goose Studio\Probably Stolen'
$before = @(Get-ChildItem -LiteralPath $settingsRoot -File -Recurse | ForEach-Object { [pscustomobject]@{ Path=$_.FullName; Hash=(Get-FileHash -LiteralPath $_.FullName).Hash } })
$legacySettings = Join-Path $settingsRoot 'ShiftToolbox.settings.xml'
$scopedSettings = Join-Path $settingsRoot 'ModData\shift_toolbox\ShiftToolbox.settings.xml'
$migratedSettings = $false
if ((Test-Path -LiteralPath $legacySettings) -and !(Test-Path -LiteralPath $scopedSettings)) {
    [xml]$existingSettings = Get-Content -LiteralPath $legacySettings -Raw
    if ($existingSettings.DocumentElement.Name -ne 'ShiftToolbox') { throw 'Invalid legacy toolbox settings; nothing migrated.' }
    Copy-Item -LiteralPath $legacySettings -Destination (Join-Path $backup 'ShiftToolbox.settings.xml')
    [IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($scopedSettings)) | Out-Null
    Copy-Item -LiteralPath $legacySettings -Destination $scopedSettings
    if ((Get-FileHash -LiteralPath $legacySettings).Hash -ne (Get-FileHash -LiteralPath $scopedSettings).Hash) { throw 'Toolbox settings migration hash mismatch.' }
    $migratedSettings = $true
}
[IO.Directory]::CreateDirectory($target) | Out-Null
Copy-Item -LiteralPath $source -Destination (Join-Path $target 'ShiftToolbox.dll') -Force
Copy-Item -LiteralPath $manifest -Destination (Join-Path $target 'manifest.xml') -Force
foreach ($entry in $before) { if ((Get-FileHash -LiteralPath $entry.Path).Hash -ne $entry.Hash) { throw "Player file changed: $($entry.Path)" } }
$hash = (Get-FileHash -LiteralPath $source).Hash
if ($hash -ne (Get-FileHash -LiteralPath (Join-Path $target 'ShiftToolbox.dll')).Hash) { throw 'Deployment hash mismatch.' }
[pscustomobject]@{ ModId=$packageManifest.Mod.ID; Version=$packageManifest.Mod.ModVersion; Source=$source; Target=$target; SHA256=$hash; PlayerFilesVerified=$before.Count; LegacySettingsCopied=$migratedSettings; SettingsPath=$scopedSettings; InGameValidated=$false } |
    ConvertTo-Json | Set-Content -LiteralPath (Join-Path $backup 'deployment.json') -Encoding utf8
Write-Output "Deployed Shift Toolbox: $target; SHA256=$hash; receipt=$backup\deployment.json"
