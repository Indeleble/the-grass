# Spike terreno, agua y caminos (R-01, R-04, R-06)

SPIKE — NO PARA PRODUCCIÓN. Código desechable; no entra en `src/`. Ficha: `docs/30-investigacion/spike-terreno-agua-caminos.md`.

- `sim/`: consola .NET 8 sin Godot. Generador mínimo de valle, agua 2D (forma inercial local, rejilla única, activación dispersa por trozos), red 1D, caminos (parte C).
  `dotnet build -c Release` y `dotnet bin/Release/net8.0/SpikeSim.dll <gen|mem|water|det|mass|settle|quant|net|roads|chan> --size-km 4 --cell 1.5 ...`
- `godot/`: proyecto Godot 4.7.2 mono. Referencia por enlace los fuentes de `sim/` (referencia en CPU de la comparación con la GPU). Modos (`-- mode=gpu|edit|canal`): agua en compute shader, coste de edición de terreno (sistema propio y Terrain3D), calidad del canal.
- `config/params.json`: parámetros copiados de las especificaciones aprobadas (no hay valores de balance en el código).
- `scripts/`: lotes de medición. `resultados/`: salidas en bruto, una por ejecución.
- Terrain3D 1.1.0-stable (MIT) no se versiona (59 MB): descargar `Terrain3D_v1.1.0-stable.zip` de
  `https://github.com/TokisanGames/Terrain3D/releases/tag/v1.1.0-stable` y copiar `addons/terrain_3d` en `godot/addons/`.
