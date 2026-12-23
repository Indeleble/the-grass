# Revisión previa: sesion/r703-render-040 (render 040)

Diff `main...sesion/r703-render-040`: 2 archivos (`src/Game/Water/water_surface.gdshader`, ficha 040). Revisora: r704, solo lectura.

Filtro sin modelo: el diff no toca C# ni `src/Simulation`; `comprobar-premisas` no aplica y la batería de `Presentation` no cambia (la ficha cita 2310 en verde).

## Comprobado
- `water_surface.gdshader:75-80`: el `discard` pasa de `[0, map]` a `[cell_side_m/2, map_cells·cell_side_m − cell_side_m/2]` en x y z. Solo usa los uniforms `cell_side_m` y `map_cells`, que ya existían. No añade ramas, muestreos ni uniforms nuevos (CA-H040-1, parte de CA-H040-3).
- La condición `near_water <= 0.0` y el cuerpo posterior de `fragment()` quedan intactos. Los vértices fuera del mapa siguen con `clamp`, sin cambio.
- El comentario ata el valor al terreno. `Presentation/View/TerrainRenderGrid.cs:36` fija `DrawOffsetMetres = CellSideMetres / 2f`, así que la referencia de la ficha es exacta. El desplazamiento no llega al agua como uniform porque exigiría tocar `WaterSurfaceView.cs`; la ficha lo justifica, y el criterio permitía el comentario.
- Ficha: `Implementada`, `Fallo inicial: N/A` válido para Visual, `Verde final` y `## Revisión de código` rellenos. El `godot-shaders-specialist` revisó (CA-H040-4).

## Hallazgos
Ninguno serio ni medio.
- Menor (ya anotado en la ficha, sin acción): `DrawOffsetMetres` y el `0.5` del sombreador se vigilan solo por comentario. Un test de acoplamiento queda fuera de la historia. No bloquea.
- Medio-menor descartado con motivo (en la ficha): el recorte quita media celda de agua en E y S. Es lo que pide el criterio y se verá en la captura.

## Pendiente de la ficha (no es hallazgo)
Capturas CA-H040-2 y comparación del centro del valle de CA-H040-3: las revisa el usuario. La historia sigue `Implementada`.

Veredicto: APROBADA
Hallazgos abiertos: 0
