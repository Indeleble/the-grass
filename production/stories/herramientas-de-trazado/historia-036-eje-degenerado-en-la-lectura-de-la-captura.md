# Historia 036: Eje degenerado en la lectura de la captura

> **Épica**: herramientas-de-trazado · **Capa**: Simulation (Preview) · **Tipo**: Lógica · **Tamaño**: XS · **Estado**: Hecha (2026-12-25)
> **Origen**: hallazgo medio de la sesión r312 (historia 035), registrado en `production/informes/revisiones/hallazgos-abiertos.md`.
> **Depende de**: 033 (hecha en main).

## Problema
`CaptureRoadReader.PolylineOf` (`src/Simulation/Preview/CaptureRoadReader.cs:55-72`) lee un tramo cuyo eje publicado no tiene dos puntos distintos como la recta entre sus nodos. Si los dos nodos están en el mismo sitio, `new Stroke(...)` lanza `ArgumentException` («Two consecutive points of a stroke cannot coincide»). Una captura con un tramo así rompe la consulta del plano en vez de leerse.

## Alcance
Un archivo de producción: `src/Simulation/Preview/CaptureRoadReader.cs`. Test en `tests/Simulation.Tests/Preview/CaptureReadersTests.cs`.

## Criterios de aceptación
- **CA-H036-1**: un tramo cuyos nodos `Start` y `End` coinciden y sin muestras de eje no lanza: se lee sin trazo útil, el tramo se omite de la consulta y la captura sigue siendo válida.
- **CA-H036-2**: un tramo con eje de un solo punto distinto y nodos coincidentes se trata igual (CA-H036-1).
- **CA-H036-3**: los tramos normales (eje con dos o más puntos, o nodos distintos) se leen igual que antes (test de regresión).
- **CA-H036-4**: la omisión se anota en un comentario que explique el porqué (un tramo sin longitud no tiene geometría que consultar). `[PREGUNTA: aplicada la recomendada — omitir el tramo en vez de lanzar]`

## Fallo inicial esperado
`CaptureReadersTests`: con nodos coincidentes, la aserción «no lanza» falla con `ArgumentException`.

## Evidencias
- **Fallo inicial**: `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~SectionsNear_ASectionWhoseNodesCoincide"` — `CaptureReadersTests.SectionsNear_ASectionWhoseNodesCoincideAndHasNoAxisToSpeakOf_IsLeftOut_AndNeverThrows` (axisPoints 0 y 1) falla por aserción: `Expected: [RoadSectionId { Value = 11 }]` / `Actual: [10, 11]`. La consulta aún da el tramo degenerado, cuya lectura (`Section(10)`) lanza `ArgumentException` en `new Stroke`; quien consume (`RoadPlanTopology.Near`) llama a `Section` por cada id de la consulta.

- **Verde final**: `dotnet test TheGrass.sln --filter "Category!=Slow"` — 8609 pasan, 0 fallan; Preview 34/34; build sin warnings; `dotnet format --verify-no-changes` OK; `comprobar-premisas.ps1` sin hallazgos. Sin lentas en Preview.
- **Criterios**: CA-H036-1/2 — `SectionsNear_ASectionWhoseNodesCoincide…` (axisPoints 0 y 1); CA-H036-3 — el mismo test (el tramo normal 11 se lee igual) y `Section_WithAnAxisOfLessThanTwoDistinctPoints…` y `RoadReader_*` existentes; CA-H036-4 — comentario en `SectionsNear`.
- **Decisión**: se omite en `SectionsNear`, no en `Section`, porque el único consumidor (`RoadPlanTopology.Near`) llama a `Section` por cada id de la consulta; así no asume que todo tramo tiene trazo.

## Revisión de código
Una pasada, tras el filtro sin modelo (premisas sin hallazgos, rápidas en verde). Veredicto: sin defectos.
- Un archivo de producción; sin Godot, sin azar ni valores de diseño; el hash no cambia.
- Sugerencia menor (sin acción): `Section(id)` llamado directamente con un id degenerado sigue lanzando `ArgumentException`; hoy nadie lo hace porque los ids vienen de `SectionsNear`.

## Definición de hecho
Build sin warnings y tests en verde. El historial muestra el test antes que la implementación. Cambia la simulación solo en lectura de la captura: el hash no cambia; basta el punto del día 1 12:00.

## Notas de cierre
**Cerrada**: 2026-12-25 (cierre en lote) · **Evidencias**: 2026-12-25-bateria.md (commit f39cc591), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Lista A del plan de cierre; el usuario dice Cierra (2026-12-25)
