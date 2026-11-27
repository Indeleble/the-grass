# SPIKE — NO PARA PRODUCCIÓN / Pregunta: ¿cabe G con el render del juego, con lectura asíncrona, a 10x? / Fecha: 2026-11-27
# Runs the S4 measurements (Godot with window, real driver). Each run writes resultados/<name>.txt.
# Usage: powershell -NoProfile -File "<worktree>\prototypes\spike-agua-render-paso-local\scripts\run-render.ps1" [-Only name1,name2]
param([string]$Only = '')
$ErrorActionPreference = 'Continue' # Godot prints RID-leak warnings on stderr at exit
$root = Split-Path -Parent $PSScriptRoot
$godot = 'C:\GameDev\Godot_4.7\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64_console.exe'
$proj = Join-Path $root 'godot'
$res = Join-Path $root 'resultados'
$runs = [ordered]@{
    'R-solo-render-60'        = 'sim=off fps=60 warm=240 steps=600'
    'R-solo-render-libre'     = 'sim=off fps=0 warm=240 steps=1200'
    'R-estiaje-60'            = 'flow=estiaje fps=60'
    'R-primavera-60'          = 'flow=primavera fps=60'
    'R-pico-60-a'             = 'flow=pico fps=60 capture=res://../resultados/R-pico-60.png'
    'R-pico-60-b'             = 'flow=pico fps=60'
    'R-pico-local'            = 'flow=pico rd=local'
    'R-pico-libre'            = 'flow=pico fps=0'
    'R-pico-60-pesado'        = 'flow=pico fps=60 view-f=1'
    'R-solo-render-60-pesado' = 'sim=off fps=60 view-f=1 warm=240 steps=600'
    'R-pico-60-c'             = 'flow=pico fps=60'
    'R-pico-60-d'             = 'flow=pico fps=60'
    'R-pico-60-e'             = 'flow=pico fps=60'
    'R-primavera-60-b'        = 'flow=primavera fps=60'
    'R-pico-60-gclow'         = 'flow=pico fps=60 gc=low'
    'R-solo-render-60-gclow'  = 'sim=off fps=60 warm=240 steps=600 gc=low'
    'R-pico-60-lag1'          = 'flow=pico fps=60 lag=1'
    'R-pico-60-lag2'          = 'flow=pico fps=60 lag=2'
}
$sel = if ($Only) { $Only.Split(',') } else { $runs.Keys }
foreach ($name in $sel) {
    $out = Join-Path $res "$name.txt"
    $argList = @('--path', $proj, '--', 'bench=render', "out=$out") + $runs[$name].Split(' ')
    Write-Host "== $name : $($runs[$name])"
    & $godot @argList 2>&1 | Out-Null
    Get-Content $out | Select-Object -Last 12
}
