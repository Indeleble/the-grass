# Historia 011: Guardado por trozos editados

> **Épica**: rejilla-del-terreno (`production/epics/rejilla-del-terreno.md`)
> **Estado**: Hecha
> **Capa**: Núcleo
> **Tipo**: Integración
> **Estimación**: L
> **Rama**: sesion/r2-rejilla
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-11

## Contexto
**Especificación**: no tiene propia; `docs/40-decisiones/adr-0008-rejilla-del-terreno.md`, D10; `docs/40-decisiones/adr-0012-guardado-y-carga.md`, D1 y D5
**Pruebas**: criterios de validación de ADR-0008
**Requisitos**: TR-mapa-005 (el texto está en `docs/20-arquitectura/requisitos-tecnicos.md` y se lee al revisar)
**ADR**: ADR-0012 — Guardado y carga (estado: aprobado); ADR-0008 (aprobado)
**Resumen del ADR**: se guarda la altura completa de los trozos editados y las capas dispersas enteras; al cargar se regenera el valle y se sobrescriben esos trozos.
**Versión del ADR**: 2026-12-02
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: semilla + trozos editados enteros + capas dispersas; la lista de trozos editados se guarda y no entra en el hash.
- Prohibido: guardar la base de la columna o la referencia de F3.
- Límite: la copia para guardar solo copia, no serializa tablas grandes en el hilo de la simulación.

## Criterios de aceptación
- [x] GIVEN una rejilla editada WHEN se exporta y se importa sobre el mismo terreno inicial THEN el hash es igual que sin guardar.
- [x] GIVEN un solo trozo editado WHEN se exporta THEN solo va la altura de ese trozo; un terreno sin ediciones exporta cero trozos.
- [x] GIVEN el contenido cargado con los sustratos en otro orden WHEN se importa THEN el resultado es el mismo; un ID que falta, un índice de trozo fuera de rango o filas desordenadas lanzan `InvalidDataException`.
- [x] GIVEN una copia tomada con `CaptureForSave` WHEN la rejilla cambia después THEN la copia escribe el estado de antes.
- [x] Rendimiento: medir copia y exportación con el 5 % de los trozos editados a 4 km.

## Notas de implementación
- `ISavableState`: `ExportState` se aparta de `WriteState` porque no escribe la altura de los trozos sin editar y sí la lista de editados.
- Los derivados se reconstruyen en `RebuildDerived`, no al importar.
- El terreno inicial lo entrega quien regenera el valle (generación del mapa); en los tests, uno fijo.

## Fuera de alcance
- Filtro F y compresión (contenedor del archivo, épica de guardado), instantánea opcional de ADR-0012 D6 y la propia regeneración.

## Archivos
- src/Simulation/World/Terrain/TerrainGridSaving.cs
- src/Simulation/World/Terrain/EditedChunks.cs
- src/Simulation/World/Terrain/TerrainGridSnapshot.cs
- src/Simulation/World/Terrain/TerrainGrid.cs
- src/Simulation/World/Terrain/TerrainGridHashing.cs
- src/Simulation/World/Terrain/FillStrata.cs
- tests/Simulation.Tests/World/Terrain/TerrainSavingTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit en `tests/Simulation.Tests/World/Terrain/`, escrito antes que la implementación y en verde; `/soak-test` si cambia la simulación.
**Fallo inicial** (lo rellena /dev-story):

`dotnet test tests/Simulation.Tests/Simulation.Tests.csproj --filter FullyQualifiedName~TerrainSavingTests`, solo con firmas:
```
Con error!  - Con error: 24, Superado: 0, Total: 24
System.NotImplementedException : The method or operation is not implemented.  (ExportState, ImportState, CaptureForSave)
```
**Verde final** (lo rellena /dev-story):

`dotnet test TheGrass.sln`: Presentation 641 de 641; Simulation 5738 de 5738. `TerrainSavingTests`: 28 de 28 (los 24 del fallo inicial y 4 casos de canal mal formado). `dotnet format --verify-no-changes` sin cambios.

