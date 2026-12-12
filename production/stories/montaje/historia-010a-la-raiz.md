# Historia 010a: La raíz — monta el mundo vacío, comprobaciones y lista dorada

> **Épica**: montaje (`production/epics/montaje.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: L
> **Rama**: sesion/r38-montaje
> **Sesión**: normal
> **Versión del manifiesto**: 2026-12-12b (incluye ADR-0029)
> **Última actualización**: 2026-12-12

## Contexto
**Especificación**: transversal
**Requisitos**: TR-tiempo-006, TR-partida-002, TR-ciclo-005, TR-mods-002, TR-mods-005
**ADR**: ADR-0029 (aprobado), D1, D2, D3, D4, D6, D7 y D10 historia 10 (partida en 010a, `Simulation`, y 010b, SimCli); ADR-0002, ADR-0005, ADR-0010, ADR-0021 (aprobados)
**Resumen del ADR**: `GameSession.Build(SessionRequest)` monta en el orden de D3 (contenido, azar, comandos, estado, eventos, mods, procesos, publicación, mundo, E/S) y devuelve un mundo vacío y parado en el paso 0. Falla al montar, nombrando la pieza, si falta un códec, un estado del hash no se puede guardar, falta la auditoría o el orden de procesos no vale. Solo `ModHost` en la fase 4, iniciado antes de construir el mundo, también con cero mods; sus fallos a un destino que los guarda.
**Versión del ADR**: ADR-0029 2026-12-12
**Ensamblado**: Simulation (`src/Simulation/Session/`)
**APIs de Godot**: Ninguna
**Resuelve**: C1 (parte de `Simulation`); TD-345, TD-273 (registro), M3 (comprobación), M4; criterios 2 y 3 de ADR-0029
**Comprobado en el código (2026-12-12)**: `SimulationWorld(SimulationStep, CommandCodecs, IReadOnlyList<IHashableState>)` y `SavableStates()` lanza ante un estado sin guardado (`SimulationWorld.cs:55-59`); `CommandTypeRegistry.Close()`, `EmitterTable`, `CommandQueue.RegisterHandler`; `SettlerTable` y `LifecycleSavableState` comparten `SystemId`; `TerrainChangeRecorder` es `IStepProcess` (fase 1); `ModHost` (`mods.host`) exige `Initialize` antes del primer paso (`ModHost.cs:105`); `IModFailureSink` sin implementación; `PublisherRegistry`, `TerrainPublisher`, `SettlerPublication`, `GameStatePublisher`/`GameStateChannel`. `TerrainGrid` solo se construye con un `InitialTerrain`.

## Criterios de aceptación
- [x] CA-MON010a-1: `GameSession.Build` con el contenido real (o el de prueba de los tests) y una semilla devuelve un mundo en el paso 0 que da 3 días de pasos sin excepción, con todos los manejadores y códecs de 001 y 002 registrados y la cola cerrada. — Test: `Build_ReturnsAStoppedWorld…`, `Build_ClosesTheRegistry…`, `Build_GivesEveryCommandAHandler`
- [x] CA-MON010a-2 (criterio 2 de ADR-0029): quitar un códec, registrar un estado del hash sin envoltorio de guardado (p. ej. `SettlerTable` suelta) o montar un `ResourceState` sin el proceso `resources.audit` sobre sus `Sites` hace fallar `Build` con un error que nombra la pieza (tipo de comando, `SystemId` o «conservation audit»). La auditoría en sí no puede faltar (`ResourceSites` la exige); lo que se puede olvidar es el proceso, así que la comprobación recibe la lista de procesos y se prueba con una lista sin él. — Test: `RequireCodecs_…`, `RequireSavable_…`, `RequireAudit_…` (dos)
- [x] CA-MON010a-3 (criterio 3): lista dorada del orden de procesos de la raíz real, con `resources.audit` (`ConservationCheck`) en la fase 1, `terrain.changes` último de la fase 1, `work.assign` antes de `needs.step`, `attributes.daily` antes de `lifecycle.daily`, `needs.shelter` después y `mods.host` en la fase 4; `loop.subscribers` no aparece. — Test: `ProcessOrderGoldenTests`
- [x] CA-MON010a-4: la semilla de la petición es la única que alimenta `WorldSeed`/`KeyedRandom` y el registro de propósitos: un sorteo de un propósito registrado da el mismo valor con la misma semilla y otro con una distinta, y la misma semilla, el mismo contenido y los mismos comandos dan el mismo hash tras un día con colonos creados por comando. (Revisión r36: «dos semillas, hashes distintos» no se exige aquí, porque `KeyedRandom` no tiene estado y en un día sin terreno distinto ningún sorteo tiene por qué cambiar el estado; lo comprueba 010b con el terreno generado.) — Test: `Seed_AloneDecides…`, `ADayWithSettlers_OfTheSameSeed…`
- [x] CA-MON010a-5: montar dos veces registrando sistemas en distinto orden da el mismo hash (determinismo de ADR-0029). El orden se varía por una costura interna de la raíz (p. ej. las listas de cada paso de D3 barajadas por el test), no por otro montaje. — Test: `ADayWithSettlers_RegisteredInAnotherOrder…`
- [x] CA-MON010a-6: `AbsentSystems` lista los neutros de `SessionPorts` (009) y la lista de mods cargados (vacía en el MVP); `attributes` y `work` salen de la lista según los procesos registrados (están solo si `attributes.daily` y `work.assign` son los neutros), porque `SessionPorts` no ve los procesos y los pone siempre (`SessionPorts.cs:32`); un fallo de mod de prueba queda en el destino de fallos y no se pierde. — Test: `AbsentSystems_…` (dos), `AModThatFails…`
- [x] CA-MON010a-7: se registran los estados por su envoltorio (`LifecycleSavableState`, `NeedsSavableState`), `ResourceState`, `GameStateMachine` y `DeferredDayState`; un guardado en el paso 0 se puede hacer sin error. — Test: `Build_RegistersTheStatesByTheirWrappers…`
- [x] CA-MON010a-8: GIVEN un mod de prueba (definido en el test, emite por `ModCommandBridge.Emit`) que emite `resources.enter` con un recurso inexistente y con `Continuous` sin asignar THEN el comando sale rechazado (021), el hash y el guardado de la frontera siguiente no lanzan y la partida sigue. — Test: `AModCommandThatNamesNothing…`
- [x] CA-MON010a-9 (revisión r36): `SessionRequest` lleva el contador de pasos con el que se inicia `ModHost` (0 al crear; el de la cabecera al cargar, ADR-0029 D6). Un mod de prueba que lee el reloj en su `Initialize` ve el paso 10 cuando la petición trae 10 (y 0 por defecto), y los estados del mundo construido incluyen las secciones de los mods (`ModHost.SaveSections`, que lanza si el anfitrión no está iniciado). — Test: `Build_StartsTheModsAtTheStepsOfTheRequest`

## Notas de implementación
- Partir por pasos de D3, cada uno en su archivo (riesgo previsto en el ADR). Un test puede sustituir un puerto, nunca escribir otro montaje.
- Revisión r36: para que CA-2 y CA-5 se puedan probar sin otro montaje, cada comprobación de D3 es una función interna que recibe sus listas (códecs y manejadores; estados; procesos) y `Build` solo las llama. El test pasa la lista incompleta a la función, no a `Build`.
- Revisión r36: el contador de pasos de `ModHost` va en la petición desde ya (CA-9) para que 011 no tenga que cambiar la firma de `Build`. Sin él, la carga tendría que iniciar el anfitrión fuera de la raíz o reabrir esta historia.
- `[PREGUNTA: aplicada la recomendada: como `TerrainGrid` no existe sin `InitialTerrain`, la petición trae el terreno ya construido (generado por el orquestador o leído del guardado) y el mundo es «vacío» de colonos y recursos, no de terreno. La principal debe confirmarlo frente a ADR-0029 D2]`.
- El orden de la lista `others` de `NeedsLifecycleEvents` es fijo y queda documentado en `SessionProcesses` hasta que el ADR del puente (012) dé un solo dueño a la liberación al morir.
- Los códecs y las comprobaciones de forma de recursos (021) comparten `LotVariantCodec`, `StockFlowCodec` (con `StockFlowOwners` cerrado antes del primer hash) y la tabla de formas de retorno.
- Los tests de raíz usan el contenido de prueba de `tests/` o la carpeta real con la lista de 004 si ya existe; esta historia no depende de 004.

## Fuera de alcance
- SimCli (010b). Crear con el orquestador y cargar (011). `Game` (013). Fundadores.

## Archivos
Los que se han tocado de verdad (6 fuera de los tests):
- src/Simulation/Session/GameSession.cs (nuevo; incluye `SessionRequest`, `ModFailure` y el destino de fallos: `SessionRequest.cs` y `ModFailureLog.cs` se unieron aquí para no pasar de 6)
- src/Simulation/Session/SessionCommands.cs (nuevo; paso 3 de D3)
- src/Simulation/Session/SessionStates.cs (nuevo; pasos 4 y 5)
- src/Simulation/Session/SessionProcesses.cs (nuevo; pasos 7 y 8)
- src/Simulation/Session/AbsentPorts.cs (neutros `AbsentNeedAlerts`, `AbsentNeedSupply`, `AbsentDeclineAges`)
- src/Simulation/Resources/ConservationAudit.cs (`ConservationCheck.Checks`)
- tests/Simulation.Tests/Session/{SessionFixture,GameSessionTests,ProcessOrderGoldenTests}.cs (nuevos)
- tests/Simulation.Tests/Session/AbsentPortsTests.cs (de la 009: la lista de neutros gana los tres nuevos)

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test TheGrass.sln --filter "FullyQualifiedName~GameSessionTests|FullyQualifiedName~ProcessOrderGoldenTests"`, 17 fallan y 0 pasan: 15 con `System.NotImplementedException` y 2 (`RequireCodecs…`, `RequireSavable…`) con `Expected: InvalidOperationException, Actual: NotImplementedException`.
**Verde final** (lo rellena /dev-story): 2026-12-12, `dotnet test TheGrass.sln` completo: Simulation 6937 superados, 0 fallos, 1 omitido; Presentation 1119 superados.

## Dependencias
- Depende de: 001, 002, 006, 007, 008a, 008b, 009, 016, 021.
- Desbloquea: 010b, 011, 012, 013, 014.
- En paralelo con: nada (es el cuello de botella).

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Sin línea base hasta 017: anotar como desviación.) **Desviación: sin soak.**
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [x] /revisar-codigo aprobado. (Puntos 1 y 3 resueltos por D23, 025 y 024; el 2 queda en TD-437.)

