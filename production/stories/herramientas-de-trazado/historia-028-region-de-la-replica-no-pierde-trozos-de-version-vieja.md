# Historia 028: La región de la réplica no pierde los trozos de versión vieja

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Hecha (2026-12-19)
> **Capa**: Presentación
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/r300-herramientas-028
> **Sesión**: Opus (réplica compartida con el valle)
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-18

## Contexto
**Origen**: hallazgo 3 de la revisión independiente de la cadena 015a → 025 (sesión r294, informe en el scratchpad de r296; hallazgo `PLAUSIBLE`, sin probar). Arreglo de la [015b-3](historia-015b-3-montar-la-captura-desde-la-replica.md). Bloquea 018b-1 y 018a-1.
**Especificación**: `docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md` (aprobado), reglas 3, 4 y 5
**Requisitos**: TR-trazado-010
**ADR**: ADR-0016 (aprobado) D7 y D8; ADR-0010 (aprobado) D4
**Versión del ADR**: ADR-0016 2026-12-02; ADR-0010 2026-12-01
**Ensamblado**: Presentation · **APIs de Godot**: Ninguna
**Comprobado en el código (2026-12-18, `main` en ba1dad43)**:
- Los trozos de la región se publican con la versión de edición del trozo (`GroundRulesChunkSet.cs:42,50`; `ColumnChunkSet.Write`, llamado desde `TerrainPublisher.PublishColumn`), que es 0 si nunca se editó.
- `ViewMirror.Apply(ChunkDeltaSet, afterStep)` descarta todo trozo con `header.Version > afterStep` falso, y `afterStep` es `_originStep` desde que llegó una `FullSnapshot` (`ViewMirror.cs:39,55`). Los trozos de región no van nunca en la instantánea (`PublicationWriter.AddRegionChunk` no escribe con `WholeLayers`), así que el filtro no les protege de nada.
- El publicador solo reenvía un trozo cuando cambia su versión o tras salir y volver a la región (`TerrainPublisher._columnSent`, `GroundRulesChunkSet`). Un trozo descartado no se reenvía: `HasArrived` no se cumple nunca y `CaptureBuilder.Build` falla siempre con «have not arrived».
- **El arreglo del informe no basta**: enviar la región con `max(versión, paso de entrada)` falla en el caso de la partida en pausa (donde el juego arranca): `PublishBetweenSteps` construye la instantánea con `OriginStep` = último paso y publica el trozo con ese mismo paso; `Version > OriginStep` sigue siendo falso. El arreglo es que las capas de región **no pasen por el filtro de origen**.

## Criterios de aceptación
- [x] CA-H028-1 (primero, confirma o descarta el hallazgo 3): GIVEN una réplica que ha recibido una `FullSnapshot` de origen en el paso 10 y una publicación del paso 12 con un trozo de región de versión 0 (nunca editado), y otro de versión 5 (editado antes del origen) WHEN se aplican THEN `HasArrived` es cierto para los dos y `Build` monta la captura. **Hallazgo confirmado: falló antes del arreglo.** — `CaptureBuilderTests.Build_RegionChunksWithAVersionAtOrBeforeTheSnapshotOrigin_HaveArrived`
- [x] CA-H028-2: GIVEN el juego en pausa en el paso 10, la instantánea de origen 10 y el trozo de región publicado en esa misma llamada a `PublishBetweenSteps` (versión ≤ 10) THEN llega a la réplica. — `CaptureBuilderTests.Build_PausedWithTheRegionPublishedInTheSameCallAsTheSnapshot_HasTheRegion` (publicaciones reales de `PublisherRegistry`; escrito tras el arreglo, no se ejecutó en rojo: con el filtro anterior, versión 10 con origen 10 se descartaba)
- [x] CA-H028-3: las capas de región se aplican siempre, sin filtro de origen; las demás capas de la réplica del valle conservan su filtro. — `ViewMirrorTests.RegionLayersAreAppliedWhateverTheirVersionButTheOthersKeepTheOriginFilter` (más `ChunksOfTheOriginStepOfTheSnapshotOrEarlierAreIgnored`, ya existente, para el relieve)
- [x] CA-H028-4: el hash de estado del día 1 12:00 no cambia: no se toca nada de Simulation (git diff solo en `src/Presentation` y `tests/Presentation.Tests`); sin SimCli, por indicación del prompt.

