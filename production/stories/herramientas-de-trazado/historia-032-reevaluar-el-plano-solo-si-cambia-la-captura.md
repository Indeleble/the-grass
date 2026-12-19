# Historia 032: Reevaluar el plano solo si cambia la captura

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Hecha (2026-12-19)
> **Capa**: Presentación
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/r2xx-herramientas-032
> **Sesión**: normal
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-18

## Contexto
**Origen**: hallazgos 4, 5 y 6 de la revisión independiente (r294), todos del coste por fotograma de `RoadPlanController` y `CaptureBuilder`.
**Especificación**: `docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md` (aprobado), reglas 3 y 4 (la consulta en vivo no bloquea el fotograma)
**Requisitos**: TR-trazado-010
**ADR**: ADR-0016 (aprobado) D7; ADR-0010 (aprobado) D4
**Versión del ADR**: ADR-0016 2026-12-02; ADR-0010 2026-12-01
**Ensamblado**: Presentation (y `WorldCapture.cs` de Simulation.Preview) · **APIs de Godot**: Ninguna
**Comprobado en el código (2026-12-18, `main` en ba1dad43)**:
- (5) `RoadPlanController.PublicationApplied` pone `_stale = true` sin mirar qué cambió (`RoadPlanController.cs:81`); `Frame()` vuelve a montar la captura y a lanzar una consulta en cada fotograma con publicación, aunque no cambie nada de lo que lee el plano.
- (4) `CaptureBuilder.Declare` devuelve `current with { ToolRegionChunks = Region }` (`CaptureBuilder.cs:58`): un `ViewInterest` nuevo en cada llamada, y `PublisherRegistry.PublishBetweenSteps` compara el interés por referencia (`PublisherRegistry.cs:83`); un host que llame a `Declare` cada fotograma con el juego en pausa republica cada fotograma. El contrato de quién llama a `Declare` y cuándo queda fijado aquí: el host puede llamarlo cada fotograma.
- (6) `Declare` crea `StrokesSeen`, dos `SortedSet` y un `ImmutableArray` por llamada (`RoadPlanController.cs:98,135`; `CaptureBuilder.cs:90`); `RegionMirror.Copy` hace `.ToArray()` y el constructor de `CapturedChunk` vuelve a copiar con `CopyOf` (`WorldCapture.cs:38-47,83`): copia doble.

## Criterios de aceptación
- [ ] CA-H032-1 (hallazgo 4): `Declare` con la misma región que la anterior (elemento a elemento) devuelve la misma instancia de `ViewInterest` que recibió si ya llevaba esa región, no una nueva; con otra región, una nueva. — `CaptureBuilderTests`
- [ ] CA-H032-2 (hallazgo 4, contrato): GIVEN `Declare` llamado en cada fotograma con el plano quieto, con un `PublisherRegistry` real y el juego en pausa, THEN `PublishBetweenSteps` devuelve `false` desde el segundo fotograma. — test con `PublisherRegistry`
- [ ] CA-H032-3 (hallazgo 5): `CaptureBuilder` da una firma de la captura (`Signature`: versiones de los trozos de la región, cuáles han llegado y las referencias de la red y los encargos publicados); `RoadPlanController` solo vuelve a preguntar si la firma cambió desde la última pregunta, aunque haya publicación. — `RoadPlanControllerTests`
- [ ] CA-H032-4 (hallazgo 5): un trozo que llega después de una consulta fallida por «have not arrived» cambia la firma y provoca la nueva consulta; una publicación que no cambia nada de lo que lee el plano no lanza ninguna consulta. — `RoadPlanControllerTests`
- [ ] CA-H032-5 (hallazgo 6): `Declare` repetido con el mismo trazo no reserva memoria nueva (cota de asignaciones medida en el test, como en render 030: la cota se fija en el criterio y no en milisegundos); `Take` copia cada capa una sola vez (el constructor de `CapturedChunk` admite una capa ya poseída sin copiar). — `CaptureBuilderTests`, `WorldCaptureTests`
- [ ] CA-H032-6: el contenido de la captura es idéntico al de hoy (mismos tests de 015a/015b-3 en verde) y el hash de estado del día 1 12:00 sigue siendo `b8dd4e089ab7259d`.

## Archivos
Producción: 4, con tope de 5. Contados contra el código actual.
- src/Presentation/Tools/RoadPlanController.cs (pregunta solo si cambia la firma; sin asignaciones en `Declare`)
- src/Presentation/Tools/CaptureBuilder.cs (`Signature`, `Declare` devuelve `current` si la región es igual, región cacheada)
- src/Presentation/Tools/RegionMirror.cs (`Take` sin la primera copia)
- src/Simulation/Preview/WorldCapture.cs (`CapturedChunk` admite capas ya poseídas)
- tests/Presentation.Tests/Tools/CaptureBuilderTests.cs, `RoadPlanControllerTests.cs` y tests/Simulation.Tests/Preview/ (no cuentan)

