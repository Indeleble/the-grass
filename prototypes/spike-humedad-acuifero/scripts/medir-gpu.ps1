# SPIKE — NO PARA PRODUCCIÓN
# Pregunta: SP-7 humedad y acuífero (M3, M4, M5). Fecha: 2026-12-01
# One Godot run with a window (the local RenderingDevice needs the real driver), then quits.
#   pwsh -NoProfile -File "C:\GameDev\The Grass\.claude\worktrees\spike-humedad\prototypes\spike-humedad-acuifero\scripts\medir-gpu.ps1"
$ErrorActionPreference = 'Stop'
$raiz = Split-Path -Parent $PSScriptRoot
$godot = 'C:\GameDev\Godot_4.7\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64_console.exe'
$proyecto = Join-Path $raiz 'godot'
dotnet build (Join-Path $proyecto 'SpikeGodot.csproj') -nologo -v q | Out-Null
& $godot --headless --path $proyecto --import 2>&1 | Out-Null
$salida = Join-Path $raiz 'resultados\2026-12-01-gpu-4km.txt'
& $godot --path $proyecto --rendering-driver vulkan -- bench=humedad size=2000 dias=15 subpasos=7,25,37 reps=3 "out=$salida" 2>&1 | Select-String -Pattern 'EQUIV|COST|READ|UPLOAD|device|ERROR'
