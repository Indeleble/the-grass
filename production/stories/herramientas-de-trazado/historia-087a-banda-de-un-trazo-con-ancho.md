# Historia 087a: La banda de un trazo con ancho: sus celdas y su contorno

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`), bloque «Herramienta de terreno (H3)»
> **Estado**: Lista
> **Capa**: Base (geometría compartida)
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-23 (r683)

## Contexto
**Origen**: decisión del usuario del 2026-12-23 (la zanja se traza como un camino). Lo que de verdad se reutiliza de los caminos para pasar de «polilínea con ancho» a celdas es `RoadPlanSurface` (`src/Simulation/Roads/RoadPlanSurface.cs:45-58` y `:90-110`): un rectángulo por cuerda del eje, unido con las celdas que cruza el eje (`PathFootprint.Cells`, ADR-0016 D4), para que una banda más estrecha que la celda no tenga huecos. Está escrito como privado de caminos; esta historia lo saca a `Geometry` para que la zanja (087), su dibujo (088c0) y el muro libre (088d) lo usen sin depender de `Roads`.
Diferencia con un camino: los quiebros de un camino se redondean con su radio mínimo (historia 039) y los rectángulos ya se tocan; los de la zanja son vivos en H3 (ver «Fuera de alcance»), y entre dos rectángulos queda una cuña abierta en el lado exterior del quiebro. La banda de la zanja la cierra con un triángulo (unión «biselada»).
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), reglas 18 (modo lineal: polilínea con ancho) y 19 (el ancho del trazo es el del fondo); «Requisitos visuales» (lo que se dibuja es lo que se excava, D37).
**Pruebas**: ninguno propio; sostiene CA-59c (087) y CA-56c (088c).
**Requisitos**: TR-trazado-010.
**ADR**: ADR-0016 (aprobado), D2 (milímetros enteros), D4 (celdas de un trazo) y D5 (resolución a celdas).
**Ensamblado**: Simulation · **APIs de Godot**: ninguna

### Qué hay hoy (leído en el código, `7ce90638`)
- `RoadPlanSurface.Rectangles(axis, halfMm)` (privado, `RoadPlanSurface.cs:91-110`), `CellsOf(runs, shape)` (`:71-78`) y `PathFootprint.Cells(polygons, axes, cellsX, cellsZ)` (`src/Simulation/Geometry/PathFootprint.cs:18`).
- La celda mide 2 m (`GridResolve.CellSizeMm = 2000`).

## Criterios de aceptación
- [ ] Refactor (commit `refactor(...)` aparte, sin test nuevo): `StrokeBand.Rectangles(axis, widthMm)` en `src/Simulation/Geometry/StrokeBand.cs` es el código que hoy es privado de `RoadPlanSurface`, que pasa a llamarlo; todos los tests de caminos siguen en verde sin cambiarlos.
- [ ] `StrokeBand.Polygons(axis, widthMm)` da los rectángulos y, en cada quiebro, el triángulo que cierra el lado exterior (vértice del eje y las dos esquinas exteriores de los rectángulos). Test antes que la implementación (aserción que falla: en una L de 10 + 10 m y 4 m de ancho, la celda de la esquina exterior está en `StrokeBand.Cells`).
- [ ] `StrokeBand.Cells(axis, widthMm, shape)` = `PathFootprint.Cells(Polygons, [axis])`, en orden ascendente y sin repetidas: una recta de 1 m de ancho sobre celdas de 2 m tiene una fila de celdas sin huecos; una de 4 m, dos; lo que cae fuera del mapa se recorta.
- [ ] `StrokeBand.Outline(axis, widthMm)` da el contorno de la banda como un solo anillo antihorario (lado exterior con bisel, lado interior por el corte de las paralelas) cuando la unión es un polígono simple, y `null` si no lo es (quiebro tan cerrado que el lado interior se sale de una cuerda, o un trazo que se cruza a sí mismo). Test con la L: el anillo existe y las celdas de `GridResolve.ShapeCells(anillo)` ∪ las del eje son las de `Cells`; con una Z de cuerdas más cortas que el ancho, `null`.
- [ ] Eje degenerado: un eje con menos de dos puntos distintos da sin celdas y sin contorno, sin excepción; un ancho ≤ 0 lanza `ArgumentOutOfRangeException`.

## Archivos
Producción: 2 (≤ 5).
- src/Simulation/Geometry/StrokeBand.cs (nuevo)
- src/Simulation/Roads/RoadPlanSurface.cs (refactor: usa `StrokeBand.Rectangles`)
Tests: `tests/Simulation.Tests/Geometry/StrokeBandTests.cs` (nuevo).

## Fuera de alcance
- Quiebros redondeados y curvas en la zanja (como los caminos: radio mínimo, modo curva): `[PREGUNTA: aplicada la recomendada: quiebros vivos con bisel en H3; las curvas de la zanja, después, con su radio en datos]`. Fila pendiente propuesta en la épica (ver informe r683).
- Uniones de una zanja con otra o con una acequia.

## Deuda
- `comprobar-deuda.ps1`: ninguna EXACTA. CARPETA de `Geometry/`: TD-142 (el lado de la celda compartido; `StrokeBand` usa `GridResolve.CellSizeMm`, no añade otro), TD-182 y TD-183 (de otros archivos; sus disparadores no se cumplen aquí). CARPETA de `Roads/`: TD-467, TD-481, TD-494, TD-530 (no tocan `RoadPlanSurface`).

## Qué cambia en el hash, la huella y el soak
Nada: el refactor no cambia ninguna celda de los caminos y lo nuevo no lo usa la simulación todavía. Sin soak.

## Dependencias
- Depende de: nada.
- Desbloquea: 087, 088c0, 088d.
- En paralelo con: 086, 088a y 088b0. En serie con cualquier historia que toque `RoadPlanSurface.cs`.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A: sin cambio de celdas ni de hash)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.
