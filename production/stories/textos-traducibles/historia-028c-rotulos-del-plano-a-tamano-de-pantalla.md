# Historia 028c: Los rótulos del plano se leen a cualquier distancia

> **Épica**: textos-traducibles · **Estado**: Hecha (2026-12-26) · **Capa**: Presentación · **Tipo**: Visual · **Estimación**: XS
> **Origen**: hallazgo H2 de `previa-r871-textos-028.md` (anterior a la 028). **Paga**: sin TD (hallazgo)
> **Especificación**: `docs/10-sistemas/interfaz/idioma-y-textos/especificacion.md` (aprobada) · **ADR**: ADR-0027 (aprobado)
> **Cambia la simulación**: no. **Visible**: sí.

## Defecto comprobado en el código
- `Game/Tools/PlanDrawing.cs` (`NewLabel`) crea los rótulos del plano («pendiente», clase y motivos) con tamaño en metros (`label_pixel_size_m`): encogen con la distancia y desde la altura habitual no se leen.

## Criterios de aceptación
- [x] CA-H028c-1: `label_pixel_size_ratio` de `plan_view` y de `magnet_view` se lee de `data/`. (`BaseData_PlanView_HasTheStartingValues`, `BaseData_MagnetView_HasTheStartingValues`)
- [x] CA-H028c-2: un valor fuera de rango se rechaza nombrando el campo. (`Load_InvalidPlanViewField_IsRejectedNamingIt`, `Load_InvalidViewField_IsRejectedNamingIt`)
- [ ] CA-H028c-3: los rótulos del plano mantienen su tamaño en pantalla y se leen de cerca y de lejos. Sin test (nodo de Godot): captura.
- [ ] CA-H028c-4: las líneas de un rótulo no se solapan en la captura. Los rótulos vecinos pasan a la [029](historia-029-rotulos-del-plano-que-no-se-pisan.md), después del MVP (decisión del usuario, 2026-12-26).

- [x] CA-H028c-5: el icono del imán mantiene su tamaño en pantalla y su mitad no llega a donde empieza el texto, a ninguna distancia. (`BaseData_MagnetText_StartsClearOfItsIcon`; hallazgo H4 de la revisión previa)

## Archivos (6)
`Content/PlanViewParameters.cs`, `Content/MagnetViewParameters.cs`, `data/game/tools/drawing.jsonc`, `data/game/tools/drawing.schema.json`, `Game/Tools/PlanDrawing.cs`, `Game/Tools/MagnetMarker.cs`.

El rótulo del imán entra porque usaba los mismos 0,02 m y 48 px que el del plano, que en la captura de la 028 medía unos 33 × 8 px.

## Datos
En `plan_view` y `magnet_view`, `label_pixel_size_m` (0,02, metros) se sustituye por `label_pixel_size_ratio` (0,0005, el mismo que el aviso de la zanja). Es un archivo de presentación del juego base, fuera del hash del contenido; `schema_version` sigue en 1, sin migración: un mod que escribiera el campo antiguo se rechazaría.

En `magnet_view`, `icon_side_m` (1,6, metros) se sustituye por `icon_size_ratio` (0,04 de la profundidad), con las mismas condiciones.

## Solapes, por cálculo (no visto en pantalla)
Todo lo de tamaño fijo se mide en partes de la profundidad `d`; con 50° de campo vertical, una unidad son 1158 px a 1080p y 772 px a 720p.
- **Imán, icono y texto: nunca se solapan.** El icono llega a 0,020 y el contorno del texto empieza en 0,024 (4,6 px a 1080p, 3,1 a 720p), igual a 5 que a 500 m.
- **Rótulos del plano contra el imán o entre sí: sí pueden solaparse**, porque su separación está en metros. Con anchos estimados (0,55 em por letra), cámara a 45° y un tramo de `L` metros (rótulo en su centro), «Se puede construir» y el imán con «Unión en T» se pisan si:

| `d` | tramo horizontal, lado del texto | tramo horizontal, lado del icono | tramo en profundidad |
|---|---|---|---|
| 5 m | L < 2,8 m | L < 1,4 m | L < 0,45 m |
| 20 m | L < 11 m | L < 6 m | L < 1,8 m |
| 50 m | L < 28 m | L < 14 m | L < 4,5 m |
| 150 m | L < 84 m | L < 42 m | L < 14 m |
| 500 m | L < 280 m | L < 139 m | L < 45 m |

  Dos rótulos «Se puede construir» vecinos, separados `S` metros en horizontal, se pisan si `S < 0,24 d` (36 m a 150 m). El icono del imán se dibuja encima de los rótulos del plano (prioridad 1); los dos textos tienen la misma.
- Evitarlo pide una regla para ocultar o apartar rótulos: aplazada a la 029, después del MVP (usuario, 2026-12-26).

## Evidencias
**Fallo inicial** (con el campo renombrado y aún leyendo metros):
```
PlanViewDataTests.BaseData_PlanView_HasTheStartingValues [FAIL] Assert.Equal()  Expected: LabelPixelSizeRatio = 0,0005  Actual: 0,02
CursorViewDataTests.BaseData_MagnetView_HasTheStartingValues [FAIL] (la misma diferencia)
```
**Verde final**: rápidas de la solución, Presentation 2534 y Simulation 10152 pasan, 0 fallan, 5 omitidos. Por el cambio en `data/`: `Content` entera 2180 pasan; lentas de `Session` 32 pasan (1 omitido) y de `SimCli` 27 pasan.

**H4, fallo inicial** (con el campo renombrado y aún leyendo metros):
```
CursorViewDataTests.BaseData_MagnetText_StartsClearOfItsIcon [FAIL] Assert.InRange()  Range: (0 - 0,024)  Actual: 0,8
CursorViewDataTests.BaseData_MagnetView_HasTheStartingValues [FAIL]  Expected: IconSizeRatio = 0,04  Actual: 1,6
```
**H4, verde final**: rápidas, Presentation 2534 y Simulation 10153 pasan, 0 fallan, 5 omitidos; `Content` entera 2181 pasan; `src/Game` sin avisos.

**Captura del imán** (pendiente, CA-H028c-5 es dibujo): con la cámara a 5-10 m y lejos, que el icono no toque el texto y que no desaparezca en el borde de la pantalla.

**Captura** (CA-H028c-3 y 4, **pendiente**): el MCP canceló la confirmación para lanzar el juego al no haber usuario. Qué mirar: con un plano de caminos pendiente y la herramienta «Terreno» abierta, de cerca y de lejos, que «pendiente» se lea y no tape el plano; al trazar, los rótulos de clase y motivos (varios a la vez, sin solaparse) y el del imán, a la derecha del punto.

## Revisión de código
Autorrevisión (2026-12-26), pendiente el repaso independiente. `comprobar-premisas.ps1`: sin hallazgos. Sin valores en el código; `FixedSize` como en `TerrainToolNode` y `QueuedPlanMarks`. El tamaño en pantalla no se ha visto.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Notas de cierre
**Cerrada**: 2026-12-26 (cierre en lote) · **Evidencias**: 2026-12-26-bateria-b.md (commit 0d7a4b5f), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Aprobada por el usuario el 2026-12-26 sin revisar cada captura ni criterio visual uno a uno (decision suya); lo que falle en sus pruebas manuales saldra como historia nueva. Bateria 2026-12-26-bateria-b (PASS).
