# SPIKE — NO PARA PRODUCCIÓN / Pregunta: SP-2 y SP-3 (bucle, coste por paso, almacenamiento de entidades) / Fecha: 2026-11-30
# Tanda completa en una pasada (lista cerrada de la ficha). Uso:
#   powershell -NoProfile -File "C:\GameDev\The Grass\.claude\worktrees\spike-bucle\prototypes\spike-bucle-entidades\scripts\medir-bucle.ps1"
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$sim = Join-Path $root 'sim'
$res = Join-Path $root 'resultados'
New-Item -ItemType Directory -Force $res | Out-Null
$fecha = '2026-11-30'

Push-Location $sim
dotnet build -c Release --nologo -v q | Out-Null
if ($LASTEXITCODE -ne 0) { throw 'build failed' }
Pop-Location
$exe = Join-Path $sim 'bin\Release\net8.0\Banco.exe'

function Run([string]$tag, [string[]]$a) {
    $out = Join-Path $res "$fecha-$tag.txt"
    & $exe @a --out $out | Out-Null
    if ($LASTEXITCODE -ne 0) { throw "run failed: $tag" }
}

# M9, M10
Run 'viajes' @('viajes')
# M6 (1 round of warm-up + 3)
Run 'micro' @('micro', '--plantas', '1000000', '--reps', '3')
# M1, M3: options x colonos x step, 1e5 plants
foreach ($o in 'S', 'A', 'F') { foreach ($c in 100, 500, 1000) { foreach ($p in 12, 15, 30, 60) {
    Run "partida-$o-c$c-p$p" @('partida', '--opt', $o, '--colonos', "$c", '--plantas', '100000', '--paso', "$p", '--dias-cal', '1', '--dias', '2', '--hash')
} } }
# M2: daily close with 1e6 and 1e7 plants, 1000 colonos, step 60
foreach ($o in 'S', 'A', 'F') { foreach ($pl in 1000000, 10000000) {
    Run "cierre-$o-pl$pl" @('partida', '--opt', $o, '--colonos', '1000', '--plantas', "$pl", '--paso', '60', '--dias-cal', '1', '--dias', '3', '--hash')
} }
# M8: S and grids with 24 threads (fixed partitions); hash must match the 1-thread run above
foreach ($pl in 1000000, 10000000) {
    Run "cierre-S-pl$pl-t24" @('partida', '--opt', 'S', '--colonos', '1000', '--plantas', "$pl", '--paso', '60', '--dias-cal', '1', '--dias', '3', '--threads', '24', '--hash')
}
# M4: same run in a second process
foreach ($o in 'S', 'A', 'F') {
    Run "det2-$o-pl1000000" @('partida', '--opt', $o, '--colonos', '1000', '--plantas', '1000000', '--paso', '60', '--dias-cal', '1', '--dias', '3', '--hash')
}
# M5, M7: continuity after export/import (keyed and naive control), 1e6; keyed at 1e7
foreach ($o in 'S', 'A', 'F') {
    Run "continuidad-$o-pl1000000" @('continuidad', '--opt', $o, '--colonos', '500', '--plantas', '1000000')
    Run "continuidad-$o-pl1000000-naive" @('continuidad', '--opt', $o, '--colonos', '500', '--plantas', '1000000', '--naive')
    Run "continuidad-$o-pl10000000" @('continuidad', '--opt', $o, '--colonos', '500', '--plantas', '10000000')
}
'TANDA COMPLETA'
