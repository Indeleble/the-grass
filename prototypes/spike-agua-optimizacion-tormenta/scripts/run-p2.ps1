# SPIKE — NO PARA PRODUCCIÓN / Pregunta: ¿G ≤ 3 ms en el pico con el mismo hash? (P2) / Fecha: 2026-11-27
# Interleaved passes of the kernel variants on the pico (A B C … A B C …), each with its nvidia-smi log; then a summary line per pass.
# Usage: powershell -NoProfile -File "<worktree>\prototypes\spike-agua-optimizacion-tormenta\scripts\run-p2.ps1" [-Variants fused,noreset] [-Passes 3] [-Tag p2]
param([string]$Variants = 'fused,noreset,tb2,tb4,empty', [int]$Passes = 3, [string]$Tag = 'p2', [string]$Extra = '')
$ErrorActionPreference = 'Continue'
$root = Split-Path -Parent $PSScriptRoot
$runner = Join-Path $PSScriptRoot 'run-render.ps1'
$res = Join-Path $root 'resultados'
for ($r = 1; $r -le $Passes; $r++) {
    foreach ($v in $Variants.Split(',')) {
        & powershell -NoProfile -File $runner -Only P-pico -Extra "kernel=$v $Extra".Trim() -Suffix "-$Tag-$v-$r" | Out-Null
    }
}
foreach ($v in $Variants.Split(',')) {
    for ($r = 1; $r -le $Passes; $r++) {
        $f = Join-Path $res "P-pico-$Tag-$v-$r.txt"
        $w = (Select-String -Path $f -Pattern '^WATER GPU').Line
        $h = (Select-String -Path $f -Pattern '^RESULT').Line
        $s = (Select-String -Path $f -Pattern '^GPU-STATE').Line
        Write-Host "$v #$r | $w | $h | $s"
    }
}
