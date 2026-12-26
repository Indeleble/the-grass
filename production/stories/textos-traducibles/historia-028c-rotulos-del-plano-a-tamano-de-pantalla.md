# Historia 028c: Los rótulos del plano se leen a cualquier distancia

> **Épica**: textos-traducibles · **Estado**: Implementada · **Capa**: Presentación · **Tipo**: Visual · **Estimación**: XS
> **Origen**: hallazgo H2 de `previa-r871-textos-028.md` (anterior a la 028). **Paga**: sin TD (hallazgo)
> **Especificación**: `docs/10-sistemas/interfaz/idioma-y-textos/especificacion.md` (aprobada) · **ADR**: ADR-0027 (aprobado)
> **Cambia la simulación**: no. **Visible**: sí.

## Defecto comprobado en el código
- `Game/Tools/PlanDrawing.cs` (`NewLabel`) crea los rótulos del plano («pendiente», clase y motivos) con tamaño en metros (`label_pixel_size_m`): encogen con la distancia y desde la altura habitual no se leen.

## Criterios de aceptación
- [x] CA-H028c-1: `label_pixel_size_ratio` de `plan_view` y de `magnet_view` se lee de `data/`. (`BaseData_PlanView_HasTheStartingValues`, `BaseData_MagnetView_HasTheStartingValues`)
- [x] CA-H028c-2: un valor fuera de rango se rechaza nombrando el campo. (`Load_InvalidPlanViewField_IsRejectedNamingIt`, `Load_InvalidViewField_IsRejectedNamingIt`)
- [ ] CA-H028c-3: los rótulos del plano mantienen su tamaño en pantalla y se leen de cerca y de lejos. Sin test (nodo de Godot): captura.
- [ ] CA-H028c-4: las líneas de un rótulo y los rótulos vecinos no se solapan en la captura.

## Archivos (6)
`Content/PlanViewParameters.cs`, `Content/MagnetViewParameters.cs`, `data/game/tools/drawing.jsonc`, `data/game/tools/drawing.schema.json`, `Game/Tools/PlanDrawing.cs`, `Game/Tools/MagnetMarker.cs`.

El rótulo del imán entra porque usaba los mismos 0,02 m y 48 px que el del plano, que en la captura de la 028 medía unos 33 × 8 px.

## Datos
En `plan_view` y `magnet_view`, `label_pixel_size_m` (0,02, metros) se sustituye por `label_pixel_size_ratio` (0,0005, el mismo que el aviso de la zanja). Es un archivo de presentación del juego base, fuera del hash del contenido; `schema_version` sigue en 1, sin migración: un mod que escribiera el campo antiguo se rechazaría.

## Evidencias
**Fallo inicial** (con el campo renombrado y aún leyendo metros):
```
PlanViewDataTests.BaseData_PlanView_HasTheStartingValues [FAIL] Assert.Equal()  Expected: LabelPixelSizeRatio = 0,0005  Actual: 0,02
CursorViewDataTests.BaseData_MagnetView_HasTheStartingValues [FAIL] (la misma diferencia)
```
**Verde final**: rápidas de la solución, Presentation 2534 y Simulation 10152 pasan, 0 fallan, 5 omitidos. Por el cambio en `data/`: `Content` entera 2180 pasan; lentas de `Session` 32 pasan (1 omitido) y de `SimCli` 27 pasan.

**Captura** (CA-H028c-3 y 4, **pendiente**): el MCP canceló la confirmación para lanzar el juego al no haber usuario. Qué mirar: con un plano de caminos pendiente y la herramienta «Terreno» abierta, de cerca y de lejos, que «pendiente» se lea y no tape el plano; al trazar, los rótulos de clase y motivos (varios a la vez, sin solaparse) y el del imán, a la derecha del punto.

## Revisión de código
Autorrevisión (2026-12-26), pendiente el repaso independiente. `comprobar-premisas.ps1`: sin hallazgos. Sin valores en el código; `FixedSize` como en `TerrainToolNode` y `QueuedPlanMarks`. El tamaño en pantalla no se ha visto.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
