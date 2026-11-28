# SPIKE — NO PARA PRODUCCIÓN / Pregunta: tormenta repartida con G, G en el pico ≤ 3 ms, edificios como obstáculos / Fecha: 2026-11-27
# spike-agua-cfl-local-acequias (2026-11-28): appends the machine state (other sessions) before and after each run.
# Runs the Godot measurements (window, real driver). Each run writes resultados/<name>.txt and, while it runs, the nvidia-smi log
# resultados/<name>.gpu.csv (every 500 ms: temperature, clocks, power, throttle reasons); the median temperature and clock are appended.
# Usage: powershell -NoProfile -File "<worktree>\prototypes\spike-agua-optimizacion-tormenta\scripts\run-render.ps1" -Only name1,name2 [-Extra 'k=v k=v'] [-Suffix -a]
param([string]$Only = '', [string]$Extra = '', [string]$Suffix = '', [switch]$NoSmi)
$ErrorActionPreference = 'Continue' # Godot prints RID-leak warnings on stderr at exit
$root = Split-Path -Parent $PSScriptRoot
$godot = 'C:\GameDev\Godot_4.7\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64_console.exe'
$proj = Join-Path $root 'godot'
$res = Join-Path $root 'resultados'
$storm = 'flow=estiaje fps=60 warm=30'
$runs = [ordered]@{
    # P1 (S9): 20 mm over 0 (one step), 1, 3 and 6 h; runoff 100/25/5 %
    'T-100-0h' = "$storm storm-h=0 frac=1"
    'T-100-1h' = "$storm storm-h=1 frac=1"
    'T-100-3h' = "$storm storm-h=3 frac=1"
    'T-100-6h' = "$storm storm-h=6 frac=1"
    'T-25-0h'  = "$storm storm-h=0 frac=0.25"
    'T-25-1h'  = "$storm storm-h=1 frac=0.25"
    'T-25-3h'  = "$storm storm-h=3 frac=0.25"
    'T-25-6h'  = "$storm storm-h=6 frac=0.25"
    'T-5-0h'   = "$storm storm-h=0 frac=0.05"
    'T-5-1h'   = "$storm storm-h=1 frac=0.05"
    'T-5-3h'   = "$storm storm-h=3 frac=0.05"
    'T-5-6h'   = "$storm storm-h=6 frac=0.05"
    # P2: pico, 240 + 600 steps, 60 fps; kernel variants via -Extra 'kernel=<v>'
    'P-pico'   = 'flow=pico fps=60'
    # P3: obstacle block on the channel (1, 100, 10 000 cells) on at step warm+300, off at warm+400; spf=2 = another speed, same steps
    'O-1'          = 'flow=pico fps=60 obst=1'
    'O-100'        = 'flow=pico fps=60 obst=100'
    'O-10000'      = 'flow=pico fps=60 obst=10000'
    'O-10000-spf2' = 'flow=pico fps=30 spf=2 obst=10000'
    # P4: no water
    'R-solo-render-60' = 'sim=off fps=60 warm=240 steps=600'
}
$sel = if ($Only) { $Only.Split(',') } else { $runs.Keys }
foreach ($name in $sel) {
    $tag = "$name$Suffix"
    $out = Join-Path $res "$tag.txt"
    $csv = Join-Path $res "$tag.gpu.csv"
    $spec = $runs[$name]; if ($Extra) { $spec = "$spec $Extra" }
    $argList = @('--path', $proj, '--', 'bench=render', "out=$out") + $spec.Split(' ')
    Write-Host "== $tag : $spec"
    $machine = & powershell -NoProfile -File (Join-Path $PSScriptRoot 'estado-maquina.ps1')
    # one nvidia-smi query every 500 ms from a job (nvidia-smi -f loses its buffer when it is killed: short runs had no samples)
    if (Test-Path $csv) { Remove-Item $csv }
    if ($NoSmi) { & $godot @argList 2>&1 | Out-Null; Add-Content -Path $out -Value 'GPU-STATE no nvidia-smi (P4)'; Get-Content $out | Select-Object -Last 14; continue }
    $job = Start-Job -ArgumentList $csv -ScriptBlock { param($f) while ($true) { nvidia-smi --query-gpu=timestamp,temperature.gpu,clocks.gr,clocks.mem,power.draw,clocks_event_reasons.active --format=csv,noheader,nounits | Add-Content -Path $f; Start-Sleep -Milliseconds 500 } }
    Start-Sleep -Seconds 2 # GPU state before the run
    & $godot @argList 2>&1 | Out-Null
    Stop-Job $job; Remove-Job $job
    $rows = Import-Csv $csv -Header t, temp, clk, mclk, pw, reasons
    $temps = $rows | ForEach-Object { [double]$_.temp } | Sort-Object; $clks = $rows | ForEach-Object { [double]$_.clk } | Sort-Object
    $line = "GPU-STATE samples=$($rows.Count) temp_median=$($temps[[int]($temps.Count/2)]) temp_max=$($temps[-1]) clock_median=$($clks[[int]($clks.Count/2)]) clock_min=$($clks[0])"
    Add-Content -Path $out -Value $line
    Add-Content -Path $out -Value "$machine (before)"
    Add-Content -Path $out -Value "$(& powershell -NoProfile -File (Join-Path $PSScriptRoot 'estado-maquina.ps1')) (after)"
}
