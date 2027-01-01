# Historia 045d: El terreno talla acequias de 0,2 a 1 m con el campo nuevo

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`), fila OH2 («Vista»)
> **Estado**: Bloqueada (045b, 045c)
> **Capa**: Presentación · **Tipo**: Visual · **Estimación**: M
> **Origen**: partición de la [045](historia-045-el-terreno-talla-acequias-estrechas.md) (2027-01-01)
> **Especificación**: `agua/obras-hidraulicas` (aprobada), regla 2 y «Requisitos visuales y sonoros» · **Pruebas**: CA-41 · **ADR**: ADR-0017 (aprobado), D5 y notas del 2026-12-28, 2026-12-29 y 2027-01-01
> **Ensamblados**: Presentation, Game · **APIs de Godot**: `Texture2DArray`, sombreador espacial
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2027-01-01

## Contexto
El cambio de campo: el juego pasa a subir y leer el nuevo. Forma «A con dirección» del [prototipo](../../../prototypes/ancho-minimo-acequia/INFORME.md) (AM4, AM5, AM7, AM8); se lee como `tests/Presentation.Tests/View/DitchAxisReading.cs`.

## Criterios de aceptación
- [ ] Las acequias usan el campo nuevo; la memoria por tesela no sube. Las zanjas de 2 m: 0 píxeles distintos.
- [ ] Pie del talud mín(0,15 m; 0,3 × ancho), talud de la solera al terreno y avance del rayo de un cuarto del ancho, con los datos de `data/`.
- [ ] Donde no hay acequias, el sombreador sigue un recorrido aparte (AM7).
- [ ] Capturas a 10 y 40 m, cámara alta y baja: 0,2, 0,3, 0,5 y 1 m, en recta, a 45°, en arco, en T y en la boca de una zanja. Ninguna se corta, bordes lisos y anchos distinguibles; de 0,5 y 1 m, nada peor que en la 017e.
- [ ] Terreno ≤ 2,5 ms de GPU en las vistas de la 017a, en reposo y en el valle (AM8). Rehacer una tesela ≤ 2 ms, en reposo.
- [ ] El terreno libera las capas de caminos, hierba, zanjas y acequias al salir del árbol (M3 del especialista).
- [ ] Revisión de `godot-shaders-specialist` antes de `Implementada`.

## Archivos (5 de producción)
- src/Game/Terrain/ditch_field.gdshaderinc
- src/Game/Terrain/terrain_surface.gdshader
- src/Game/Terrain/Terrain3DView.cs
- src/Game/Terrain/Terrain3DView.Tiles.cs
- src/Presentation/View/ValleyDitches.cs

Recontar con la 045b y la 045c hechas. Si pasan de 5, se para y se consulta.

## Fuera de alcance
- Retirar el campo antiguo (045e). De lejos (017j). El agua (017i).

## Dependencias
- Depende de: 045b y 045c. Desbloquea: 045e y 017i.

## Evidencias
**Fallo inicial**: N/A (Visual).
**Verde final** (lo rellena /dev-story):
**Capturas**:

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
