# Historia 031: Topes de la captura y `Build` sin excepciones

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Hecha (2026-12-19)
> **Capa**: Base + Presentación
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: sesion/r305-herramientas-031
> **Sesión**: Opus (toca el publicador y la raíz)
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-18

## Contexto
**Origen**: hallazgo 2 de la revisión independiente (r294).
**Especificación**: `docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md` (aprobado), regla 5
**Requisitos**: TR-trazado-010
**ADR**: ADR-0016 (aprobado) D7; ADR-0010 (aprobado) D4
**Versión del ADR**: ADR-0016 2026-12-02; ADR-0010 2026-12-01
**Ensamblado**: Simulation y Presentation · **APIs de Godot**: Ninguna
**Comprobado en el código (2026-12-18, `main` en ba1dad43)**:
- `ColumnChunkSet.Write` publica una capa por profundidad (`ColumnFillAt(depth)`) sin tope; `ColumnFillAt(depth)` suma a `FirstFillLayer` y una profundidad grande pisaría otras capas.
- `RegionMirror.Copy` lanza `InvalidOperationException` si una columna tiene más rellenos que `fillDepths` (`RegionMirror.cs:110-113`); `CaptureBuilder.Build` la evalúa dentro de `needed.Select(_replica.Take)` sin `try`, y `RoadPlanController.Ask/Confirm/CaptureOf` tampoco la recogen: sube al fotograma en cada `Frame()`.
- El único sitio que construye `TerrainPublisher` fuera de tests es `SessionProcesses.cs:40`.

## Criterios de aceptación
- [ ] CA-H031-1: `TerrainPublisher` recibe el tope `column_fills_depth_max` (030) y `ColumnChunkSet` no escribe nunca más capas de relleno que el tope, aunque una columna tenga más; `ColumnFillCount` sigue publicando el número real. — `ToolRegionColumnTests`
- [ ] CA-H031-2: `SessionProcesses` monta el publicador con el valor de `TerraformingParameters`; sin literal en el código. — test de la raíz
- [ ] CA-H031-3: la réplica se construye con el mismo tope; `RegionMirror.Take`/`Build` no lanzan nunca por profundidad: una columna con más rellenos que el tope da `CaptureOutcome(null, "…column deeper than N fills…")` con el trozo nombrado. — `CaptureBuilderTests`
- [ ] CA-H031-4: `RoadPlanController.Frame` con ese error no lanza; la vista previa muestra «validez desconocida» (QueryFailed con el motivo), nunca una evaluación con la columna truncada. — `RoadPlanControllerTests`
- [ ] CA-H031-5: `CaptureBuilder` recibe `marginChunks` y `fillDepths` de la misma tabla (los lee quien lo construye; sin valores por defecto en el código). — `CaptureBuilderTests`
- [ ] CA-H031-6: el hash de estado del día 1 12:00 sigue siendo `b8dd4e089ab7259d`.

## Archivos
Producción: 5, con tope de 5. Contados contra el código actual.
- src/Simulation/World/Terrain/ColumnChunkSet.cs (tope de capas)
- src/Simulation/World/Terrain/TerrainPublisher.cs (recibe el tope)
- src/Simulation/Session/SessionProcesses.cs (lo lee de `TerraformingParameters`)
- src/Presentation/Tools/RegionMirror.cs (`Take` informa en vez de lanzar)
- src/Presentation/Tools/CaptureBuilder.cs (`Build` devuelve el error)
- tests/Simulation.Tests/Publication/ToolRegionColumnTests.cs, tests/Presentation.Tests/Tools/CaptureBuilderTests.cs y `RoadPlanControllerTests.cs` (no cuentan)

