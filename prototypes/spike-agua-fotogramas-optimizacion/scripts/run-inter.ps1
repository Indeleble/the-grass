# SPIKE — NO PARA PRODUCCIÓN / Pregunta: CFL local y trozos menores en G (P1, P2) / Fecha: 2026-11-28
# Interleaved passes of kernel variants (A B C … A B C …) on one run of run-render.ps1, then one summary line per pass.
# -Variants 'label=k=v k=v;label2=k=v' (e.g. 'fused=kernel=fused;cfl2=kernel=cfl2;t8=kernel=fused tile=8 act-every=8')
# Usage: powershell -NoProfile -File "<worktree>\prototypes\spike-agua-cfl-local-acequias\scripts\run-inter.ps1" -Run P-pico -Variants '...' -Passes 3 -Tag p1
param([string]$Run = 'P-pico', [string]$Variants = '', [int]$Passes = 3, [string]$Tag = 'p1')
$ErrorActionPreference = 'Continue'
$root = Split-Path -Parent $PSScriptRoot
$runner = Join-Path $PSScriptRoot 'run-render.ps1'
$res = Join-Path $root 'resultados'
$list = $Variants.Split(';') | ForEach-Object { $i = $_.IndexOf('='); [pscustomobject]@{ Label = $_.Substring(0, $i); Extra = $_.Substring($i + 1) } }
for ($r = 1; $r -le $Passes; $r++) {
    foreach ($v in $list) { & powershell -NoProfile -File $runner -Only $Run -Extra $v.Extra -Suffix "-$Tag-$($v.Label)-$r" | Out-Null }
}
foreach ($v in $list) {
    for ($r = 1; $r -le $Passes; $r++) {
        $f = Join-Path $res "$Run-$Tag-$($v.Label)-$r.txt"
        $w = (Select-String -Path $f -Pattern '^WATER GPU').Line
        $h = (Select-String -Path $f -Pattern '^RESULT').Line
        $s = (Select-String -Path $f -Pattern '^GPU-STATE').Line
        $c = (Select-String -Path $f -Pattern '^CFL-LOCAL').Line
        $m = (Select-String -Path $f -Pattern '^MACHINE.*before').Line
        Write-Host "$($v.Label) #$r | $w | $h | $s | $c | $m"
    }
}
