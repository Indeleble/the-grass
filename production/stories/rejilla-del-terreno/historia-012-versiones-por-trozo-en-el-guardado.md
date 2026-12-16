# Historia 012: Las versiones por trozo se guardan

> **Épica**: rejilla-del-terreno (`production/epics/rejilla-del-terreno.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Núcleo
> **Tipo**: Integración
> **Estimación**: S
> **Rama**: main (sesión admin sin ventana)
> **Sesión**: normal
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-12

## Contexto
**Especificación**: no tiene propia; `docs/40-decisiones/adr-0008-rejilla-del-terreno.md`, D7 y D10; `docs/40-decisiones/adr-0012-guardado-y-carga.md`, D1 y D5
**Requisitos**: TR-terra-006, TR-mapa-005, TR-guardado-002
**ADR**: ADR-0008 (aprobado), D7, D10, D11; ADR-0012 (aprobado)
**Resumen del ADR**: la versión de un trozo, por grupo de capas, es el número del paso de su último cambio (D7). El guardado lleva lo que no se puede regenerar (D10).
**Versión del ADR**: 2026-12-02
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Resuelve**: CA-MON011-6 (A3 de la [revisión del cableado](../../informes/revisiones/cableado-2026-12-12.md)), que la [011 de montaje](../montaje/historia-011-crear-y-cargar-por-la-raiz.md) dejó en `Skip`
**Comprobado en el código (2026-12-12)**:
- `TerrainChangeRecorder` guarda las versiones en `_versions[grupo][trozo]` (`TerrainChangeRecorder.cs:20`); `TerrainStateView`, `TerrainStateWriter.Exported` y `ImportState` no las llevan, y `ImportState` no anota cambios. Tras cargar son 0 (en el test: 1441 sin guardar, 0 cargado).
- Las leen `TerrainPublisher` (envía los trozos cuya versión es la del paso, o todos en una publicación completa) e `ITerrainReader.ChunkVersion`. Con lo que hay hoy no se ve en pantalla; fallaría quien compare versiones a través de una carga.
- Solo los comandos de la fase 1 marcan trozos y el registrador corre el último de ella: en la frontera de paso no quedan marcas pendientes.
- `_edited` solo se marca al excavar o rellenar: subidas, canales y ocupación cambian versiones de trozos que no están «editados», así que las versiones se guardan aparte de esa lista.

## Criterios de aceptación
- [x] CA-REJ012-1 (CA-MON011-6): GIVEN un cambio de terreno antes de guardar THEN tras cargar, las versiones por trozo son las de sin guardar. `SessionContinuityTests.Load_KeepsTheChunkVersionsOfAChangeOfTheTerrain` sin `Skip`. → sin `Skip`, en verde
- [x] CA-REJ012-2: GIVEN cambios de relieve, columna, caras y ocupación en pasos y trozos distintos, uno de ellos sin excavar ni rellenar THEN exportar e importar devuelve la misma versión de cada par (trozo, grupo); los no tocados siguen en 0. → `ExportThenImport_GivesTheSameVersionOfEveryChunkAndGroup`
- [x] CA-REJ012-3: las versiones no entran en el hash: el hash de la rejilla no cambia con esta historia. → `Versions_AreSavedButDoNotEnterTheHash`
- [x] CA-REJ012-4: GIVEN una copia de `CaptureForSave` WHEN la rejilla cambia después THEN la copia escribe las versiones de antes. → `CaptureForSave_ThenAChangeOfVersions_WritesThoseOfBefore`
- [x] CA-REJ012-5: una lista mal formada (trozo o grupo fuera de rango, claves desordenadas o repetidas, versión ≤ 0) lanza `InvalidDataException`. → `Import_AMalformedListOfVersions_IsRejected`
- [x] CA-REJ012-6: tras importar, el primer paso sin cambios no marca ningún trozo. → `ExportThenImport_GivesTheSameVersionOfEveryChunkAndGroup` (paso sin cambios)

## Notas de implementación
- `[PREGUNTA: aplicada la recomendada: se guardan en la sección del terreno (versión de estado 2), solo las distintas de 0, en orden (grupo, trozo), fuera del hash como la lista de trozos editados. La alternativa, poner al cargar el paso de la cabecera a los trozos editados, no da «los mismos trozos cambiados» y no cubre subidas ni canales]`.
- `[PREGUNTA: aplicada la recomendada: ADR-0008 D10 enumera lo que exporta la rejilla y no incluye las versiones; la principal le añade una nota posterior antes de implementar]`.
- Un guardado de la versión 1 se lee sin versiones (quedan en 0); la nota de ADR-0012 del 2026-12-03 no exige compatibilidad hasta el vertical slice.
- La copia para guardar solo copia (ADR-0012 D9). Medir con `CaptureAndExport_FivePercentOfTheChunks` y anotar el coste añadido.

## Fuera de alcance
- Guardar el `TerrainChangeSet` del último paso. Las versiones de la réplica de la vista (`ViewMirror`). Las publicaciones tras cargar (011 y 011b de montaje).

## Archivos
- src/Simulation/World/Terrain/TerrainChangeRecorder.cs
- src/Simulation/World/Terrain/TerrainGridSaving.cs
- src/Simulation/World/Terrain/TerrainGridSnapshot.cs
- tests: `World/Terrain/TerrainSavingTests.cs`, `Session/SessionContinuityTests.cs`

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit antes que la implementación y en verde.
**Fallo inicial** (`dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~TerrainSavingTests|FullyQualifiedName~SessionContinuityTests"`): `Con error: 9, Superado: 36`. La rejilla rechaza la versión de estado 2, `Versions_AreSavedButDoNotEnterTheHash` ve el mismo export con y sin versiones y `Load_KeepsTheChunkVersionsOfAChangeOfTheTerrain` (ya sin `Skip`) obtiene 0.
**Verde final**: `dotnet test TheGrass.sln` (una pasada para las tres historias): Presentation 1119 pasan; Simulation 7091 pasan y 1 falla, `KeyedRandomStatisticsTests.Run_WholeBattery_FitsTheTimeBudget` (presupuesto de tiempo, ajeno a este cambio), que pasa al repetir su clase aislada (29 de 29). Build sin warnings y `dotnet format --verify-no-changes` sin cambios. Sin soak (decisión del usuario: no hay SimCli que monte por la raíz).

## Dependencias
- Depende de: 011.
- Conflictos: `SessionContinuityTests.cs` con montaje 011b.
- Desbloquea: Ninguna.

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Sin línea base hasta montaje 017: anotar como desviación.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [x] /revisar-codigo aprobado.

## Medidas
`CaptureAndExport_FivePercentOfTheChunks` (Release, 4 km, 5 % de trozos): copia 4,76 ms, exportación 2,36 ms (medianas). No se midió antes del cambio, así que el coste añadido no está separado.

## Desviaciones
- Sin soak.

## Revisión de código
Fecha: 2026-12-12 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: TerrainChangeRecorder, TerrainGridSaving, TerrainGridSnapshot. La hizo la misma sesión que implementó.
1. La rejilla lee la versión 1, pero `StateSectionSet` la rechaza antes — Consecuencia: la nota «un guardado de la versión 1 se lee» no se cumple por la carga completa — Propuesta: deuda TD-443 (disparador: vertical slice).

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)
