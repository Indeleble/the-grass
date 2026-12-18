# Historia 031: Topes de la captura y `Build` sin excepciones

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: En curso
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

## Dependencias
- Depende de: 030 (claves en `data/`) y 029 (en serie por `RegionMirror.cs` y `CaptureBuilder.cs`); 028.
- Desbloquea: 032, 018b-1 y 018a-1.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Solo se compara el hash del día 1 12:00.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.
