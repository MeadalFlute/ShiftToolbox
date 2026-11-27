param([string]$GameDir = $env:PROBABLY_STOLEN_FULL_DIR, [string]$QuickSLDll)
$ErrorActionPreference = 'Stop'
if (!$GameDir) { throw 'Pass -GameDir or set PROBABLY_STOLEN_FULL_DIR.' }
$root = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
if ($QuickSLDll) {
    $peerHash = (Get-FileHash -LiteralPath $QuickSLDll -Algorithm SHA256).Hash
    $peerDir = Join-Path $root "out\peer-quicksl\$peerHash"
    $peerDll = Join-Path $peerDir 'ProbablyStolenTools.dll'
    [IO.Directory]::CreateDirectory($peerDir) | Out-Null
    if ([IO.Path]::GetFullPath($QuickSLDll) -ne $peerDll) { Copy-Item -LiteralPath $QuickSLDll -Destination $peerDll -Force }
    if ((Get-FileHash -LiteralPath $peerDll -Algorithm SHA256).Hash -ne $peerHash) { throw 'Peer DLL changed while freezing test input.' }
    $QuickSLDll = $peerDll
    Write-Output "Frozen QuickSL peer: $QuickSLDll; SHA256=$peerHash"
}
& (Join-Path $PSScriptRoot 'Build.ps1') -GameDir $GameDir
& dotnet run --project (Join-Path $root 'tests\Rules') -c Release
if ($LASTEXITCODE -ne 0) { throw 'Rule tests failed.' }
$dll = Join-Path $root 'src\ShiftToolbox\bin\Release\Mono\ShiftToolbox.dll'
$contractArgs = @($GameDir, $dll, (Join-Path $root 'release\manifest.xml'))
if ($QuickSLDll) { $contractArgs += $QuickSLDll }
& dotnet run --project (Join-Path $root 'tests\Contracts') -c Release -- @contractArgs
if ($LASTEXITCODE -ne 0) { throw 'Native contracts failed.' }
& dotnet build (Join-Path $root 'tests\MonoFixture') -c Release --nologo
if ($LASTEXITCODE -ne 0) { throw 'Mono fixture build failed.' }
& dotnet build (Join-Path $root 'tests\MonoHost') -c Release --nologo
if ($LASTEXITCODE -ne 0) { throw 'Mono host build failed.' }
& dotnet (Join-Path $root 'tests\MonoHost\bin\Release\net8.0\MonoHost.dll') $GameDir `
    (Join-Path $root 'tests\MonoFixture\bin\Release\netstandard2.1\MonoFixture.dll') $dll
if ($LASTEXITCODE -ne 0) { throw 'Standalone game-Mono fixture failed.' }
