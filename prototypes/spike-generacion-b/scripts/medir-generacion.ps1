# SPIKE — NO PARA PRODUCCIÓN / Pregunta: SP-1 ¿la técnica del esqueleto da el valle de la especificación y cabe en 60 s? / Fecha: 2026-12-01
# Single batch of the closed measurement list (M1–M10). One launch; every result goes to resultados/.
$ErrorActionPreference = 'Stop'
$spike = Split-Path -Parent $PSScriptRoot
$sim = Join-Path $spike 'sim'
$res = Join-Path $spike 'resultados'
$dll = Join-Path $sim 'bin\Release\net8.0\Banco.dll'
$fecha = Get-Date -Format 'yyyy-MM-dd'
New-Item -ItemType Directory -Force $res | Out-Null

dotnet build (Join-Path $sim 'Banco.csproj') -c Release | Out-Null
function Run([string]$tag, [string[]]$argv) {
    $out = Join-Path $res "$fecha-$tag.txt"
    Write-Host "== $tag"
    & dotnet $dll @argv --out $out | Out-Null
}

# M1: 4 km, 24 and 8 threads, median and max of 5 after a warm-up
Run 'tiempo-4km-24h' @('tiempo', '--reps', '5', '--threads', '24')
Run 'tiempo-4km-8h' @('tiempo', '--reps', '5', '--threads', '8')
# M2: 8 km, data only
Run 'tiempo-8km-24h' @('tiempo', '--reps', '1', '--threads', '24', '--size', '8000')
# M3: determinism with other chunk orders and thread counts; then without hardware intrinsics (proxy for another machine)
Run 'det' @('det')
$env:DOTNET_EnableHWIntrinsic = '0'
Run 'det-sin-intrinsecos' @('gen', '--seed', 'valle-1')
Remove-Item Env:\DOTNET_EnableHWIntrinsic
# M4: regeneration of chunks (R2)
Run 'trozo' @('trozo', '--n', '64')
# M6: CA-05g
Run 'ca05g' @('ca05g')
# M5 and M7: guarantees on the 100 fixed seeds (A-g literal, A-g with the grid-safe drop, A-p)
Run 'garantias-Ag' @('garantias', '--count', '100')
Run 'garantias-Ag-f109' @('garantias', '--count', '100', '--factor', '1.09')
Run 'garantias-Ap' @('garantias', '--count', '100', '--radio', '400')
# M10: transcendental calls in the generator code
$m10 = Join-Path $res "$fecha-m10-trascendentes.txt"
Get-ChildItem $sim -Filter *.cs | Select-String -Pattern 'Math\.(Sin|Cos|Tan|Atan|Atan2|Exp|Log|Log2|Log10|Pow|Cbrt|FusedMultiplyAdd)\(|MathF\.' | ForEach-Object { "$($_.Filename):$($_.LineNumber): $($_.Line.Trim())" } | Set-Content $m10
Add-Content $m10 "count=$((Get-Content $m10 | Measure-Object -Line).Lines)"
Write-Host "== done"
