# SPIKE — NO PARA PRODUCCIÓN
# Pregunta: S-7f estabilidad del núcleo del agua: K7 (hash de la GPU con los remedios) y K8 (coste sobre TFx a 4 km) (dispositivo local, sin render) / Fecha: 2026-12-04
# One launch runs the closed list and writes resultados/2026-12-04-gpu-<name><tag>.txt with the machine state before/after.
#   pwsh -NoProfile -File "C:\GameDev\The Grass\.claude\worktrees\spike-estabilidad-agua\prototypes\spike-estabilidad-agua\scripts\medir-gpu.ps1" [-Only a,b] [-Tag x]
param([string]$Only = '', [string]$Tag = '')
$ErrorActionPreference = 'Continue' # Godot prints RID-leak warnings on stderr at exit
$root = Split-Path -Parent $PSScriptRoot
$godot = 'C:\GameDev\Godot_4.7\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64_console.exe'
$proj = Join-Path $root 'godot'
$res = Join-Path $root 'resultados'
dotnet build (Join-Path $proj 'SpikeGodot.csproj') -nologo -v q | Out-Null
& $godot --headless --path $proj --import 2>&1 | Out-Null
$runs = [ordered]@{ 'estab-sin' = 'bench=canales mode=estab rem=none'; 'estab-con' = 'bench=canales mode=estab rem=pa=0.8,theta=0.9'; 'estabcoste' = 'bench=canales mode=estabcoste rem=theta=0.9,cl=1' }
$sel = if ($Only) { $Only.Split(',') } else { $runs.Keys }
foreach ($name in $sel) {
    $out = Join-Path $res "2026-12-04-gpu-$name$Tag.txt"
    $argList = @('--path', $proj, '--rendering-driver', 'vulkan', '--', "out=$out") + $runs[$name].Split(' ')
    Write-Host "== $name : $($runs[$name])"
    $before = & pwsh -NoProfile -File (Join-Path $PSScriptRoot 'estado-maquina.ps1')
    & $godot @argList 2>&1 | Out-Null
    Add-Content -Path $out -Value "$before (before)"
    Add-Content -Path $out -Value "$(& pwsh -NoProfile -File (Join-Path $PSScriptRoot 'estado-maquina.ps1')) (after)"
}
