# Historia 009: Huellas de entidades e índice por trozo

> **Épica**: rejilla-del-terreno (`production/epics/rejilla-del-terreno.md`)
> **Estado**: Hecha
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/r2-rejilla
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-11

## Contexto
**Especificación**: no tiene propia; `docs/40-decisiones/adr-0008-rejilla-del-terreno.md`, D6
**Pruebas**: criterios de validación de ADR-0008
**Requisitos**: TR-terra-002 (el texto está en `docs/20-arquitectura/requisitos-tecnicos.md` y se lee al revisar)
**ADR**: ADR-0008 — Rejilla del terreno (estado: aprobado); ADR-0006 (aprobado); ADR-0015 (aprobado)
**Resumen del ADR**: muros, acopios, edificios y obras son entidades con una huella de celdas o caras; la rejilla guarda por trozo la lista ordenada de las que lo tocan, como índice derivable.
**Versión del ADR**: 2026-12-01
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: índices derivables con test «reconstruido = incremental».
- Prohibido: meter el índice en el hash o en el guardado.
- Límite: sin impacto.

## Criterios de aceptación
- [x] GIVEN una huella que toca dos trozos WHEN se da de alta THEN la entidad aparece en las dos listas, en orden ascendente de id y sin repetir.
- [x] GIVEN esa entidad dada de baja o movida WHEN se consulta THEN desaparece de los trozos que deja.
- [x] «Reconstruido = incremental» tras altas y bajas en cualquier orden.
- [x] Una huella vacía o fuera del mapa se rechaza con `ArgumentException` [PREGUNTA: aplicada la excepción del resto del código].
- [x] Rendimiento: sin recorridos del mapa.

## Notas de implementación
- Reutilizar `Indexing.ChunkIndex<TId>` si sirve para huellas de varios trozos; si no, explicar por qué en el informe.
- El escalón vertical de tierra es una entidad de cara; la crea la terraformación.

## Fuera de alcance
- Tipos concretos de entidad y sus tablas.

## Archivos
- src/Simulation/World/Terrain/GridFootprint.cs
- src/Simulation/World/Terrain/FootprintIndex.cs
- src/Simulation/World/Terrain/TerrainGrid.cs
- src/Simulation/World/Terrain/ITerrainReader.cs
- tests/Simulation.Tests/World/Terrain/FootprintIndexTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/World/Terrain/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):

`dotnet test TheGrass.sln --filter FullyQualifiedName~FootprintIndexTests`, solo con firmas:
```
Con error!  - Con error: 11, Superado: 0, Total: 11
System.NotImplementedException : The method or operation is not implemented.  (GridFootprint.OfCells/OfFaces, FootprintIndex.Remove)
```
**Verde final** (lo rellena /dev-story):

`dotnet test TheGrass.sln`: Presentation 641 de 641; Simulation 5697 de 5698. El que falla, `KeyedRandomStatisticsTests.Run_WholeBattery_FitsTheTimeBudget`, es un presupuesto de tiempo ajeno a la historia: repetido solo, pasa. Tests de `World.` tras el refactor: 194 de 194. `dotnet format --verify-no-changes` sin cambios.

**Criterios**: dos trozos y orden → `Add_AFootprintOnTwoChunks_…`, `Add_SeveralEntities_…`; baja y movimiento → `Remove_…`, `Move_…`; reconstruido = incremental → `Rebuilt_…`; huella vacía o fuera → `Footprint_Empty_IsRejected`, `Add_AFootprintOffTheMap_…`; sin recorridos del mapa → por revisión (alta, baja y movimiento solo visitan los trozos de la huella; sin test de tiempo).

**Decisiones propias** [PREGUNTA: aplicada la recomendada]:
1. La entidad se identifica por `(Kind, Id)` (`FootprintOwner`): el id es por tabla (ADR-0006 D1). El orden es por `Kind` y luego `Id`.
2. Una cara cuenta solo para el trozo de su celda dueña, como los canales (ADR-0008 D9).
3. No se reutiliza `Indexing.ChunkIndex<TId>`: guarda cada id en un solo trozo.
4. Dar de alta dos veces, o dar de baja o mover lo que no está, lanza `InvalidOperationException`; huella vacía o fuera del mapa, `ArgumentException`.
5. Se escribe por `TerrainGrid.Footprints` (índice derivado, no pasa por `ITerrainEditor`) y se lee por `ITerrainReader.EntitiesIn`.

**Desviaciones**: soak aplazado (no existe SimCli). Archivos: 6 sin tests (los 4 previstos más `GridShape.cs` y, en el refactor, `FaceChannels.cs`).

## Revisión de código
Fecha: 2026-12-11 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: GridFootprint.cs, FootprintIndex.cs, TerrainGrid.cs, ITerrainReader.cs, GridShape.cs, FaceChannels.cs
1. `FootprintOwner.Kind` es un `byte` libre, sin registro de tipos — Consecuencia: dos sistemas que elijan el mismo número chocan en el índice — Propuesta: deuda (disparador: primera historia que dé de alta una huella).

## Dependencias
- Depende de: historia 003
- Desbloquea: edificios, acopios y obras hidráulicas

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones (aplazado mientras no exista SimCli, anotado como desviación).
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-11 · **Criterios**: 5 de 5 (el de rendimiento, comprobado por revisión, sin test de tiempo) · **Desviaciones**: soak aplazado (no existe SimCli); `GridShape.cs` y `FaceChannels.cs` fuera de la lista (6 archivos, dentro del límite) · **Evidencias**: `FootprintIndexTests`; test `af8129ce` antes que feat `54b007ee`; al cerrar, build completo sin warnings y `dotnet format --verify-no-changes` limpio; batería no repetida (última pasada tras integrar la ronda 2: 6096 de Simulation y 697 de Presentation en verde)
**Revisión**: autorrevisión de la sesión que implementó, APPROVED WITH SUGGESTIONS · **Captura revisada por**: N/A
**Veredicto**: COMPLETE WITH NOTES · **Deuda**: TD-389

## Decisiones fuera del diseño
- Las de «Decisiones propias», con su marca `[PREGUNTA: aplicada la recomendada]`: pendientes de que el usuario las confirme; no bloquean.
