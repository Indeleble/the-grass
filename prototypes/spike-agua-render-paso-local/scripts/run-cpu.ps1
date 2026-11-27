# SPIKE — NO PARA PRODUCCIÓN / Pregunta: ¿el paso local en el tiempo hace caber la tormenta? (S5) / Fecha: 2026-11-27
# Runs the S5 console measurements from the spike folder. Each run writes resultados/<date>-<name>.txt (Registro).
# Usage: powershell -NoProfile -File "<worktree>\prototypes\spike-agua-render-paso-local\scripts\run-cpu.ps1" [-Only name1,name2]
param([string]$Only = '')
$ErrorActionPreference = 'Continue'
$root = Split-Path -Parent $PSScriptRoot
Set-Location $root
$common = @('--config', 'sim/agua.params.json', '--valle', 'sim/valle/valle.params.json')
$runs = [ordered]@{
    'S5-det'                        = 'det --methods int,intlag,lts,lts-m1'
    'S5-fid-ref05'                  = 'fid --methods lts,lts-m1,intlag,intpar'
    'S5-fid-vs-int'                 = 'fid --ref int --methods lts,lts-m1,intlag,intpar'
    'S5-tormenta-fid-vs-int'        = 'tormenta-fid --ref int --methods lts,lts-m1,intlag,intpar'
    'S5-coste-4km'                  = 'coste --methods int,lts'
    'S5-tormenta-coste-4km-lts-m1'  = 'tormenta --methods lts-m1 --fracs 1,0.25'
}
$sel = if ($Only) { $Only.Split(',') } else { $runs.Keys }
foreach ($name in $sel) {
    Write-Host "== $name : $($runs[$name])"
    $argList = @('sim/bin/Release/net8.0/Banco.dll') + $runs[$name].Split(' ') + $common + @('--name', $name)
    & dotnet @argList 2>&1 | Select-Object -Skip 3
}
