# Revisión previa: r1206-agua (obras 017h, el agua dentro de la acequia)

> Revisión de la principal (rama de dibujo), 2026-12-31. Diff `main...sesion/r1206-agua` (`1ef92b5a5`).

Leído: `DitchWaterView.cs`, `WaterSurfaceView.cs`, `ditch_water.gdshader`, `water_look.gdshaderinc` y el cambio de
`water_surface.gdshader`, que mueve el código común sin cambiarlo; dos capturas. Solo presentación; los colores y
umbrales siguen llegando como uniformes desde `data/`. `DitchWaterTrial.cs` es una escena de prueba bajo `#if TOOLS`
(494 líneas) y no entra en el juego. `godot-shaders-specialist` hizo su pasada antes de `Implementada`.

Sin hallazgos en el código. No son de esta rama y quedan apuntados: compartir los uniformes de la acequia con la
lámina en el valle (017f) y cómo se ve el agua cuesta abajo (decisión del usuario, 017i). Las capturas las tiene que
revisar el usuario; la historia sigue `Implementada`.

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0