## Fuera de alcance
Topes y errores de `Build` (031); lectores de captura (033). No se mide el objetivo de 100 ms (018b-2).
`[PREGUNTA: aplicada la recomendada — los hallazgos 4, 5 y 6 van en una sola historia (4 archivos de producción) porque comparten la caché de la región por versión del plano y la firma de la captura; si salen más de 5 archivos al implementar, se parte en 4+6 y 5]`

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Exigido**: test xUnit escrito antes que la implementación, con firmas que compilan (`Signature` devolviendo siempre una constante, `Declare` como hoy).
**Fallo inicial** (commit b6df5eee): `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~CaptureBuilderTests|FullyQualifiedName~RoadPlanControllerTests"` y `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~CaptureReadersTests"`:
- CA-H032-1 `Declare_TheSameRegionAgain_…`: `Assert.Same() Failure: Values are not the same instance`.
- CA-H032-2 `Declare_EveryFrameWithThePlanStill_PublishesBetweenStepsOnlyTheFirstTime`: `Expected: [True, False, False, False] Actual: [True, True, True, True]`.
- CA-H032-3 `Signature_ChangesWhenAChunkArrivesOrIsEdited_…`: `Assert.NotEqual() Failure: Values are equal` (la firma de relleno es constante).
- CA-H032-4 `APublicationThatChangesNothingThePlanReads_AsksNothing`: `Assert.Equal() Failure: Expected: [7] Actual: [7, 8]`. `AChunkThatArrivesAfterAFailedQuery_AsksAgain` pasa ya (se pregunta siempre): queda como test de regresión de que la firma no se come la nueva consulta.
- CA-H032-5 `Declare_TheSameStrokeAgain_ReservesNoMemory`: `Assert.Equal() Failure: Expected: 0 Actual: 64800`; `CapturedChunk_TakingOwnership_…`: `Expected: 12345 Actual: 100000` (el relleno copiaba).

**Verde final** (commit 8e564566): rápidas (`Category!=Slow`) Presentation 1730 y Simulation 8599 pasan; lentas de `Presentation` (8) y `Publication` (1) pasan, `Preview` no tiene ninguna lenta; build sin warnings; `dotnet format --verify-no-changes` OK; `comprobar-premisas.ps1` sin hallazgos. SimCli `--seed 1 --days 1` (Release, una ejecución al terminar la cadena 032+033): día 1 12:00 `b8dd4e089ab7259d` y 24:00 `85298827815ebb70`, sin cambio.

## Criterios
- [x] CA-H032-1 — `CaptureBuilderTests.Declare_TheSameRegionAgain_…`
- [x] CA-H032-2 — `CaptureBuilderTests.Declare_EveryFrameWithThePlanStill_…` (con `PublisherRegistry` real)
- [x] CA-H032-3 — `CaptureBuilderTests.Signature_…`
- [x] CA-H032-4 — `RoadPlanControllerTests.APublicationThatChangesNothingThePlanReads_AsksNothing` y `AChunkThatArrivesAfterAFailedQuery_AsksAgain`
- [x] CA-H032-5 — `CaptureBuilderTests.Declare_TheSameStrokeAgain_ReservesNoMemory` (0 bytes en 100 llamadas) y `CaptureReadersTests.CapturedChunk_TakingOwnership_…`
- [x] CA-H032-6 — los tests de 015a y 015b-3 siguen en verde; hash del día 1 sin cambio (SimCli, arriba).

## Desviaciones y decisiones
- `Declare`, `Build` y `Signature` reciben `ReadOnlySpan<int>` (no `IEnumerable<int>`) para no asignar; `CaptureBuilder` recuerda la última lista de trozos del trazo y su región, y `RoadPlanController` recuerda los trozos por versión del plano.
- `CaptureSignature` vive en `CaptureBuilder.cs` (un `record struct`; los objetos publicados se comparan por referencia). Para no pasar de 4 archivos de producción no se creó fichero propio.

## Revisión de código
Fecha: 2026-12-19 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: RoadPlanController.cs, CaptureBuilder.cs, RegionMirror.cs, WorldCapture.cs (tras el filtro sin modelo: premisas sin hallazgos y batería rápida en verde). Sin defectos.
1. Ningún test fija por separado que `RegionMirror.Take` copie cada capa una sola vez; solo se prueba que `TakingOwnership` no copia — Consecuencia: volver a `new CapturedChunk(...)` en `Take` duplicaría la copia sin que ningún test falle — Propuesta: medir con SimCli si la réplica llega a ser un punto caliente (018b-2).
2. `Build` al confirmar usa los trazos sin el que está en curso, y `Declare` los vistos: la caché de una sola entrada de `CaptureBuilder` se reemplaza al alternar — Consecuencia: una asignación puntual al confirmar, sin efecto en el fotograma — Propuesta: sin cambio.

## Dependencias
- Depende de: 031 (en serie por `RegionMirror.cs` y `CaptureBuilder.cs`), 029 y 028.
- Desbloquea: 033 (en serie por `RoadPlanController.cs`), 018b-1.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Solo se compara el hash del día 1 12:00.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-19 (cierre en lote) · **Evidencias**: 2026-12-19-bateria-b.md (commit cc04f63f), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Cierre en lote 2026-12-19: revision independiente previa APROBADA, bateria completa 2026-12-19-bateria-b PASS; sin captura ni medicion pendiente del usuario.
