# Historia 007: Celdas de una forma (E1) por tramos de fila

> **Épica**: geometria-compartida (`production/epics/geometria-compartida.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/dev-geometria-007
> **Versión del manifiesto**: 2026-12-07f
> **Última actualización**: 2026-12-08

## Contexto
**Especificación**: `docs/10-sistemas/interfaz/herramientas-de-trazado/extension.md` (estado: aprobado), resolución a celdas
**Pruebas**: `docs/10-sistemas/interfaz/herramientas-de-trazado/pruebas-extension.md`, CE-43 (parte de celdas); criterios de ADR-0016 (D5)
**Requisitos**: TR-trazado-009
**ADR**: ADR-0016 — Geometría compartida (estado: aprobado), D5; ADR-0008 (D1, aprobado)
**Resumen del ADR**: una celda entra si su centro (2000·x + 1000, 2000·y + 1000) está dentro, con borde semiabierto; la salida son tramos de fila ordenados.
**Versión del ADR**: 2026-12-02
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: formas a celdas solo con `GridResolve`.
- Prohibido: reimplementar la resolución fuera.
- Límite: —

## Criterios de aceptación
- [x] CE-43 (parte de dominio): GIVEN un triángulo con un vértice en una celda THEN las celdas son las que tienen el centro dentro; una forma sin ninguna celda da una lista vacía. — `Triangle_WithAVertexInsideACell_...`, `ShapeWithoutAnyCentreInside_...`, `RandomPolygons_TakeEveryCentre...`
- [x] CA-GEO007-1: GIVEN un centro justo en un borde izquierdo o superior THEN entra; en uno derecho o inferior, no. — `CentreOnAWestOrNorthEdge_...`, `CentreOnAVertex_...`, `ThinShape_...`
- [x] CA-GEO007-2: GIVEN formas adyacentes al azar (semilla) que comparten bordes THEN ninguna celda está en dos ni falta ninguna de la unión. — `RandomShapesSharingEdges_...`
- [x] CA-GEO007-3: la salida va ordenada por (fila, x inicial) sin solapes; forma menor que una celda sin centros dentro: lista vacía. — `Runs_...` (3), `ShapeWithoutAnyCentreInside_...`
- [x] CA-GEO007-4: menos de 3 vértices lanza `ArgumentException`; lo que cae fuera del mapa se recorta (confirmado por el usuario, 2026-12-05). — `FewerThanThreeVertices_Throw`, `WhatFallsOutsideTheMap_IsCutOff`, `ShapeWhollyOutsideTheMap_...`
- [x] Determinismo: mismo polígono desde cualquier vértice inicial y sentido, mismas celdas. — `SamePolygon_FromAnyStartAndEitherWayRound_...`
- [x] Rendimiento: lineal en filas por aristas. — por lectura del código (más la ordenación de los cruces de cada fila); `LargestMap_UnderAHugeShape_...` cubre que las filas se recortan al mapa. Sin medición de tiempo.

## Notas de implementación
- La celda de 2 m es la de ADR-0008 D1; constante de rejilla compartida, no literal repetido.
- La selección de caras o celdas de los casos de pruebas-extension que dependan de acequias queda fuera.

## Fuera de alcance
- Historia 008: celdas de una polilínea. Historia 014: caras.

## Archivos
- src/Simulation/Geometry/GridResolve.cs
- src/Simulation/Geometry/CellRowRun.cs
- tests/Simulation.Tests/Geometry/ShapeCellsTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Geometry/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test TheGrass.sln --filter FullyQualifiedName~ShapeCellsTests`, con `GridResolve.ShapeCells` solo firmada. Fallan los tests nuevos por la razón esperada:
- `Triangle_WithAVertexInsideACell_...`, `CentreOnAWestOrNorthEdge_...`, `Runs_...`: `System.NotImplementedException : The method or operation is not implemented.`
- `NegativeMapSize_Throws`: `Expected: typeof(System.ArgumentOutOfRangeException)  Actual: typeof(System.NotImplementedException)`.
**Verde final** (lo rellena /dev-story): `dotnet build` sin warnings · `dotnet format --verify-no-changes` OK · `dotnet test TheGrass.sln`: 3374 (Simulation) + 491 (Presentation), 0 fallan. En la primera pasada falló una vez `CurveModesTests.FittingACurve_DoesNotAllocate` (ajeno a esta historia); la segunda salió entera en verde.

## Desviaciones y decisiones
- Soak aplazado: no existe SimCli (respuesta del usuario).
- Manifiesto actualizado de 2026-12-03c a 2026-12-07f; las reglas de la historia no cambian. Ruta de tests corregida a `Geometry/`.
- Sin subagente programador (prompt de la sesión). `ArcSampling` y `Stroke` no hacen falta: E1 recibe un polígono. `Predicates.Locate` no sirve para el borde semiabierto; los tests lo usan como oráculo fuera del borde.
- `StepGeometry.cs` conserva su propia constante `CellSizeMm = 2000` (fuera de los reclamos): TD-182.
- El criterio de rendimiento solo está comprobado leyendo el código, sin medir tiempos: deuda de medición, TD-183.
- Incidencia aislada ajena: `CurveModesTests.FittingACurve_DoesNotAllocate` falló una vez; la sesión principal midió 0 fallos en 30 ejecuciones aisladas y 0 en 5 pasadas de la suite completa.
- Decidido (2026-12-08): `CellRowRun.LastX` va incluido en el tramo.
- Decidido (2026-12-08): el tamaño del mapa entra como `cellsX` y `cellsZ`; negativo lanza `ArgumentOutOfRangeException`, 0 da lista vacía.
- Decidido (2026-12-08): un polígono que se cruza a sí mismo usa la regla par-impar, como `Predicates.Locate`.
- Decidido (2026-12-08): dos tramos contiguos de una fila se funden en uno.

## Revisión de código
Fecha: 2026-12-08 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: GridResolve.cs, CellRowRun.cs, ShapeCellsTests.cs
1. `StepGeometry.cs:33` repite `CellSizeMm = 2000`; debe usar `GridResolve.CellSizeMm` — Consecuencia: la nota «constante compartida, no literal repetido» queda a medias y hay dos sitios para el lado de celda — Propuesta: arreglar ahora (una línea, en un commit `refactor` aparte; necesita reclamar el archivo)
2. La comprobación «al menos tres vértices» y su mensaje están en `GridResolve.ShapeCells` y en `Predicates.Locate` — Consecuencia: ninguna — Propuesta: descartar

## Dependencias
- Depende de: production/stories/geometria-compartida/historia-002-predicados-exactos.md
- Desbloquea: historia 008; comandos de zona

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. — Aplazado: no existe SimCli.
- [x] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. — N/A, no cambia lo visible.
- [x] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-08 (decisión del usuario, «Cerrar, recomendadas») · **Criterios**: 7 de 7 (rendimiento solo por lectura del código) · **Desviaciones**: soak aplazado (no existe SimCli); rendimiento sin medir (TD-183); constante de celda repetida en `StepGeometry.cs` (TD-182) · **Evidencias**: `ShapeCellsTests`; tras `git merge main`, build sin warnings, `dotnet format --verify-no-changes` OK y `dotnet test TheGrass.sln` con 3425 (Simulation) + 491 (Presentation), 0 fallan
**Revisión**: /revisar-codigo APPROVED WITH SUGGESTIONS (sugerencia 1 → TD-182; sugerencia 2 descartada) · **Captura revisada por**: N/A

## Decisiones fuera del diseño
- `CellRowRun.LastX` incluido en el tramo (`CellRowRun.cs`) · se queda, 2026-12-08
- Tamaño del mapa como `cellsX` y `cellsZ`; negativo lanza, 0 da lista vacía (`GridResolve.cs`) · se queda, 2026-12-08
- Polígono que se cruza: regla par-impar (`GridResolve.cs`) · se queda, 2026-12-08
- Tramos contiguos de una fila fundidos (`GridResolve.cs`) · se queda, 2026-12-08
