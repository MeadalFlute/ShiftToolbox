param([string]$GameDir = $env:PROBABLY_STOLEN_FULL_DIR, [string]$QuickSLDll, [string]$WorkshopRoot = $env:SHIFT_BLEND_WORKSHOP)
$ErrorActionPreference = 'Stop'
if (!$GameDir) { throw 'Pass -GameDir or set PROBABLY_STOLEN_FULL_DIR.' }
$GameDir = (Resolve-Path -LiteralPath $GameDir).Path
$workshopInput = $null
if ($WorkshopRoot) {
    if (!(Test-Path -LiteralPath $WorkshopRoot -PathType Container)) { throw "Invalid -WorkshopRoot: $WorkshopRoot" }
    $workshopInput = (Resolve-Path -LiteralPath $WorkshopRoot).Path
} else {
    $steamApps = Split-Path -Parent (Split-Path -Parent $GameDir)
    $detected = Join-Path $steamApps 'workshop\content\4348910'
    if (Test-Path -LiteralPath $detected -PathType Container) { $workshopInput = $detected }
}
$required = @('3830844233/MachineStatusBadges.dll', '3830874694/PawnshopBillboards.Mod.dll',
    '3829957165/Pen_mod_QoL_Tweaks.dll', '3834350667/WaterTankVisualizer.dll', '3832077837/VanillaChemExt.dll')
if ($workshopInput) {
    $missing = @($required | Where-Object { !(Test-Path -LiteralPath (Join-Path $workshopInput $_) -PathType Leaf) })
    if ($missing.Count) {
        $problem = "Workshop patch metadata: missing $($missing -join ', ') under $workshopInput"
        if ($WorkshopRoot) { throw $problem }
        Write-Output "SKIP $problem"
        $workshopInput = $null
    }
}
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
& dotnet build (Join-Path $root 'tests\Rules') -c Release --nologo
if ($LASTEXITCODE -ne 0) { throw 'Rule tests build failed.' }
& dotnet (Join-Path $root 'tests\Rules\bin\Release\net8.0\Rules.dll')
if ($LASTEXITCODE -ne 0) { throw 'Rule tests failed.' }
$dll = Join-Path $root 'src\ShiftToolbox\bin\Release\Mono\ShiftToolbox.dll'
$contractArgs = @($GameDir, $dll, (Join-Path $root 'release\manifest.xml'))
if ($QuickSLDll) { $contractArgs += $QuickSLDll }
& dotnet build (Join-Path $root 'tests\Contracts') -c Release --nologo
if ($LASTEXITCODE -ne 0) { throw 'Contract tests build failed.' }
& dotnet (Join-Path $root 'tests\Contracts\bin\Release\net8.0\Contracts.dll') @contractArgs
if ($LASTEXITCODE -ne 0) { throw 'Native contracts failed.' }
& dotnet build (Join-Path $root 'tests\MonoFixture') -c Release --nologo
if ($LASTEXITCODE -ne 0) { throw 'Mono fixture build failed.' }
& dotnet build (Join-Path $root 'tests\MonoHost') -c Release --nologo
if ($LASTEXITCODE -ne 0) { throw 'Mono host build failed.' }
$priorWorkshopRoot = $env:SHIFT_BLEND_WORKSHOP
try {
    $env:SHIFT_BLEND_WORKSHOP = $workshopInput
    & dotnet (Join-Path $root 'tests\MonoHost\bin\Release\net8.0\MonoHost.dll') $GameDir `
        (Join-Path $root 'tests\MonoFixture\bin\Release\netstandard2.1\MonoFixture.dll') $dll
    if ($LASTEXITCODE -ne 0) { throw 'Standalone game-Mono fixture failed.' }
} finally { $env:SHIFT_BLEND_WORKSHOP = $priorWorkshopRoot }
