# SPIKE — NO PARA PRODUCCIÓN / Pregunta: SP-6b rutas a escala, segunda iteración / Fecha: 2026-12-06
# Reproduces every measurement of docs/30-investigacion/spike-rutas-b.md. Each configuration runs in its own process.
# -Parte micro : check 4 (corridor), decides the corridor of the day (rule fixed before measuring).
# -Parte dia   : checks 1, 2, 3, 5, 6, 7 and 8 km with the corridor given in -Modo (exact | estimate | centroid).
param([ValidateSet('micro', 'dia')][string]$Parte = 'micro', [string]$Modo = 'exact', [int]$Dilate = 2, [int]$Unidad = 17904)
$ErrorActionPreference = 'Stop'
$sim = Join-Path $PSScriptRoot '..\sim'
$res = Join-Path $PSScriptRoot '..\resultados'
dotnet build (Join-Path $sim 'Banco.csproj') -c Release -v q -nologo | Out-Null
$exe = Join-Path $sim 'bin\Release\net8.0\Banco.dll'
$b = 'tec_cauce_modo=1'   # SP-1b channel (b), medium wavelength (same valley as SP-6)
# a configuration whose result file exists is skipped, so an interrupted run can be resumed
function Run($name, $argv) { if (Test-Path (Join-Path $res "$name.txt")) { return }; dotnet $exe @argv --set $b --out (Join-Path $res "$name.txt") | Out-Null; Write-Host "done $name" }

if ($Parte -eq 'micro') {
    Run 'c4-pasillo-4km' @('rutasb-micro', '--hilos', '4')
    Run 'c4-pasillo-4km-dilate2' @('rutasb-micro', '--hilos', '4', '--dilate', '2')
    Run 'c4-pasillo-8km-5000m' @('rutasb-micro', '--hilos', '4', '--size', '8000', '--solo-largas')
    return
}

$m = @('--modo', $Modo, '--dilate', "$Dilate")
# data: the same corridor with dilation 1 at the uncapped and the 64-sector cap
foreach ($w in 0, 64) { Run "c3-tope-$w-h4-dilate1" @('rutasb-dia', '--hilos', '4', '--modo', $Modo, '--dilate', '1', '--r', "route_work_max_per_step=$w") }
# check 2: save and load at the five cuts, and the negative control (cache emptied only on transitability changes)
Run 'c2-guardar-4km' (@('rutasb-guardar', '--hilos', '4') + $m)
Run 'c2-guardar-4km-control' (@('rutasb-guardar', '--hilos', '4', '--r', 'control_vaciado_solo_transitabilidad=true') + $m)
Run 'c2-validar-cache-4km' (@('rutasb-dia', '--hilos', '4', '--pasadas', '1', '--r', 'validar_cache=true') + $m)
Run 'c2-sin-cambios-4km' (@('rutasb-dia', '--hilos', '4', '--sin-cambios') + $m)
# check 3 (and 6, 7): nominal-work cap, 4 threads, 3 passes
foreach ($w in 0, 8, 16, 32, 64, 128) { Run "c3-tope-$w-h4" (@('rutasb-dia', '--hilos', '4', '--r', "route_work_max_per_step=$w") + $m) }
foreach ($w in 4, 8, 16, 32) { Run "c3-o1-tope-$w-h4" (@('rutasb-dia', '--hilos', '4', '--r', "route_work_max_per_step=$w,route_work_unit_lower_bound_ms=$Unidad") + $m) }
foreach ($t in 1, 8, 16) { foreach ($w in 0, 64) { Run "c3-tope-$w-h$t" (@('rutasb-dia', '--hilos', "$t", '--r', "route_work_max_per_step=$w") + $m) } }
# check 1: determinism (one pass per process; 4 threads twice)
foreach ($t in 1, 4, 8, 16, 24) { Run "c1-hash-h$t" (@('rutasb-dia', '--hilos', "$t", '--pasadas', '1') + $m) }
Run 'c1-hash-h4-bis' (@('rutasb-dia', '--hilos', '4', '--pasadas', '1') + $m)
foreach ($t in 1, 4) { Run "c1-hash-tope64-h$t" (@('rutasb-dia', '--hilos', "$t", '--pasadas', '1', '--r', 'route_work_max_per_step=64') + $m) }
# check 5: fixed delay of the fields, paced at 50x
foreach ($d in 5, 10, 20, 30, 45, 60, 90, 120, 180) { Run "c5-retraso-$d-h4" (@('rutasb-dia', '--hilos', '4', '--ritmo', '50', '--r', "flow_field_delay_steps=$d") + $m) }
foreach ($d in 30, 60, 90) { Run "c5-retraso-$d-h4-campo4" (@('rutasb-dia', '--hilos', '4', '--ritmo', '50', '--hilos-campo', '4', '--r', "flow_field_delay_steps=$d") + $m) }
# the other corridors in the same day (data: cost of the flood and of the close with each edge model)
foreach ($o in 'estimate', 'centroid') { if ($o -ne $Modo) { Run "c7-modo-$o-h4" @('rutasb-dia', '--hilos', '4', '--modo', $o, '--dilate', "$Dilate") } }
# 8 km
Run 'c7-8km-h4' (@('rutasb-dia', '--hilos', '4', '--size', '8000') + $m)
