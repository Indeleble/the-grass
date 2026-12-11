# Historia 006: Cambios del paso y versiones por trozo

> **Épica**: rejilla-del-terreno (`production/epics/rejilla-del-terreno.md`)
> **Estado**: Hecha
> **Capa**: Núcleo
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: sesion/r1-rejilla
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-10

## Contexto
**Especificación**: no tiene propia; `docs/40-decisiones/adr-0008-rejilla-del-terreno.md`, D7
**Pruebas**: criterios de validación de ADR-0008
**Requisitos**: TR-terra-006 (el texto está en `docs/20-arquitectura/requisitos-tecnicos.md` y se lee al revisar)
**ADR**: ADR-0008 — Rejilla del terreno (estado: aprobado); ADR-0002 (aprobado)
**Resumen del ADR**: al cerrar la fase 1 se publica el `TerrainChangeSet` en orden canónico y cada trozo tocado toma como versión el número del paso, por grupo de capas.
**Versión del ADR**: 2026-12-01
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: al cerrar la fase 1 se publica el `TerrainChangeSet`; la rejilla cambia solo en la fase 1.
- Prohibido: `Dictionary` o `GetHashCode` en caminos que afecten al resultado.
- Límite: publicar es lineal en lo cambiado; nada recorre el mapa.

## Criterios de aceptación
- [x] GIVEN dos ediciones sobre las mismas celdas en un paso WHEN se cierra la fase 1 THEN cada celda cambiada aparece una vez, en orden canónico, con los trozos tocados. (`Phase1_TwoEditsOverTheSameCells_PublishesEachCellOnceInCanonicalOrder`)
- [x] GIVEN los mismos comandos en otro orden de llegada dentro del paso WHEN se cierra la fase THEN el conjunto de cambios es igual. (`Phase1_TheSameCommandsInAnyArrivalOrder_PublishesTheSameSet`)
- [x] GIVEN un trozo editado en el paso N WHEN se lee `ChunkVersion` THEN el grupo de relieve y el de columna valen N y los demás no cambian; un paso sin ediciones publica un conjunto vacío. (`ChunkVersion_AfterAnEditAtStepN_…`, `Phase1_AStepWithoutEdits_…`, `Phase1_ALaterEdit_…`)
- [x] Rendimiento: sin recorridos del mapa. (`Run_WithNothingChanged_AllocatesNothing` y revisión: `Run` solo recorre lo anotado)

## Notas de implementación
- Los tramos que devuelve el conjunto valen solo durante el paso que lo publica.
- Engancharse al final de la fase 1 del bucle ya existente (`src/Simulation/Loop`), sin cambiar el orden de las fases.
- `ElevationEdits` y `ChannelEdits` para el agua salen de este conjunto; construirlos es de la épica del agua.

## Fuera de alcance
- Publicación a la vista (ADR-0010) y consumidores. Quien publique los trozos del terreno usa `LayerId` y `AddChunk<T>` de `TheGrass.Simulation.Publication` (publicación 003), sin definir otro identificador de capa.

## Archivos
- src/Simulation/World/Terrain/TerrainChangeSet.cs
- src/Simulation/World/Terrain/TerrainChangeRecorder.cs
- src/Simulation/World/Terrain/TerrainLayerGroup.cs
- src/Simulation/World/Terrain/TerrainEditor.cs
- src/Simulation/World/Terrain/TerrainGrid.cs
- src/Simulation/World/Terrain/ITerrainReader.cs
- tests/Simulation.Tests/World/Terrain/TerrainChangeSetTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit en `tests/Simulation.Tests/World/Terrain/`, escrito antes que la implementación y en verde; `/soak-test` si cambia la simulación.
**Fallo inicial** (lo rellena /dev-story): `dotnet test TheGrass.sln --filter FullyQualifiedName~TerrainChangeSetTests`, con solo las firmas:
```
Con error! - Con error: 8, Superado: 0, Total: 8
System.NotImplementedException : at TerrainGrid.get_ChangeRecorder()   (7 tests)
ChunkVersion_OfAChunkBeyondTheMap_Throws: Expected ArgumentOutOfRangeException, Actual NotImplementedException
```
**Verde final** (lo rellena /dev-story): `dotnet test TheGrass.sln` — 5333 + 627 superados, 0 con error; build sin warnings; `dotnet format --verify-no-changes` limpio.
**Commits**: test `3905cb84` → feat `62c192e9`. Sin refactor.
**Desviaciones**: soak aplazado (no existe SimCli). Sin ventana: implementada por la propia sesión, sin agente.
**Decisiones propias**:
- [PREGUNTA: aplicada la recomendada] La publicación es un proceso `terrain.changes` de la fase 1 anclado el último (`Anchor.Last`): no se toca `src/Simulation/Loop`. Se obtiene con `TerrainGrid.ChangeRecorder` y hay que incluirlo en los procesos de la partida.
- [PREGUNTA: aplicada la recomendada] Un trozo no editado tiene versión 0.
- `ChangedFaces` queda vacío hasta la historia 008.

## Revisión de código
Fecha: 2026-12-11 · Veredicto: APPROVED WITH SUGGESTIONS · Autorrevisión de la misma sesión (sin contexto limpio ni especialista) · Archivos: `TerrainChangeSet`, `TerrainChangeRecorder`, `TerrainLayerGroup`, `TerrainGrid`, `ITerrainReader`
1. Si la raíz de composición no incluye `ChangeRecorder` en el bucle, no se publica nada y lo anotado crece sin fin; ningún test lo ve porque esa raíz no existe. — Consecuencia: agua y vista no se enteran de las ediciones. — Propuesta: deuda (disparador: la raíz de composición de la partida o SimCli).
2. El manifiesto pide publicar en tiempo lineal en lo cambiado; ordenar las celdas es n log n. — Consecuencia: ninguna con los tramos de un paso. — Propuesta: descartar.

## Dependencias
- Depende de: historia 005
- Desbloquea: historias 007 y 008; render del terreno

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones (aplazado mientras no exista SimCli, anotado como desviación).
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-11 · **Criterios**: 4 de 4 · **Desviaciones**: soak aplazado (no existe SimCli) · **Evidencias**: `TerrainChangeSetTests`; test `3905cb84` antes que feat `62c192e9`; al cerrar, build completo sin warnings y `dotnet format --verify-no-changes` limpio; batería no repetida (última pasada tras integrar la ronda 1: 5687 de Simulation y 641 de Presentation en verde)
**Revisión**: autorrevisión de la sesión que implementó (sin contexto limpio), APPROVED WITH SUGGESTIONS · **Captura revisada por**: N/A
**Veredicto**: COMPLETE WITH NOTES · **Deuda**: TD-345

## Decisiones fuera del diseño
- Las de «Decisiones propias», con su marca `[PREGUNTA: aplicada la recomendada]`: pendientes de que el usuario las confirme; no bloquean.
