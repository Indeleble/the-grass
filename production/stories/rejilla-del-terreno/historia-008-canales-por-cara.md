# Historia 008: Canales por cara, ocupación y bloqueo de columna

> **Épica**: rejilla-del-terreno (`production/epics/rejilla-del-terreno.md`)
> **Estado**: Hecha
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/r1-rejilla
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-10

## Contexto
**Especificación**: no tiene propia; `docs/40-decisiones/adr-0008-rejilla-del-terreno.md`, D4 y sus notas del 2026-12-03
**Pruebas**: criterios de validación de ADR-0008
**Requisitos**: TR-ohid-001, TR-ohid-002, TR-agua-015 (el texto está en `docs/20-arquitectura/requisitos-tecnicos.md` y se lee al revisar)
**ADR**: ADR-0008 — Rejilla del terreno (estado: aprobado); ADR-0020 D1 y D2 (aprobado)
**Resumen del ADR**: los canales son filas dispersas por índice de cara; la cara con acequia ocupa la celda de menor cota y la columna bloqueada se deriva, no se guarda.
**Versión del ADR**: 2026-12-01
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: la fila de cara lleva ancho nominal (cm), solera (0,1 mm), largo (mm), apertura (milésimas) y marca de conducto; hay canal mientras existe la fila.
- Prohibido: guardar la columna bloqueada como capa.
- Límite: sin impacto.

## Criterios de aceptación
- [x] GIVEN una cara con canal puesta por el editor WHEN se lee THEN devuelve sus cinco campos, la cara entra en las caras cambiadas y quitar la fila publica un borrado. (`Apply_AChannel_IsReadWithItsFields…`, `Apply_ARemoval_…`)
- [x] GIVEN una cara con canal entre dos celdas de distinta cota WHEN se aplica THEN la ocupada es la de menor cota y, con cota igual, la de menor índice. (`Apply_AChannel_TakesUpTheLowerCell…`)
- [x] GIVEN alguna de las cuatro caras de una celda con canal WHEN se pregunta `IsColumnLocked` THEN es sí, también con apertura 0, y excavar esa celda se rechaza. (`IsColumnLocked_AChannelOnAnyOfItsFacesEvenShut_…`)
- [x] «Reconstruido = incremental» para la ocupación y el bloqueo de columna tras altas y bajas en cualquier orden. (`OccupancyAndLock_AfterAdditionsAndRemovalsInAnyOrder_…`)
- [x] Rendimiento: sin impacto esperado.

## Notas de implementación
- `ChannelEdits` va por índice de cara: (cara, ancho, solera, largo, apertura, conducto).
- El significado de la acequia (compuertas, estado de la obra) es de obras hidráulicas.

## Fuera de alcance
- Núcleo del agua y formato del búfer de la GPU.

## Archivos
- src/Simulation/World/Terrain/FaceChannelRow.cs
- src/Simulation/World/Terrain/FaceChannels.cs
- src/Simulation/World/Terrain/TerrainEdit.cs
- src/Simulation/World/Terrain/TerrainEditor.cs
- src/Simulation/World/Terrain/TerrainGrid.cs
- src/Simulation/World/Terrain/ITerrainReader.cs
- tests/Simulation.Tests/World/Terrain/FaceChannelTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/World/Terrain/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test TheGrass.sln --filter FullyQualifiedName~FaceChannelTests`, con solo las firmas:
```
Con error! - Con error: 26, Superado: 0, Total: 26
System.NotImplementedException : at TerrainEdit.ChannelPlacement(ReadOnlyMemory`1 channels)
```
**Verde final** (lo rellena /dev-story): `dotnet test TheGrass.sln` — 5373 + 627 superados, 0 con error; build sin warnings; `dotnet format --verify-no-changes` limpio.
**Commits**: test `d30e3110` → feat `72c9cbc4`. Sin refactor.
**Desviaciones**:
- Soak aplazado (no existe SimCli). Implementada por la propia sesión, sin agente.
- `FaceChannelRow` está en `FaceChannels.cs`, junto a su tabla (como `ObstacleRiseRow` y `FillStratumRow`), y no en `FaceChannelRow.cs`; además cambia `TerrainChangeRecorder.cs`, que la historia no listaba. Con archivo aparte serían 7 de producción, por encima del tope de 6: el usuario puede preferir separarlo.
**Decisiones propias**:
- [PREGUNTA: aplicada la recomendada] Bloqueada la columna, se rechazan excavar y rellenar en las dos celdas de la cara.
- [PREGUNTA: aplicada la recomendada] «Menor cota» es la de la superficie, sin la subida de obstáculos: así un pretil no cambia la celda ocupada.
- [PREGUNTA: aplicada la recomendada] Una cara del borde del mapa (sin celda al otro lado) no admite canal.
- [PREGUNTA: aplicada la recomendada] Canal mal formado: ancho 0, largo 0 o apertura mayor de 1000 (`InvalidChannel`); la solera admite cualquier entero. Quitar una cara sin canal no hace nada.
- La lectura es `TryGetChannel` (hay canal mientras existe la fila, según la nota del 2026-12-03), no `Channel` con ancho 0.

## Revisión de código
Fecha: 2026-12-11 · Veredicto: APPROVED WITH SUGGESTIONS · Autorrevisión de la misma sesión (sin contexto limpio ni especialista) · Archivos: `FaceChannels`, `TerrainEdit`, `TerrainEditor`, `TerrainGrid`, `ITerrainReader`, `TerrainChangeRecorder`
1. `InitialTerrain` no admite subidas ni canales, y el bit `ChannelCell` de la ocupación solo se deriva al editar. — Consecuencia: al cargar una partida habrá que reponer las filas por el editor o la ocupación quedará vieja. — Propuesta: deuda (disparador: la carga de la rejilla desde un guardado).
2. `TerrainGrid` queda en unas 270 líneas, cerca del umbral de 300. — Consecuencia: la siguiente capa lo pasará. — Propuesta: deuda (disparador: la próxima historia que añada estado a la rejilla).

## Dependencias
- Depende de: historia 006
- Desbloquea: historias 010 y 011; obras hidráulicas

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones (aplazado mientras no exista SimCli, anotado como desviación).
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-11 · **Criterios**: 5 de 5 · **Desviaciones**: soak aplazado (no existe SimCli); `FaceChannelRow` dentro de `FaceChannels.cs` (6 de producción) · **Evidencias**: `FaceChannelTests`; test `d30e3110` antes que feat `72c9cbc4`; al cerrar, build completo sin warnings y `dotnet format --verify-no-changes` limpio; batería no repetida (última pasada tras integrar la ronda 1: 5687 de Simulation y 641 de Presentation en verde)
**Revisión**: autorrevisión de la sesión que implementó (sin contexto limpio), APPROVED WITH SUGGESTIONS · **Captura revisada por**: N/A
**Veredicto**: COMPLETE WITH NOTES · **Deuda**: TD-347, TD-348

## Decisiones fuera del diseño
- Las de «Decisiones propias», con su marca `[PREGUNTA: aplicada la recomendada]`: pendientes de que el usuario las confirme; no bloquean.
