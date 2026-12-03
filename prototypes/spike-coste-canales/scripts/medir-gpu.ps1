# SPIKE — NO PARA PRODUCCIÓN
# Pregunta: S-7 (ADR-0020), medidas de la GPU M16, M17, M19, M20 (dispositivo local, sin render) / Fecha: 2026-12-03
# One launch runs the closed list and writes resultados/2026-12-03-gpu-<name>.txt with the machine state before/after.
#   pwsh -NoProfile -File "C:\GameDev\The Grass\.claude\worktrees\spike-esquina\prototypes\spike-esquina-canales\scripts\medir-gpu.ps1" [-Only a,b] [-Tag x]
param([string]$Only = '', [string]$Tag = '')
$ErrorActionPreference = 'Continue' # Godot prints RID-leak warnings on stderr at exit
$root = Split-Path -Parent $PSScriptRoot
$godot = 'C:\GameDev\Godot_4.7\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64_console.exe'
$proj = Join-Path $root 'godot'
$res = Join-Path $root 'resultados'
dotnet build (Join-Path $proj 'SpikeGodot.csproj') -nologo -v q | Out-Null
& $godot --headless --path $proj --import 2>&1 | Out-Null
$runs = [ordered]@{ 'fuentes' = 'bench=canales mode=fuentes'; 'equiv' = 'bench=canales mode=equiv'; 'coste' = 'bench=canales mode=coste' }
$sel = if ($Only) { $Only.Split(',') } else { $runs.Keys }
foreach ($name in $sel) {
    $out = Join-Path $res "2026-12-03-gpu-$name$Tag.txt"
    $argList = @('--path', $proj, '--rendering-driver', 'vulkan', '--', "out=$out") + $runs[$name].Split(' ')
    Write-Host "== $name : $($runs[$name])"
    $before = & pwsh -NoProfile -File (Join-Path $PSScriptRoot 'estado-maquina.ps1')
    & $godot @argList 2>&1 | Out-Null
    Add-Content -Path $out -Value "$before (before)"
    Add-Content -Path $out -Value "$(& nvidia-smi --query-gpu=name,driver_version,clocks.sm,temperature.gpu --format=csv,noheader) (nvidia-smi after)"
    Add-Content -Path $out -Value "$(& pwsh -NoProfile -File (Join-Path $PSScriptRoot 'estado-maquina.ps1')) (after)"
}
