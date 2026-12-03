# SPIKE — NO PARA PRODUCCIÓN
# Pregunta: S-7d (ADR-0020 D3): gemela con activación por celda (G3, G4) / Fecha: 2026-12-03
# One launch runs the closed list and writes resultados/2026-12-03-cpu-<name><tag>.txt with the machine state before/after.
#   pwsh -NoProfile -File "C:\GameDev\The Grass\.claude\worktrees\spike-nucleo-canales\prototypes\spike-nucleo-canales\scripts\medir-cpu.ps1" [-Only a,b] [-Tag x]
param([string]$Only = '', [string]$Tag = '')
$root = Split-Path -Parent $PSScriptRoot
$sim = Join-Path $root 'sim'
$res = Join-Path $root 'resultados'
dotnet build (Join-Path $sim 'Canales.csproj') -c Release -nologo -v q | Out-Null
$dll = Join-Path $sim 'bin\Release\net8.0\Canales.dll'
$runs = [ordered]@{
    'detcoste' = @('detcoste')
    'coste'    = @('coste')
}
$sel = if ($Only) { $Only.Split(',') } else { $runs.Keys }
foreach ($name in $sel) {
    $out = Join-Path $res "2026-12-03-cpu-$name$Tag.txt"
    Write-Host "== $name"
    $before = & pwsh -NoProfile -File (Join-Path $PSScriptRoot 'estado-maquina.ps1')
    $a = $runs[$name] + @('--out', $out)
    & dotnet $dll @a | Out-Null
    Add-Content -Path $out -Value "$before (before)"
    Add-Content -Path $out -Value "$(& pwsh -NoProfile -File (Join-Path $PSScriptRoot 'estado-maquina.ps1')) (after)"
}