## Bloqueo para pasar a `Implementada`
`[PREGUNTA]` **El neutro de salud no cumple la regla general de ADR-0029 D7.** La raíz necesita un `IEffectiveHealthSource` (espera a atributos) y la tabla de D7 no lo nombra. `UnmountedHealth` (en `SessionStates.cs`) no se llama `Absent…` y recibe los puntos de referencia de `lifecycle.jsonc`, porque «sin salud» no se puede decir con un `Ratio` y el test de CA-MON009-2 prohíbe entradas a los `Absent…`. Los criterios de esta historia se cumplen; el ADR, en este punto, no.
- (a) **Recomendada:** admitir en D7 este neutro con su entrada (los puntos de referencia: no mueve el riesgo), renombrado a `AbsentEffectiveHealth`, y ajustar CA-MON009-2 para esa excepción. Un cambio pequeño en la raíz y en un test.
- (b) Que `IEffectiveHealthSource` pueda contestar «nada» (`Ratio?`) y `DeathRisk` lo trate como referencia. Cumple D7 sin excepción, pero toca la interfaz de salud y sus consumidores: historia aparte.

**Resuelto (2026-12-12):** el usuario eligió (a), decisión D23; aplicado en la historia 025.

## Otras decisiones pendientes de confirmar
- `[PREGUNTA: aplicada la recomendada]` `SessionRequest.DeferredDelaySteps`: la raíz pide R del agua al anfitrión porque `WaterCoreParameters` vive en `Content`. Alternativa: mover el registro a `Simulation` y quitar el campo.
- `[PREGUNTA: aplicada la recomendada]` Emisor `game.creation` para el orquestador de ADR-0024.
- `[PREGUNTA: aplicada la recomendada]` `alerts` entra en `AbsentSystems` (identificador nuevo para el glosario).
- CA-MON010a-8: «rechazado» es que `Emit` lanza `ArgumentException` (021). El mod de prueba la captura; sin capturarla, contaría como fallo del mod.

