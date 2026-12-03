# SPIKE — NO PARA PRODUCCIÓN
# Pregunta: S-7 (ADR-0020), medidas de la gemela en CPU M1–M15 y M18 / Fecha: 2026-12-03
# One launch runs the closed list and writes resultados/2026-12-03-<name>.txt with the machine state before/after.
#   pwsh -NoProfile -File "C:\GameDev\The Grass\.claude\worktrees\spike-esquina\prototypes\spike-esquina-canales\scripts\medir-cpu.ps1" [-Only a,b]
param([string]$Only = '', [string]$Tag = '')
$root = Split-Path -Parent $PSScriptRoot
$sim = Join-Path $root 'sim'
$res = Join-Path $root 'resultados'
dotnet build (Join-Path $sim 'Canales.csproj') -c Release -nologo -v q | Out-Null
$dll = Join-Path $sim 'bin\Release\net8.0\Canales.dll'
$runs = [ordered]@{ 'linea' = 'linea'; 'conducto' = 'conducto'; 'compuerta' = 'compuerta'; 'fuentes' = 'fuentes'; 'pozos' = 'pozos'; 'det' = 'det' }
$sel = if ($Only) { $Only.Split(',') } else { $runs.Keys }
foreach ($name in $sel) {
    $out = Join-Path $res "2026-12-03-$name$Tag.txt"
    Write-Host "== $name"
    $before = & pwsh -NoProfile -File (Join-Path $PSScriptRoot 'estado-maquina.ps1')
    & dotnet $dll $runs[$name] --out $out | Out-Null
    Add-Content -Path $out -Value "$before (before)"
    Add-Content -Path $out -Value "$(& pwsh -NoProfile -File (Join-Path $PSScriptRoot 'estado-maquina.ps1')) (after)"
}