## Fuera de alcance
`RoadPlanController` no se toca aquí (032 y 033); el montaje del valle (018b-1).
`[PREGUNTA: aplicada la recomendada — el publicador trunca las capas al tope y la réplica declara el trozo «demasiado profundo» (error de consulta) en lugar de subir el tope en silencio; si en el juego real una columna supera el tope, se sube el valor en data/, no se cambia el código]`

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Exigido**: test xUnit escrito antes que la implementación, con firmas que compilan.
**Fallo inicial**: `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~ToolRegionColumnTests"` y `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~CaptureBuilderTests|FullyQualifiedName~RoadPlanControllerTests"`:
- CA-H031-1 `ToolRegionColumnTests.Publish_AColumnWithMoreFillsThanTheCap_…`: `Assert.Empty() Failure: Collection was not empty` (la capa `ColumnFillAt(2)` se publica pese al tope 2).
- CA-H031-3 `CaptureBuilderTests.Build_AColumnDeeperThanTheReplica_…`: `System.InvalidOperationException : Chunk 0 has columns 3 fills deep; the replica holds 2.` (Build lanza en vez de devolver `CaptureOutcome`).
- CA-H031-4 `RoadPlanControllerTests.AColumnDeeperThanTheReplica_…`: la misma `InvalidOperationException` sube desde `Frame()`.
- CA-H031-2 `SessionToolRegionTests`: pasa ya en el commit de tests, porque el nuevo parámetro del constructor del publicador obliga a cablear la raíz en las firmas (no puede compilar sin ello); queda como test de regresión del cableado.

**Verde final** (commit 8fa9e09f): rápidas (`Category!=Slow`) Simulation 8598 + Presentation 1708 pasan; lentas `Publication` 1 y `Session` 30 pasan; build sin warnings; `dotnet format --verify-no-changes` OK; `comprobar-premisas.ps1` sin hallazgos. SimCli `--seed 1 --days 1` (Release, una ejecución): día 1 12:00 `b8dd4e089ab7259d` y 24:00 `85298827815ebb70`, ambos sin cambio (CA-H031-6).

## Criterios
- [x] CA-H031-1 — `ToolRegionColumnTests.Publish_AColumnWithMoreFillsThanTheCap_…`
- [x] CA-H031-2 — `SessionToolRegionTests.ARegionOfTheView_GetsItsColumnFromThePublisherOfTheRoot` (el valor sale de `TerraformingParameters`, sin literal)
- [x] CA-H031-3 — `CaptureBuilderTests.Build_AColumnDeeperThanTheReplica_…` y `Build_AColumnAsDeepAsTheReplica_IsCaptured`
- [x] CA-H031-4 — `RoadPlanControllerTests.AColumnDeeperThanTheReplica_…`
- [x] CA-H031-5 — `CaptureBuilder` ya recibía `marginChunks` y `fillDepths` sin valores por defecto; no hay cambio de código. Quien lo construye (018b-1) los lee de `TerraformingParameters`.
- [x] CA-H031-6 — SimCli, ver arriba.

## Desviaciones y decisiones
- **`required` NO aplicado** (petición de la sesión): pasar `ColumnFillsDepthMax` y `ToolRegionMarginChunks` a `required` toca `TerraformingDefinition.cs`, un 6.º archivo de producción (tope de la ficha: 5), y obliga a ajustar `TerraformingSamples.cs`, `CaptureBuilderTests.cs` y `RoadPlanControllerTests.cs`. Se para y se informa; queda para una historia pequeña aparte.
- Decisión propia: `RegionMirror.IsTooDeep(chunk)` y `FillDepths` son públicos; `Take` sigue lanzando si se le pide un trozo no llegado o demasiado profundo (contrato: `Build` pregunta antes).
- Reclamo añadido: `tests/Simulation.Tests/World/Terrain/TerrainPublisherTests.cs` (el nuevo parámetro del constructor la obliga a cambiar).
- `SessionToolRegionTests` pasa ya en el commit de tests: el cableado de la raíz no compila sin el nuevo parámetro.

## Revisión de código
Una pasada (autorrevisión, tras el filtro sin modelo: premisas sin hallazgos y batería rápida en verde). Sin defectos. Sugerencias: (1) `IsTooDeep` asigna un array por trozo en cada `Build`; no está en la ruta de cero asignaciones (`Take` ya copia) y no se optimiza; (2) pasar los dos campos de 030 a `required` (ver Desviaciones).

## Dependencias
- Depende de: 030 (claves en `data/`) y 029 (en serie por `RegionMirror.cs` y `CaptureBuilder.cs`); 028.
- Desbloquea: 032, 018b-1 y 018a-1.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Solo se compara el hash del día 1 12:00.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-19 (cierre en lote) · **Evidencias**: 2026-12-19-bateria.md (commit c0f6c8e2), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Cierre en lote del 2026-12-19, aprobado por el usuario: bateria completa PASS (22,9 min, 2026-12-19-bateria.md); 017a y 027b quedan Implementada (sin capturas / rueda no probada).
