# SPIKE — NO PARA PRODUCCIÓN / Pregunta: tormenta repartida con G (S9): fidelidad / Fecha: 2026-11-27
# Runs the console measurements from the spike folder. Each run writes resultados/<date>-<name>.txt (Registro).
# Usage: powershell -NoProfile -File "<worktree>\prototypes\spike-agua-optimizacion-tormenta\scripts\run-cpu.ps1" [-Only name1,name2]
param([string]$Only = '')
$ErrorActionPreference = 'Continue'
$root = Split-Path -Parent $PSScriptRoot
Set-Location $root
$common = @('--config', 'sim/agua.params.json', '--valle', 'sim/valle/valle.params.json')
$runs = [ordered]@{
    # twin of G (intlag) against the 2 m global (int) with the same hyetogram (S2)
    'F-0h' = 'tormenta-fid --ref int --methods intlag --horas 0'
    'F-1h' = 'tormenta-fid --ref int --methods intlag --horas 1'
    'F-3h' = 'tormenta-fid --ref int --methods intlag --horas 3'
    'F-6h' = 'tormenta-fid --ref int --methods intlag --horas 6'
    # the same 2 m global with the rain spread against all of it in one step (another storm, as data)
    'F-1h-vs-0h' = 'tormenta-fid --ref int --ref-horas 0 --methods int --horas 1'
    'F-3h-vs-0h' = 'tormenta-fid --ref int --ref-horas 0 --methods int --horas 3'
    'F-6h-vs-0h' = 'tormenta-fid --ref int --ref-horas 0 --methods int --horas 6'
}
$sel = if ($Only) { $Only.Split(',') } else { $runs.Keys }
foreach ($name in $sel) {
    Write-Host "== $name : $($runs[$name])"
    $argList = @('sim/bin/Release/net8.0/Banco.dll') + $runs[$name].Split(' ') + $common + @('--name', $name)
    & dotnet @argList 2>&1 | Select-Object -Skip 3
}
