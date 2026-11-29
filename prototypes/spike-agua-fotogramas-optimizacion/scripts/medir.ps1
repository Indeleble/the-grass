# SPIKE — NO PARA PRODUCCIÓN / Pregunta: tormenta de G en varios fotogramas y G exacta más rápida / Fecha: 2026-11-29
# The whole batch of the spike in one launch (closed list of the note): A equivalence G-twin per optimisation combo, B peak with the
# 8 combos (3 interleaved passes), C storm 100 % over 3 h per combo (one step per frame), D storm 100/25/5 % over 3 h split over
# frames (4 and 10 ms of water per frame) against one step per frame. Every result goes to resultados/, is committed as soon as its
# group exists, and resultados/resumen.txt gets one line per run.
# Usage: powershell -NoProfile -File "<worktree>\prototypes\spike-agua-fotogramas-optimizacion\scripts\medir.ps1" [-Smoke]
param([switch]$Smoke, [string]$Alfa = '0.85')
$ErrorActionPreference = 'Continue'
$root = Split-Path -Parent $PSScriptRoot
$repo = (Resolve-Path (Join-Path $root '..\..')).Path
$res = Join-Path $root 'resultados'
$runner = Join-Path $PSScriptRoot 'run-render.ps1'
$godot = 'C:\GameDev\Godot_4.7\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64_console.exe'
$proj = Join-Path $root 'godot'
New-Item -ItemType Directory -Force $res | Out-Null
$pre = if ($Smoke) { 'smoke-' } else { '' }
$summary = Join-Path $res "${pre}resumen.txt"
Set-Content -Path $summary -Value "# medir.ps1 $(Get-Date -Format 'yyyy-MM-dd HH:mm:ss') alfa=$Alfa smoke=$Smoke commit=$(git -C $repo rev-parse --short HEAD)"

$combos = [ordered]@{ base = ''; s = 'shm'; p = 'pack'; c = 'const'; sp = 'shm,pack'; sc = 'shm,const'; pc = 'pack,const'; spc = 'shm,pack,const' }
if ($Smoke) { $combos = [ordered]@{ base = ''; spc = 'shm,pack,const' } }
function OptArg([string]$label) { if ($combos[$label]) { " opt=$($combos[$label])" } else { '' } }

function Commit([string]$what) {
    if ($Smoke) { return }
    git -C $repo add -- 'prototypes/spike-agua-fotogramas-optimizacion/resultados' 2>&1 | Out-Null
    git -C $repo commit -q -m "Spike agua 9: resultados ($what)" -m "Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`nClaude-Session: https://claude.ai/code/session_01SdWVFBxTEvaDzr1jSjNP8E" -- 'prototypes/spike-agua-fotogramas-optimizacion/resultados' 2>&1 | Out-Null
}

function Lines([string]$file, [string[]]$patterns) {
    if (-not (Test-Path $file)) { return 'NO FILE' }
    ($patterns | ForEach-Object { (Select-String -Path $file -Pattern $_ | ForEach-Object { $_.Line }) }) -join ' | '
}

function Render([string]$run, [string]$extra, [string]$suffix) {
    $sfx = "-$pre$suffix".Replace('-smoke-', '-smoke-')
    & powershell -NoProfile -File $runner -Only $run -Extra $extra -Suffix $sfx | Out-Null
    $f = Join-Path $res "$run$sfx.txt"
    Add-Content -Path $summary -Value "$run$sfx | $(Lines $f @('^FRAME ms', '^FRAME sum', '^WATER GPU', '^RECORD', '^STALLS', '^SPEED', '^SPLIT', '^RESULT', '^GPU-STATE', '^ERROR'))"
}

# --- A: equivalence G (optimised) against the CPU twin, 1 km, alpha of the data decision
$scens = if ($Smoke) { @('rain') } else { @('hydro', 'rain', 'obst') }
foreach ($scen in $scens) {
    foreach ($label in $combos.Keys) {
        $out = Join-Path $res "${pre}E-$scen-$label.txt"
        $argList = @('--path', $proj, '--', 'bench=gpu', 'mode=equiv2', "scenario=$scen", 'kernel=fused', "alfa=$Alfa", "out=$out")
        if ($combos[$label]) { $argList += "opt=$($combos[$label])" }
        $t0 = Get-Date
        & $godot @argList 2>&1 | Out-Null
        Add-Content -Path $summary -Value "E-$scen-$label ($([int]((Get-Date) - $t0).TotalSeconds) s) | $(Lines $out @('^GPU-EQUIV2 result', '^EQUIV2', '^ERROR'))"
    }
    Commit "equivalencia $scen"
}

# --- B: peak, 60 fps, 1 step per frame, 8 combos, 3 interleaved passes
$passesB = if ($Smoke) { 1 } else { 3 }
$short = if ($Smoke) { ' warm=10 steps=30' } else { '' }
for ($r = 1; $r -le $passesB; $r++) {
    foreach ($label in $combos.Keys) { Render 'P-pico' "alfa=$Alfa$(OptArg $label)$short" "$label-$r" }
    Commit "pico, pasada $r"
}

# --- C: storm 100 % over 3 h, one step per frame, per combo (base = reference of part 1 for the 100 %)
$stormShort = if ($Smoke) { ' warm=10 steps=6' } else { '' }
$labelsC = if ($Smoke) { @('base', 'spc') } else { @('base', 's', 'p', 'c', 'spc') }
$passesCD = if ($Smoke) { 1 } else { 2 }
for ($r = 1; $r -le $passesCD; $r++) {
    foreach ($label in $labelsC) { Render 'T-100-3h' "alfa=$Alfa$(OptArg $label)$stormShort" "$label-$r" }
    Commit "tormenta 100 % por variante, pasada $r"
}

# --- D: storm 100/25/5 % over 3 h split over frames (base kernel): off (25 and 5 %; the 100 % is in C), 4 ms and 10 ms per frame
for ($r = 1; $r -le $passesCD; $r++) {
    foreach ($frac in @('5', '25', '100')) {
        if ($frac -ne '100') { Render "T-$frac-3h" "alfa=$Alfa$stormShort" "base-$r" }
        Render "T-$frac-3h" "alfa=$Alfa split=on frame-ms=10$stormShort" "split10-$r"
        Render "T-$frac-3h" "alfa=$Alfa split=on frame-ms=4$stormShort" "split4-$r"
        Commit "tormenta $frac % repartida, pasada $r"
    }
}
Add-Content -Path $summary -Value "# end $(Get-Date -Format 'yyyy-MM-dd HH:mm:ss')"
Commit 'resumen'
