# SPIKE — NO PARA PRODUCCIÓN / Pregunta: SP-6c campo local de la casa a escala / Fecha: 2026-12-07
# Reproduces every measurement of docs/30-investigacion/spike-rutas-c.md. Each configuration runs in its own process.
# Resumable: a configuration whose result file exists is skipped.
param([ValidateSet('todo', 'campos', 'dia', 'ritmo', 'guardar')][string]$Parte = 'todo')
$ErrorActionPreference = 'Stop'
$sim = Join-Path $PSScriptRoot '..\sim'
$res = Join-Path $PSScriptRoot '..\resultados'
dotnet build (Join-Path $sim 'Banco.csproj') -c Release -v q -nologo | Out-Null
$exe = Join-Path $sim 'bin\Release\net8.0\Banco.dll'
$b = 'tec_cauce_modo=1'   # SP-1b channel (b), medium wavelength (same valley as SP-6 and SP-6b)
$m = @('--modo', 'estimate', '--dilate', '2')   # the corridor adopted by ADR-0014 D6
function Run($name, $argv) { if (Test-Path (Join-Path $res "$name.txt")) { return }; dotnet $exe @argv --set $b --out (Join-Path $res "$name.txt") | Out-Null; Write-Host "done $name" }

if ($Parte -in 'todo', 'campos') {
    # checks 1a and 2: cost and memory of the house fields (300, 350, 400 houses; 4 and 8 km)
    foreach ($c in 300, 350, 400) { Run "c1-campos-4km-$c" (@('rutasc-campos', '--r', "casas=$c") + $m) }
    foreach ($c in 350, 400) { Run "c1-campos-8km-$c" (@('rutasc-campos', '--size', '8000', '--r', "casas=$c") + $m) }
}
if ($Parte -in 'todo', 'dia') {
    # checks 1b, 4, 5 and 6: the day with R1 and the house field (mode 1 judged), 4 threads, 3 passes
    Run 'c5-m1-h4' (@('rutasb-dia', '--hilos', '4') + $m)
    foreach ($t in 1, 16) { Run "c5-m1-h$t" (@('rutasb-dia', '--hilos', "$t") + $m) }
    Run 'c6-m1-h4-bis' (@('rutasb-dia', '--hilos', '4', '--pasadas', '1') + $m)
    Run 'c5-m2-h4' (@('rutasb-dia', '--hilos', '4', '--r', 'house_field_mode=2') + $m)
    Run 'c5-m0-h4' (@('rutasb-dia', '--hilos', '4', '--r', 'house_field_mode=0') + $m)
    Run 'c5-sin-r1-h4' (@('rutasb-dia', '--hilos', '4', '--r', 'house_field_mode=0,shift_stagger_steps=1,leisure_stagger_steps=1') + $m)
    foreach ($md in 1, 2) { Run "c5-m$md-sin-cambios-h4" (@('rutasb-dia', '--hilos', '4', '--sin-cambios', '--r', "house_field_mode=$md") + $m) }
}
if ($Parte -in 'todo', 'ritmo') {
    # check 3: paced at 50x (8.33 ms per step), 2 background threads for fields (R8)
    Run 'c3-ritmo-270-casas350' (@('rutasb-dia', '--hilos', '4', '--ritmo', '50', '--hilos-campo', '2') + $m)
    Run 'c3-ritmo-270-casas400' (@('rutasb-dia', '--hilos', '4', '--ritmo', '50', '--hilos-campo', '2', '--r', 'casas=400') + $m)
    Run 'c3-ritmo-180-casas350' (@('rutasb-dia', '--hilos', '4', '--ritmo', '50', '--hilos-campo', '2', '--r', 'flow_field_delay_steps=180') + $m)
}
if ($Parte -in 'todo', 'guardar') {
    # check 4a: save and load at the five cuts of SP-6b with the house fields
    Run 'c4-guardar-m1' (@('rutasb-guardar', '--hilos', '4') + $m)
}