## Archivos
Producción: 3, con tope de 5. Contados contra el código actual.
- src/Presentation/View/MirrorLayer.cs (marca de capa de región: no filtra por origen)
- src/Presentation/View/ViewMirror.cs (aplica las capas de región sin filtro de origen)
- src/Presentation/Tools/RegionMirror.cs (crea sus capas de región con la marca)
- tests/Presentation.Tests/Tools/CaptureBuilderTests.cs y tests/Presentation.Tests/View/ViewMirrorTests.cs (no cuentan)

## Fuera de alcance
Olvidar trozos (029); topes de profundidad (031); la partida real en el valle (018b-1). No se cambia la versión con que Simulation publica la región.
`[PREGUNTA: aplicada la recomendada — el arreglo va en la réplica (la marca de región) y no en el publicador (max(versión, paso)), porque este último no cubre la pausa con instantánea del mismo paso y obligaría a tocar Simulation; si el usuario prefiere el publicador, es otra historia en Simulation]`

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Exigido**: test xUnit escrito antes que el arreglo (CA-H028-1 y 2, con firmas que compilan).
**Fallo inicial** (hallazgo 3 CONFIRMADO, no descartado):
- Comando: `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~RegionLayersAreApplied|FullyQualifiedName~AtOrBeforeTheSnapshotOrigin"`
- `CaptureBuilderTests.Build_RegionChunksWithAVersionAtOrBeforeTheSnapshotOrigin_HaveArrived` (CA-H028-1): `Assert.Null() Failure: Value is not null · Expected: null · Actual: "Chunks 5, 6 have not arrived from the publication."` (los trozos de versión 0 y 5, con origen 10).
- `ViewMirrorTests.RegionLayersAreAppliedWhateverTheirVersionButTheOthersKeepTheOriginFilter` (CA-H028-3): `Assert.Equal() Failure: Values differ · Expected: 7 · Actual: 0`.
- Firma añadida para compilar: `MirrorLayer<T>(id, chunkCount, ignoresOrigin = false)` sin comportamiento.

**Verde final**: `dotnet test TheGrass.sln --filter "Category!=Slow"` — Presentation.Tests 1696 pasan, Simulation.Tests 8587 pasan, 0 fallan; `dotnet test tests/Presentation.Tests` entero (1704, con lentas) en verde antes del último test; build sin warnings; `dotnet format --verify-no-changes` OK; `tools/comprobar-premisas.ps1` sin hallazgos.

**Decisiones propias**: el marcador es un parámetro `ignoresOrigin` (propiedad `IgnoresOrigin`) de `MirrorLayer`; en `RegionMirror` lo llevan todas las capas salvo el relieve, que viaja en la instantánea y conserva el filtro. Un `ViewMirror` aplica una capa marcada con cualquier versión.

## Revisión de código
Una pasada, tras el filtro sin modelo (premisas y batería rápida en verde). Diff de 3 archivos de producción.
- Arquitectura: solo `src/Presentation`, sin Godot ni cambios en Simulation; determinismo y datos sin cambios (no hay valores de diseño nuevos).
- Corrección: el relieve sigue filtrado por origen, y las ocho capas de columna, ocupación y cierre (todas `AddRegionChunk` en el publicador) se aplican siempre. Reaplicar un trozo de región con versión vieja sobre uno más nuevo solo ocurre si el publicador reenvía uno viejo, y no lo hace (reenvía por cambio de versión o al reentrar).
- Limpieza: un parámetro opcional con nombre y una propiedad; sin duplicación nueva. Tests con un solo motivo de fallo.
- Resultado: sin defectos ni sugerencias pendientes.

## Dependencias
- Depende de: 015b-3 y render 029 (hechas).
- Desbloquea: 029, 031 y 032 (en serie por `RegionMirror.cs`/`CaptureBuilder.cs`), 018b-1 y 018a-1.

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-19 (cierre en lote) · **Evidencias**: 2026-12-19-bateria.md (commit c0f6c8e2), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Cierre en lote del 2026-12-19, aprobado por el usuario: bateria completa PASS (22,9 min, 2026-12-19-bateria.md); 017a y 027b quedan Implementada (sin capturas / rueda no probada).
