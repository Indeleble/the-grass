# SPIKE — NO PARA PRODUCCIÓN / Repite capturas y medidas del suavizado sobre Terrain3D / 2026-12-28
# Una ventana de Godot fuera de la pantalla, sin foco; unos 3 minutos en total. Antes: copiar src/Game/addons/terrain_3d a
# godot/addons/terrain_3d (no se versiona), `dotnet build -m:1` en godot/ e importar con --headless --import.
param([string]$Godot = 'C:\GameDev\Godot_4.7\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64_console.exe')
$proyecto = Join-Path (Split-Path -Parent $PSScriptRoot) 'godot'
& $Godot --path $proyecto -- 'do=captures' 'log=capturas'
& $Godot --path $proyecto -- 'do=cpu+fidelity+edges' 'log=bordes-cpu-fidelidad'
& $Godot --path $proyecto -- 'do=bench' 'variants=0,4,7,8' 'log=gpu-lamina'
& $Godot --path $proyecto -- 'do=bench' 'variants=0,7' 'sheet=0' 'log=gpu-sin-lamina'
# Hojas: python scripts/hoja.py <carpeta de capturas> <salida.jpg> <encuadres,...> <variantes,...>
