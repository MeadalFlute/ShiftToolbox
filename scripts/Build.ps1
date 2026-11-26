param([string]$GameDir = $env:PROBABLY_STOLEN_FULL_DIR)
$ErrorActionPreference = 'Stop'
if (!$GameDir) { throw 'Pass -GameDir or set PROBABLY_STOLEN_FULL_DIR.' }
& dotnet build (Join-Path $PSScriptRoot '..\src\ShiftToolbox\ShiftToolbox.csproj') -c Release "-p:GameDir=$GameDir" --nologo
if ($LASTEXITCODE -ne 0) { throw 'Build failed.' }
