# SPIKE — NO PARA PRODUCCIÓN / Pregunta: SP-1b cauce (b), tolerancias, nopalera y drenaje / Fecha: 2026-12-01
# Single batch of the closed list B1–B9. One launch; every result goes to resultados/.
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
    Write-Host "== $tag $(Get-Date -Format 'HH:mm:ss')"
    & dotnet $dll @argv --out $out | Out-Null
}
$bLargo = 'tec_cauce_modo=1,tec_cauce_lambda_min_m=200,tec_cauce_lambda_max_m=400'
$bMedio = 'tec_cauce_modo=1'   # lambda 80–160 (defaults in Params.cs)
$bCorto = 'tec_cauce_modo=1,tec_cauce_lambda_min_m=40,tec_cauce_lambda_max_m=80'

# B1, B2, B5: guarantees, sinuosity and tolerances on the 100 fixed seeds
Run 'garantias-a' @('garantias', '--count', '100')
Run 'garantias-c' @('garantias', '--count', '100', '--radio', '400')
Run 'garantias-b-largo' @('garantias', '--count', '100', '--set', $bLargo)
Run 'garantias-b-medio' @('garantias', '--count', '100', '--set', $bMedio)
Run 'garantias-b-corto' @('garantias', '--count', '100', '--set', $bCorto)
Run 'garantias-b-medio-f109' @('garantias', '--count', '100', '--factor', '1.09', '--set', $bMedio)
# B7: drainage D1 (breach) and D2 (hybrid)
Run 'garantias-b-medio-D1' @('garantias', '--count', '100', '--set', "$bMedio,tec_drenaje_modo=1")
Run 'garantias-b-medio-D2' @('garantias', '--count', '100', '--set', "$bMedio,tec_drenaje_modo=2")
# B6: nopalera N0–N5 on the same worlds
Run 'nopalera-b-medio' @('nopalera', '--count', '100', '--set', $bMedio)
# B3: time
Run 'tiempo-4km-24h-b-medio' @('tiempo', '--reps', '5', '--threads', '24', '--set', $bMedio)
Run 'tiempo-8km-24h-b-medio' @('tiempo', '--reps', '1', '--threads', '24', '--size', '8000', '--set', $bMedio)
# B4: determinism of (b), then without hardware intrinsics (proxy for another machine)
Run 'det-b-medio' @('det', '--set', $bMedio)
$env:DOTNET_EnableHWIntrinsic = '0'
Run 'det-sin-intrinsecos-b-medio' @('gen', '--seed', 'valle-1', '--set', $bMedio)
Remove-Item Env:\DOTNET_EnableHWIntrinsic
# B8: 8 km, 3 seeds, (a) and (b)
Run 'garantias-8km-a' @('garantias', '--count', '3', '--size', '8000')
Run 'garantias-8km-b-medio' @('garantias', '--count', '3', '--size', '8000', '--set', $bMedio)
# B9: transcendental calls in the generator code
$b9 = Join-Path $res "$fecha-b9-trascendentes.txt"
Get-ChildItem $sim -Filter *.cs | Select-String -Pattern 'Math\.(Sin|Cos|Tan|Atan|Atan2|Exp|Log|Log2|Log10|Pow|Cbrt|FusedMultiplyAdd)\(|MathF\.' | ForEach-Object { "$($_.Filename):$($_.LineNumber): $($_.Line.Trim())" } | Set-Content $b9
Add-Content $b9 "count=$((Get-Content $b9 | Measure-Object -Line).Lines)"
Write-Host "== done $(Get-Date -Format 'HH:mm:ss')"
