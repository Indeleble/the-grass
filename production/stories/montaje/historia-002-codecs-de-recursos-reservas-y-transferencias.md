# Historia 002: Códecs de los comandos de recursos, reservas y transferencias

> **Épica**: montaje (`production/epics/montaje.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/r13-codecs
> **Sesión**: normal
> **Versión del manifiesto**: 2026-12-08b (no incluye ADR-0029: regenerar antes de empezar)
> **Última actualización**: 2026-12-12

## Contexto
**Especificación**: `docs/10-sistemas/produccion/recursos-y-materiales/especificacion.md` (aprobada)
**Requisitos**: TR-guardado-002
**ADR**: ADR-0029 (aprobado), D3 punto 3 y D10 historia 2; ADR-0003 (aprobado), D11; ADR-0012 (aprobado), guardado por IDs de texto
**Resumen del ADR**: un códec por tipo de comando con manejador; lo que depende del orden de carga del contenido se guarda por su ID de texto.
**Versión del ADR**: ADR-0029 2026-12-12 · ADR-0003 (nota 2026-12-08) · ADR-0012 2026-12-02
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Resuelve**: C2 (parte de recursos), TD-378
**Comprobado en el código (2026-12-12)**: once tipos con manejador: `EnterResourceCommand`, `EnterLooseResourceCommand`, `LeaveResourceCommand` (`ResourceCommands.cs`); `ReserveCommand`, `CancelReservationCommand`, `ReleaseCommitmentCommand`, `SetStorageAvailabilityCommand` (`ReservationCommands.cs`); `PickUpResourceCommand`, `DeliverResourceCommand`, `EnterTransitResourceCommand`, `RemoveStorageCommand` (`TransferCommands.cs`). `LotVariant(int ResourceId, ImmutableArray<int> Discrete, ImmutableArray<int> Continuous)` guarda enteros del orden de carga (`Lot.cs:18`). TD-408 parece resuelta (sin texto ni clases en los comandos).

## Criterios de aceptación
- [x] CA-MON002-1: GIVEN un valor de cada uno de los once tipos (con `ImmutableArray` vacío y con varios elementos, `TransferDestination` de cada clase) WHEN se escribe y se lee THEN se obtiene un valor igual. — `WriteThenRead_*` (once tipos; `Deliver` con los tres destinos; `RemoveStorage` con 0, 1 y 3 celdas)
- [x] CA-MON002-2: GIVEN una variante de lote THEN el códec escribe el ID de texto del recurso y de sus atributos, no el entero de carga; GIVEN el mismo contenido cargado en otro orden THEN se lee la misma variante (TD-378). — `Write_AVariant_WritesTheTextIdsOfTheResourceAndItsAttributes`, `WriteThenRead_WithTheContentLoadedInAnotherOrder_GivesTheSameCommand` (recurso, tipo de flujo y forma de retorno desplazados)
- [x] CA-MON002-3: vector dorado de bytes por tipo. — `Write_*_GivesTheGoldenBytes` (los once; `reserve` en el de CA-2)
- [x] CA-MON002-4: GIVEN datos corruptos (ID de texto desconocido, cantidad negativa donde no se admite, versión desconocida, lectura cortada) THEN `InvalidDataException`. — `Read_AnUnknownTextId_IsInvalidData`, `Read_AVariantThatDoesNotFitItsResource_IsInvalidData`, `Read_AQuantityNotAboveZero_IsInvalidData`, `Read_ANegativeCell_IsInvalidData`, `Read_AKindThatDoesNotExist_IsInvalidData`, `Read_AnUnknownVersion_IsInvalidData`, `Read_DataCutShortAnywhere_IsInvalidData`, `Read_WithAnyByteSpoilt_GivesACommandOrInvalidData`
- [x] CA-MON002-5: GIVEN una cola con los once manejadores y un comando pendiente de cada tipo THEN se hashea y se guarda y carga con el mismo hash. — `QueueState_WithAPendingCommandOfEachType_HashesAndLoadsWithTheSameHash`

## Notas de implementación
- Una pieza común para `LotVariant` (escritura por ID de texto con el catálogo de recursos), usada por los tres archivos de códecs.
- `[PREGUNTA: aplicada la recomendada: los códecs que escriben variantes reciben la tabla de recursos por constructor; la raíz se la pasa]`.
- Al cerrar, proponer a la principal cerrar TD-408 en el registro (no se edita aquí).

## Fuera de alcance
- Registrar los códecs en la raíz (010a). Reservas desde necesidades (012).

## Archivos
- src/Simulation/Resources/LotVariantCodec.cs (nuevo)
- src/Simulation/Resources/ResourceCommandCodecs.cs (nuevo)
- src/Simulation/Resources/ReservationCommandCodecs.cs (nuevo)
- src/Simulation/Resources/TransferCommandCodecs.cs (nuevo)
- src/Simulation/Resources/StockFlowCodec.cs (nuevo: el tipo de flujo por ID de texto)
- src/Simulation/Resources/ResourceCommandFields.cs (nuevo: cantidad, celda, enumeraciones y sumas compartidas)
- tests/Simulation.Tests/Resources/ResourceCommandCodecsTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test TheGrass.sln --filter "FullyQualifiedName~ResourceCommandCodecsTests"` — 58 de 58 con error, todos por las firmas vacías:
```
Con error ...ResourceCommandCodecsTests.Write_Enter_GivesTheGoldenBytes
Con error ...ResourceCommandCodecsTests.WriteThenRead_WithTheContentLoadedInAnotherOrder_GivesTheSameCommand
Con error ...ResourceCommandCodecsTests.QueueState_WithAPendingCommandOfEachType_HashesAndLoadsWithTheSameHash
  System.NotImplementedException : The method or operation is not implemented.   (×58)
```
**Verde final** (lo rellena /dev-story): filtro de la historia 58 de 58. Batería completa: `dotnet build` 0 advertencias, `dotnet format --verify-no-changes` OK, `dotnet test TheGrass.sln` — Presentation 1119/1119; Simulation 6646 pasan, 1 omitido, 2 fallan: `RoadMovementDataTests.Load_MudDryingDays_MustBeWhole` y `BaseData_SubstrateSurfaceFactors_AreNotRepeated`, el rojo de `4aaba6e4 test(caminos-026)` que trae `main` (ajeno).
Commits: test `5a109645` → test (corrección) `f36dd59d` → feat `6b63d034`. Sin refactor. 6 archivos de `src` (el máximo).
Corrección de un test tras el rojo: `Write_ALoadIntegerThatNamesNothing_Throws` usaba el atributo 0 de `earth` como no continuo, pero en orden ordinal es `organic_pct`, continuo; pasa a `soil` (2) y se añade el caso de continuos desordenados.

**Desviaciones**:
- Manifiesto 2026-12-08b sin regenerar con ADR-0029 (lo hace la principal): `[PREGUNTA: aplicada la recomendada: seguir con ADR-0029 D3 y D10 leídos directamente]`.
- Sin soak: no hay línea base hasta 017.
- 6 archivos de `src` en lugar de 4: `StockFlowCodec` y `ResourceCommandFields` (ver decisiones).

**Decisiones propias**:
- `[PREGUNTA: aplicada la recomendada: además de la variante, también el tipo de flujo (`StockFlowKey`, numerado según los flujos declarados) y la forma de retorno (`int? ReturnForm`, entero de carga) se escriben por ID de texto (ADR-0012)]`. Por eso la raíz (010a) debe pasar a `AddTo` el `LotVariantCodec` (tabla de recursos), un `StockFlowCodec` (`StockFlowOwners` ya cerrado) y la tabla de formas de retorno.
- Un entero de carga que no nombra nada (recurso, índice de atributo, continuos desordenados, flujo o forma) solo sale de un error de programación: al escribir lanza `InvalidOperationException` con su nombre, nunca se guarda como otra cosa. «Sin tipo» (`StockFlowKey` 0) se escribe como texto vacío.
- Al leer, la variante es estricta: los atributos discretos todos y en el orden de la definición (ordinal), los continuos ascendentes y sin repetir; si un mod añade un atributo discreto a un recurso, un guardado anterior no se lee (igual que la sección `resources`).
- Toda cantidad leída debe ser mayor que 0 (como exige la forma de cada tipo); sitios y grupos se leen tal cual (sus constructores no lanzan y la forma se comprueba al cargar la cola).
- Las enumeraciones se escriben como un byte; `TransferDestination` se escribe entero (clase, sitio y celda) sea cual sea su clase.

## Revisión de código
Fecha: 2026-12-12 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: los seis de `src/Simulation/Resources` nuevos y su test
1. La lectura estricta de la variante (y la de `ResourceState`) rechaza un guardado si el contenido cambia los atributos discretos de un recurso — Consecuencia: añadir un atributo por mod o en una versión del juego rompe partidas guardadas sin mensaje de migración — Propuesta: deuda (disparador: la primera historia de migración de guardados o de mods que cambien recursos; ADR-0012).
2. Para la principal: TD-408 está resuelta (los comandos ya no llevan texto ni clases) y TD-378 queda resuelta con esta historia; proponer cerrarlas en el registro.

### Revisión independiente (2026-12-12)
Veredicto: **CHANGES SUGGESTED** (`production/informes/revisiones/codigo-montaje-2026-12-12.md`).
- I-1: un comando que pasa la comprobación de forma puede hacer fallar el hash y el guardado. Lo corrige la [historia 021](historia-021-forma-de-los-comandos-contra-el-contenido.md).
- M-2: el formato de los IDs frente a ADR-0012 D1 y D11 queda en deuda (TD-430).
- m-1: los códecs ignoran `version` (TD-431).

## Dependencias
- Depende de: ninguna.
- Desbloquea: 010a, 015.
- En paralelo con: 001, 003, 005, 006, 009, 016.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Sin línea base hasta 017: anotar como desviación.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)
