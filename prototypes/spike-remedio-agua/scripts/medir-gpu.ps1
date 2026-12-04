# SPIKE — NO PARA PRODUCCIÓN
# Pregunta: S-7g validar el remedio de S-7f: C1/C3 (coste a 8 km y hash de la GPU con el remedio y con th_h) (dispositivo local, sin render) / Fecha: 2026-12-04
# One launch runs the closed list and writes resultados/2026-12-04-gpu-<name><tag>.txt with the machine state before/after.
#   pwsh -NoProfile -File "C:\GameDev\The Grass\.claude\worktrees\spike-remedio-agua\prototypes\spike-remedio-agua\scripts\medir-gpu.ps1" [-Only a,b] [-Tag x]
param([string]$Only = '', [string]$Tag = '')
$ErrorActionPreference = 'Continue' # Godot prints RID-leak warnings on stderr at exit
$root = Split-Path -Parent $PSScriptRoot
$godot = 'C:\GameDev\Godot_4.7\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64_console.exe'
$proj = Join-Path $root 'godot'
$res = Join-Path $root 'resultados'
dotnet build (Join-Path $proj 'SpikeGodot.csproj') -nologo -v q | Out-Null
& $godot --headless --path $proj --import 2>&1 | Out-Null
$runs = [ordered]@{
    'estab-rem'  = 'bench=canales mode=estab rem=pa=0.8,theta=0.9'
    'estab-remh' = 'bench=canales mode=estab rem=pa=0.8,theta=0.9,th_h=0.1'
    'remcoste8'  = 'bench=canales mode=remcoste8 rem=theta=0.9,th_h=0.1'
}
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
