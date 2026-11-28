# SPIKE — NO PARA PRODUCCIÓN / Pregunta: CFL local, trozos, fricción implícita, acequias / Fecha: 2026-11-28
# Runs the console measurements from the spike folder. Each run writes resultados/<date>-<name>.txt (Registro) and appends the
# machine state (other sessions running) at the end.
# Usage: powershell -NoProfile -File "<worktree>\prototypes\spike-agua-cfl-local-acequias\scripts\run-cpu.ps1" -Only name1,name2
param([string]$Only = '', [string]$Bin = 'sim/bin/Release/net8.0')
$ErrorActionPreference = 'Continue'
$root = Split-Path -Parent $PSScriptRoot
Set-Location $root
$common = @('--config', 'sim/agua.params.json', '--valle', 'sim/valle/valle.params.json')
$a7 = 'cfl1@0.7,cfl1-fi@0.7'
$runs = [ordered]@{
    # P1: determinism (cfl1 must equal intlag), fidelity and work of the local CFL
    'C-det'        = 'det --methods intlag,cfl1,cfl2,cfl4,cfl2-i,cfl4-i'
    'C-tfid-0h'    = 'tormenta-fid --ref int --methods intlag,cfl2,cfl4 --horas 0'
    'C-tfid-1h'    = 'tormenta-fid --ref int --methods intlag,cfl2,cfl4 --horas 1'
    'C-fid'        = 'fid --methods intlag,cfl2,cfl4'
    # after the rule change (velocity rule + interleaving, 2026-11-28)
    'Ci-tfid-0h'   = 'tormenta-fid --ref int --methods intlag,cfl2-i,cfl4-i,cfl2-fi-i --horas 0'
    'Ci-tfid-1h'   = 'tormenta-fid --ref int --methods intlag,cfl2-i,cfl4-i,cfl2-fi-i --horas 1'
    'Ci-fid'       = 'fid --methods intlag,cfl2-i,cfl4-i'
    'Ci-fid-int'   = 'fid --ref int --methods intlag,cfl2-i,cfl4-i'
    'Ci-tormenta'  = 'tormenta --methods intlag,cfl2-i,cfl4-i --steps 60'
    'Ci-pico'      = 'coste --methods intlag,cfl2-i,cfl4-i --flows pico --reps 1 --steps 20'
    # the variant that G times (kernel cfl<m>): interleaved, depth rule only (no velocity rule)
    'Ck0-tfid-0h'  = 'tormenta-fid --ref int --methods cfl2-i-k0,cfl4-i-k0 --horas 0'
    'Ck0-tfid-1h'  = 'tormenta-fid --ref int --methods cfl2-i-k0,cfl4-i-k0 --horas 1'
    'Ck0-tfid-3h'  = 'tormenta-fid --ref int --methods intlag,cfl2-i-k0,cfl2-i --horas 3'
    'Ck0-fid'      = 'fid --methods cfl2-i-k0,cfl4-i-k0'
    'Ck0-fid-int'  = 'fid --ref int --methods cfl2-i-k0,cfl4-i-k0'
    'Ck0-pico'     = 'coste --methods cfl2-i-k0,cfl4-i-k0 --flows pico --reps 1 --steps 20'
    # P2: tile 8 / activation 16 (twin of G with R = 3)
    'T8-tfid-1h'   = 'tormenta-fid --ref int --methods intlag --horas 1 --tile 8 --act-every 8'
    'T8-fid'       = 'fid --methods intlag --tile 8 --act-every 8'
    'A16-tfid-1h'  = 'tormenta-fid --ref int --methods intlag --horas 1 --act-every 16'
    'A16-fid'      = 'fid --methods intlag --act-every 16'
    # P3: alpha and friction (lag 1 to isolate the friction; reference int = alpha 0.7 semi-implicit)
    'F-fid'        = 'fid --methods cfl1-r1@0.7,cfl1-fi-r1@0.7,cfl1-r1@0.9,cfl1-fi-r1@0.9,cfl1-r1@1.0,cfl1-fi-r1@1.0,cfl1-r1@1.2,cfl1-fi-r1@1.2,cfl1-r1@1.5,cfl1-fi-r1@1.5'
    'F-tfid-0h'    = 'tormenta-fid --ref int --horas 0 --methods cfl1-r1@0.7,cfl1-fi-r1@0.7,cfl1-r1@0.9,cfl1-fi-r1@0.9,cfl1-r1@1.0,cfl1-fi-r1@1.0,cfl1-r1@1.2,cfl1-fi-r1@1.2,cfl1-r1@1.5,cfl1-fi-r1@1.5'
    # P1 + P3 as timed in G (lag R = 3): fi = fused with fully implicit friction at alpha 0.9; cfl2fi = local CFL m = 2 + the same
    'G9-tfid-1h'   = 'tormenta-fid --ref int --horas 1 --methods cfl1-fi@0.9,cfl2-fi-i-k0@0.9'
    'G9-tfid-3h'   = 'tormenta-fid --ref int --horas 3 --methods cfl1-fi@0.9,cfl2-fi-i-k0@0.9'
    'G9-tfid-0h'   = 'tormenta-fid --ref int --horas 0 --methods cfl1-fi@0.9,cfl2-fi-i-k0@0.9'
    'G9-fid'       = 'fid --methods cfl1-fi@0.9,cfl2-fi-i-k0@0.9'
    'G9-fid-int'   = 'fid --ref int --methods cfl1-fi@0.9,cfl2-fi-i-k0@0.9'
    # after G9 (alpha 0.9 fails with lag R = 3): alpha 0.8, and semi-implicit at 0.8 to separate friction from lag
    'G8-tfid-1h'   = 'tormenta-fid --ref int --horas 1 --methods cfl1-fi@0.8,cfl1@0.8,cfl2-fi-i-k0@0.8,cfl2-fi-i-k0@0.7'
    'G8-fid'       = 'fid --methods cfl1-fi@0.8,cfl2-fi-i-k0@0.8,cfl2-fi-i-k0@0.7'
    'G8s-fid'      = 'fid --methods cfl1@0.8,cfl1@0.85,cfl1-fi@0.85'
    'G8s-tfid-1h'  = 'tormenta-fid --ref int --horas 1 --methods cfl1@0.85,cfl1-fi@0.85'
    'C85-fid'      = 'fid --methods cfl2-i-k0@0.85,cfl2-i-k0@0.8'
    'C85-tfid-1h'  = 'tormenta-fid --ref int --horas 1 --methods cfl2-i-k0@0.85,cfl2-i-k0@0.8'
    'G80-tfid-0h'  = 'tormenta-fid --ref int --horas 0 --methods cfl1@0.8,cfl1@0.75'
    'G8s-tfid-0h'  ='tormenta-fid --ref int --horas 0 --methods cfl1@0.85,cfl1@0.7'
    'G8s-tfid-3h'  ='tormenta-fid --ref int --horas 3 --methods cfl1@0.8,cfl1-fi@0.8'
    'F-tfid-1h'    = 'tormenta-fid --ref int --horas 1 --methods cfl1-r1@0.7,cfl1-fi-r1@0.7,cfl1-r1@0.9,cfl1-fi-r1@0.9,cfl1-r1@1.0,cfl1-fi-r1@1.0,cfl1-r1@1.2,cfl1-fi-r1@1.2,cfl1-r1@1.5,cfl1-fi-r1@1.5'
}
$sel = if ($Only) { $Only.Split(',') } else { $runs.Keys }
foreach ($name in $sel) {
    Write-Host "== $name : $($runs[$name])"
    $before = & powershell -NoProfile -File (Join-Path $PSScriptRoot 'estado-maquina.ps1')
    $argList = @("$Bin/Banco.dll") + $runs[$name].Split(' ') + $common + @('--name', $name)
    & dotnet @argList 2>&1 | Select-Object -Skip 3
    $after = & powershell -NoProfile -File (Join-Path $PSScriptRoot 'estado-maquina.ps1')
    $f = Get-ChildItem (Join-Path $root 'resultados') -Filter "*-$name.txt" | Sort-Object LastWriteTime | Select-Object -Last 1
    if ($f) { Add-Content -Path $f.FullName -Value "$before (before)"; Add-Content -Path $f.FullName -Value "$after (after)" }
}
