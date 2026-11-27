param([string]$OutputDir)
$ErrorActionPreference = 'Stop'
$root = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
if (!$OutputDir) { $OutputDir = Join-Path $root 'assets\window-pin' }
[IO.Directory]::CreateDirectory($OutputDir) | Out-Null
Add-Type -AssemblyName System.Drawing
$source = [IO.File]::ReadAllText((Join-Path $root 'src\ShiftToolbox\PinButtonArt.cs'))
$rows = @([regex]::Matches($source, '"([.#LSPoF]{16})"') | ForEach-Object { $_.Groups[1].Value })
if ($rows.Count -ne 16) { throw 'Expected a 16x16 pin bitmap.' }
$palette = @{ '.' = '00000000'; '#' = 'FF1C1B19'; 'L' = 'FFF0EEE6'; 'S' = 'FF5C5A55';
    'P' = 'FF201F1D'; 'o' = 'FFF5F3E9'; 'F' = 'FFB9B7AE' }
foreach ($pinned in @($false, $true)) {
    foreach ($state in 0..2) {
        $colors = $palette.Clone()
        if ($pinned) { $colors['P'] = 'FF7A451A'; $colors['o'] = 'FFE4A550' }
        if ($state -eq 1) { $colors['F'] = 'FFE0DED5' }
        if ($state -eq 2) { $colors['L'] = $palette['S']; $colors['S'] = $palette['L'] }
        $bitmap = New-Object System.Drawing.Bitmap 16, 16
        try {
            for ($y = 0; $y -lt 16; $y++) {
                for ($x = 0; $x -lt 16; $x++) {
                    $argb = [Convert]::ToInt32($colors[[string]$rows[$y][$x]], 16)
                    $bitmap.SetPixel($x, $y, [Drawing.Color]::FromArgb($argb))
                }
            }
            $name = 'pin-' + @('off', 'on')[[int]$pinned] + '-' + @('normal', 'hover', 'pressed')[$state] + '.png'
            $bitmap.Save((Join-Path $OutputDir $name), [Drawing.Imaging.ImageFormat]::Png)
        }
        finally { $bitmap.Dispose() }
    }
}
Write-Output "Exported six 16x16 pin states to $OutputDir"
