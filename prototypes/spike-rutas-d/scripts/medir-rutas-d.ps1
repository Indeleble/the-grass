# SPIKE — NO PARA PRODUCCIÓN / Pregunta: SP-6d ocio elegido cerca de donde está el colono (R25), sin campos de casa / Fecha: 2026-12-07
# Reproduces every measurement of docs/30-investigacion/spike-rutas-d.md. Each configuration runs in its own process (warm-up day + 3 passes).
# Resumable: a configuration whose result file exists is skipped.
param([ValidateSet('todo', 'barrido', 'turno', 'hilos', 'datos', 'escala')][string]$Parte = 'todo')
$ErrorActionPreference = 'Stop'
$sim = Join-Path $PSScriptRoot '..\sim'
$res = Join-Path $PSScriptRoot '..\resultados'
dotnet build (Join-Path $sim 'Banco.csproj') -c Release -v q -nologo | Out-Null
$exe = Join-Path $sim 'bin\Release\net8.0\Banco.dll'
$b = 'tec_cauce_modo=1'   # SP-1b channel (b), medium wavelength (same valley as SP-6, SP-6b and SP-6c)
$m = @('--modo', 'estimate', '--dilate', '2')   # the corridor adopted by ADR-0014 D6
function Run($name, $argv) { if (Test-Path (Join-Path $res "$name.txt")) { return }; dotnet $exe @argv --set $b --out (Join-Path $res "$name.txt") | Out-Null; Write-Host "done $name" }
$picks = @{ 0 = 'ring'; 1 = 'nearest' }
function Cfg($pick, $r, $n) { "leisure_pick=$pick,leisure_radius_m=$r,leisure_candidates=$n" }

if ($Parte -in 'todo', 'barrido') {
    # checks 1, 2, 3 and the per-configuration hash of 5: 2 choices x R {100, 200, 400} x N {1, 4, 16}, 4 batch threads
    foreach ($p in 1, 0) { foreach ($r in 100, 200, 400) { foreach ($n in 1, 4, 16) { Run "c1-$($picks[$p])-r$r-n$n" (@('rutasb-dia', '--hilos', '4', '--r', (Cfg $p $r $n)) + $m) } } }
}
if ($Parte -in 'todo', 'turno') {
    # check 4: control without R1 (the configuration with R1 is c1-nearest-r200-n4)
    Run 'c4-sin-r1-nearest-r200-n4' (@('rutasb-dia', '--hilos', '4', '--r', ((Cfg 1 200 4) + ',shift_stagger_steps=1,leisure_stagger_steps=1')) + $m)
}
if ($Parte -in 'todo', 'hilos') {
    # check 5: R = 200, N = 4, nearest with 1 and 16 batch threads and a second process with 4
    foreach ($t in 1, 16) { Run "c5-nearest-r200-n4-h$t" (@('rutasb-dia', '--hilos', "$t", '--r', (Cfg 1 200 4)) + $m) }
    Run 'c5-nearest-r200-n4-h4-bis' (@('rutasb-dia', '--hilos', '4', '--pasadas', '1', '--r', (Cfg 1 200 4)) + $m)
}
if ($Parte -in 'todo', 'datos') {
    # data added before measuring (smoke test): without the dispersion around the workplace, and a day without changes
    Run 'd-nearest-r200-n4-sin-dispersion' (@('rutasb-dia', '--hilos', '4', '--r', ((Cfg 1 200 4) + ',puesto_dispersion_m=0')) + $m)
    Run 'd-nearest-r200-n4-sin-cambios' (@('rutasb-dia', '--hilos', '4', '--sin-cambios', '--r', (Cfg 1 200 4)) + $m)
}
if ($Parte -in 'todo', 'escala') {
    # check 6: the best (R, N) of check 1 (rule of the card) with 500 and 1,500 colonists
    $rows = foreach ($f in Get-ChildItem $res -Filter 'c1-*.txt') {
        $s = (Select-String -Path $f.FullName -Pattern '^SUMMARY').Line
        if (-not $s) { continue }
        $p99 = [double]([regex]::Match($s, 'routes_p99_normal=([\d.]+)').Groups[1].Value)
        $wait = [double]([regex]::Match($s, 'wait_route_max=([\d.]+)').Groups[1].Value)
        $pend = [double]([regex]::Match($s, 'pending_end=([\d.]+)').Groups[1].Value)
        $mm = [regex]::Match($f.BaseName, 'c1-(\w+)-r(\d+)-n(\d+)')
        [pscustomobject]@{ Name = $f.BaseName; Pick = $mm.Groups[1].Value; R = [int]$mm.Groups[2].Value; N = [int]$mm.Groups[3].Value; P99 = $p99; Pass = ($p99 -le 3 -and $wait -le 10 -and $pend -eq 0) }
    }
    $pool = @($rows | Where-Object Pass); if ($pool.Count -eq 0) { $pool = @($rows) }
    $min = ($pool | Measure-Object P99 -Minimum).Minimum
    $best = $pool | Where-Object { $_.P99 -lt $min + 0.1 } | Sort-Object @{ e = 'R'; Descending = $true }, @{ e = 'N'; Descending = $true }, @{ e = { $_.Pick -eq 'nearest' }; Descending = $true } | Select-Object -First 1
    Write-Host "best: $($best.Name) p99=$($best.P99) pass=$($best.Pass)"
    $pk = if ($best.Pick -eq 'nearest') { 1 } else { 0 }
    foreach ($c in 500, 1500) { Run "c6-$($best.Pick)-r$($best.R)-n$($best.N)-colonos$c" (@('rutasb-dia', '--hilos', '4', '--r', ((Cfg $pk $best.R $best.N) + ",colonos=$c")) + $m) }
}
