# SPIKE — NO PARA PRODUCCIÓN / Pregunta: ¿pueden terreno, agua y caminos funcionar juntos? / Fecha: 2026-11-27
# Godot: GPU (A5), edicion de terreno (B1 a B3) y canal (B4).
$godot = 'C:\GameDev\Godot_4.7\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64_console.exe'
$proj = 'C:\GameDev\The Grass\.claude\worktrees\spike-terreno\prototypes\spike-terreno-agua-caminos\godot'
$res = 'C:\GameDev\The Grass\.claude\worktrees\spike-terreno\prototypes\spike-terreno-agua-caminos\resultados'
& $godot --path $proj --rendering-driver vulkan -- mode=gpu size-km=4 cell=1.5 steps=1500 "out=$res\A5-gpu-4km-c1.5.txt" | Out-Null
& $godot --path $proj --rendering-driver vulkan -- mode=gpu size-km=8 cell=1.5 steps=600 "out=$res\A5-gpu-8km-c1.5.txt" | Out-Null
& $godot --path $proj --rendering-driver vulkan -- mode=gpu size-km=4 cell=0.5 steps=300 "out=$res\A5-gpu-4km-c0.5.txt" | Out-Null
& $godot --path $proj --rendering-driver vulkan -- mode=edit system=own size-km=8 cell=1.5 "out=$res\B1-edit-own-8km-c1.5.txt" | Out-Null
& $godot --path $proj --rendering-driver vulkan -- mode=edit system=t3d size-km=8 cell=1.5 "out=$res\B1-edit-t3d-8km-c1.5.txt" | Out-Null
& $godot --path $proj --rendering-driver vulkan -- mode=edit system=t3d t3dall=1 size-km=8 cell=1.5 "out=$res\B1-edit-t3d-allregions-8km-c1.5.txt" | Out-Null
& $godot --path $proj --rendering-driver vulkan -- mode=canal "out=$res\B4-canal-log.txt" "dir=$res" | Out-Null