**Rendimiento**: 2000×2000 celdas (4 km) con el 5 % de los trozos editados, sin pila, subidas ni canales; Release, `DOTNET_TieredCompilation=0`: copia mediana 5,66 ms (presupuesto de ADR-0012 para toda la parada: ≤ 50 ms), exportación 0,33 ms, 802 907 bytes sin comprimir.

**Criterios**: mismo hash → `ExportThenImport_…`, `Import_ThenRebuild_…`; solo los trozos editados → `Export_OfUneditedTerrain_…`, `Export_OfOneEditedChunk_…`, `Export_OfRisesAndChannels_…`, `Import_ALoadedGame_…`; sustratos y datos mal formados → `Import_WithTheSubstratesInAnotherOrder_…`, `Import_AnIdThatIsMissing_…`, `Import_CorruptData_…`, `Import_AMalformedChannel_…`, `Import_AVersionItDoesNotKnow_…`; copia → `CaptureForSave_ThenAChange_…`; rendimiento → `CaptureAndExport_FivePercentOfTheChunks` (explícito).

**Decisiones propias** [PREGUNTA: aplicada la recomendada]:
1. Versión de estado 1. Formato: número de trozos; por trozo, índice y alturas; después, las mismas capas dispersas y en el mismo orden que en el hash. La tabla de contenido de los sustratos es `substrates`.
2. `ImportState` solo vale sobre la rejilla recién construida: con trozos editados, subidas o canales lanza `InvalidOperationException`.
3. La pila guardada va entera y sustituye a la del terreno inicial.
4. Un trozo queda marcado al excavar o rellenar, aunque luego vuelva a la altura generada. Subidas y canales no lo marcan.
5. `CaptureForSave` copia la altura entera, no solo la de los trozos editados: el hash del pie se calcula sobre la copia.

**Desviaciones**: soak aplazado (no existe SimCli). Archivos: 6 sin tests; `FillStrata.cs` y `TerrainGridHashing.cs` en lugar del previsto `TerrainEditor.cs`, que no cambia.

## Revisión de código
Fecha: 2026-12-11 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: TerrainGridSaving.cs, EditedChunks.cs, TerrainGridSnapshot.cs, TerrainGrid.cs, TerrainGridHashing.cs, FillStrata.cs
1. Un guardado rechazado a media importación deja la rejilla a medio cargar — Consecuencia: quien reintente sobre la misma rejilla juega con un terreno mezclado — Propuesta: deuda (disparador: primera historia que cargue un archivo de guardado; ha de descartar la rejilla y regenerar).
2. Las alturas de los trozos importados no se contrastan con la pila ni con la base — Consecuencia: ninguna con el hash del pie comprobado al cargar (ADR-0012), que es de la épica de guardado — Propuesta: descartar.

## Dependencias
- Depende de: historia 010
- Desbloquea: Ninguna

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones (aplazado mientras no exista SimCli, anotado como desviación).
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-11 · **Criterios**: 5 de 5 · **Desviaciones**: soak aplazado (no existe SimCli) · **Evidencias**: `TerrainSavingTests`, medida en Release (copia 5,66 ms); test `7b419aaf` antes que feat `4525ba05`, refactors `59324ae2` y `7e800afe` aparte; al cerrar, build completo sin warnings y `dotnet format --verify-no-changes` limpio; batería no repetida (última pasada tras integrar la ronda 2: 6096 de Simulation y 697 de Presentation en verde)
**Revisión**: autorrevisión de la sesión que implementó, APPROVED WITH SUGGESTIONS · **Captura revisada por**: N/A
**Veredicto**: COMPLETE WITH NOTES · **Deuda**: TD-391 (la sugerencia 2 se descarta); resuelta TD-347

## Decisiones fuera del diseño
- Las de «Decisiones propias», con su marca `[PREGUNTA: aplicada la recomendada]`: pendientes de que el usuario las confirme; no bloquean.
