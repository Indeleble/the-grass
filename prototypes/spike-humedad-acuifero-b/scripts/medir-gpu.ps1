# SPIKE — NO PARA PRODUCCIÓN
# Pregunta: SP-7b N3, N4, T3 (dispositivo local) y C1–C7 (dispositivo principal con render y G, calendario A1/A2) / Fecha: 2026-12-01
# One launch runs the whole list (closed list of the ficha) and writes resultados/<name>.txt with the machine state before/after.
#   pwsh -NoProfile -File "C:\GameDev\The Grass\.claude\worktrees\spike-humedad-b\prototypes\spike-humedad-acuifero-b\scripts\medir-gpu.ps1" [-Only a,b]
param([string]$Only = '')
$ErrorActionPreference = 'Continue' # Godot prints RID-leak warnings on stderr at exit
$root = Split-Path -Parent $PSScriptRoot
$godot = 'C:\GameDev\Godot_4.7\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64_console.exe'
$proj = Join-Path $root 'godot'
$res = Join-Path $root 'resultados'
dotnet build (Join-Path $proj 'SpikeGodot.csproj') -nologo -v q | Out-Null
& $godot --headless --path $proj --import 2>&1 | Out-Null
$r = 'bench=render flow=estiaje fps=60 warm=240 frame-ms=10'
$runs = [ordered]@{
    'L-local'      = 'bench=humedad size=2000 reps=3'
    'R0-base-1'    = "$r hum=off dias-juego=3"
    'R1-a1-1'      = "$r hum=a1 dias-juego=3"
    'R2-a2-1'      = "$r hum=a2 dias-juego=3"
    'R0-base-2'    = "$r hum=off dias-juego=3"
    'R1-a1-2'      = "$r hum=a1 dias-juego=3"
    'R2-a2-2'      = "$r hum=a2 dias-juego=3"
    'R3-a1-25x'    = "$r hum=a1 dias-juego=3 pps=60"
    # added after the smoke run (2026-12-01): with R = 3 G itself stalls at 50x (its summary takes > 1.5 frames); lag=8 isolates the moisture
    'R5-base-lag8' = "$r hum=off dias-juego=3 lag=8"
    'R6-a1-lag8'   = "$r hum=a1 dias-juego=3 lag=8"
    'R7-a2-lag8'   = "$r hum=a2 dias-juego=3 lag=8"
    'R4-a1-anio'   = "$r hum=a1 dias-juego=60 lag=8"
}
$sel = if ($Only) { $Only.Split(',') } else { $runs.Keys }
foreach ($name in $sel) {
    $out = Join-Path $res "2026-12-01-$name.txt"
    $argList = @('--path', $proj, '--rendering-driver', 'vulkan', '--', "out=$out") + $runs[$name].Split(' ')
    Write-Host "== $name : $($runs[$name])"
    $before = & pwsh -NoProfile -File (Join-Path $PSScriptRoot 'estado-maquina.ps1')
    & $godot @argList 2>&1 | Out-Null
    Add-Content -Path $out -Value "$before (before)"
    Add-Content -Path $out -Value "$(& pwsh -NoProfile -File (Join-Path $PSScriptRoot 'estado-maquina.ps1')) (after)"
}