## Revisión de código
Fecha: 2026-12-12 · Veredicto: CHANGES REQUIRED (solo el punto 1, que necesita decisión del usuario) · Archivos: `Session/*`, `ConservationAudit.cs` y sus tests
1. `UnmountedHealth` no cumple la regla general de D7 — Consecuencia: el ADR y la raíz se contradicen y la historia 011+ copiaría la excepción — Propuesta: ver «Bloqueo».
2. La raíz pasa `ReasonIds` vacío a `ModHost`, porque los códigos de rechazo de cada sistema repiten los de los demás — Consecuencia: un mod que consulte el resultado de un comando rechazado falla — Propuesta: deuda (disparador: primer mod de código o aviso `mod_failure`).
3. `DieHandler`, `NeedsLifecycleEvents`, `SetWorkdayHandler` y `HealthInputs` guardan las piezas de necesidades del montaje, y la raíz llama siempre a `StartNewGame()` — Consecuencia: al cargar, escribirían en piezas viejas — Propuesta: historia 011 (cableado diferido, omitir `StartNewGame` y reiniciar la auditoría de recursos).
El constructor de `GameSession` pasa de 30 líneas: es la lista ordenada de D3 y se deja junta. `dotnet build` sin avisos y `dotnet format --verify-no-changes` en verde.
