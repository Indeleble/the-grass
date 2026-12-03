# SPIKE — NO PARA PRODUCCIÓN
# Pregunta: S-7c (ADR-0020) acequias con trazado libre: medidas de la gemela A1–A6 / Fecha: 2026-12-03
# One launch runs the closed list and writes resultados/2026-12-03-cpu-<name><tag>.txt with the machine state before/after.
#   pwsh -NoProfile -File "C:\GameDev\The Grass\.claude\worktrees\spike-acequias-libres\prototypes\spike-acequias-libres\scripts\medir-cpu.ps1" [-Only a,b] [-Tag x]
param([string]$Only = '', [string]$Tag = '')
$root = Split-Path -Parent $PSScriptRoot
$sim = Join-Path $root 'sim'
$res = Join-Path $root 'resultados'
dotnet build (Join-Path $sim 'Canales.csproj') -c Release -nologo -v q | Out-Null
$dll = Join-Path $sim 'bin\Release\net8.0\Canales.dll'
$runs = [ordered]@{
    'ca39'      = @('libre', '--which', 'ca39')
    'rectas'    = @('libre', '--which', 'rectas', '--opts', 'S,U,EM,EMf')
    'arcos'     = @('libre', '--which', 'arcos', '--opts', 'U,UP,EM,EMf')
    'det'       = @('libre', '--which', 'det')
    'recalculo' = @('libre', '--which', 'recalculo')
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
