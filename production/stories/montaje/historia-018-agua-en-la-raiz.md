# Historia 018: El agua en la raíz — procesos, hash, guardado y publicador de cota

> **Épica**: montaje (`production/epics/montaje.md`)
> **Estado**: Implementada
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: sesion/r113-montaje
> **Sesión**: normal
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-14 (D79, sesión r124-gpu)

## Contexto
**Especificación**: `docs/10-sistemas/agua/hidrologia/especificacion.md` (aprobado), regla 17 y F0; `partida/tiempo` regla 6
**Requisitos**: TR-agua-005, TR-agua-007, TR-agua-008
**ADR**: ADR-0029 (aprobado), D1, D3, D4 («entran con su épica») y D7; ADR-0001, ADR-0002, ADR-0010, ADR-0012 (aprobados)
**Resumen del ADR**: la raíz monta los procesos, el estado y el publicador de cada sistema; ningún host los registra por su cuenta.
**Versión del ADR**: ADR-0029 2026-12-12
**Ensamblado**: Simulation (`src/Simulation/Session/`), Content
**APIs de Godot**: Ninguna
**Comprobado en el código (2026-12-12, revisión r36)**: `src/Simulation/Session/` existe con `SessionPorts`, `AbsentPorts` y `AbsentProcesses` (009); `GameSession` lo crea 010a. `StepPhase` tiene `Commands = 1`, `PerStep = 2`, `Daily = 3`, `Subscribers = 4`, `ClockAndClimate = 5`, `Alerts = 6`; la publicación de ADR-0010 no es una fase de `StepPhase` (va por `PublisherRegistry`). En `src/Simulation/Water/` están `IWaterSolver`, `CpuWaterSolver`, `WaterState` y `WaterSubstepPlanner`; no hay `WaterSimulation`, procesos, guardado ni publicador (hidrología 008, 015, 016 y render 021). `WaterCoreBinding` no está en la lista de tablas de `tools/SimCli/Program.cs`.

## Criterios de aceptación
- [x] CA-MON018-1: `GameSession.Build` monta `water.inputs`, `water.step` y `water.publish` en la fase 2 (`PerStep`), con las fases y aristas que declaren sus historias de hidrología (si alguna declara otra fase, manda la de hidrología y se corrige este criterio), con `CpuWaterSolver` por defecto; `SessionPorts` permite inyectar otro `IWaterSolver` (el de GPU, hidrología 029) sin escribir otro montaje. — `Build_MountsTheWaterProcessesInTheirPhases` (más `water.cell_states` en la fase 3, de hidrología 025), `Build_MakesTheSolverThroughThePortOnTheTerrainWithTheParametersOfData`
- [x] CA-MON018-2: la lista dorada del orden de procesos de la raíz incluye los tres, y un mundo con agua da 3 días de pasos sin excepción. — `ProcessOrderGoldenTests`; `ThreeDaysWithTheWaterMounted_RunAndEvaluateTheStatesOfEachDay` (con el río que no trae agua, ver Desviaciones) y `AnHourOfTheRiver_LeavesWaterOnTheMap`
- [x] CA-MON018-3: el estado del agua entra en el hash y en el guardado; guardar en una frontera, cargar y continuar da el mismo hash que no parar. — `TheWater_IsInTheHashAndInTheSave`, `SavedAtAStepBoundaryAndLoaded_GoesOnWithTheHashOfTheGameNeverSaved`
- [x] CA-MON018-4: el publicador de la cota máxima por trozo (render 021) queda registrado en `PublisherRegistry`; las filas llegan también en una publicación entre pasos. — `AnHourOfTheRiver_PublishesTheCeilingOfTheWetChunksBetweenSteps`, `ANewGame_IsDeliveredWithTheCeilingOfTheWaterItStartsWith`, `ALoadedGame_IsDeliveredWithTheCeilingOfTheSavedOne`
- [x] CA-MON018-5: los parámetros del núcleo y de hidrología salen de `BaseGameContent.Load`; ningún valor en la raíz. — `Build_MakesTheSolverThroughThePortOnTheTerrainWithTheParametersOfData` (`BaseGameContent` ya cargaba las dos tablas: no cambia)
- [x] CA-MON018-6: las fuentes sin sistema (tipo de año, lluvia) tienen un neutro `Absent…` en `AbsentPorts`, anotado en `AbsentSystems`. — `TheNeutralsOfTheWater_SayThereIsNothing`, `AbsentSystems_NameTheClimateTheSoilMoistureAndTheWaterSourceOfNeeds`, `AbsentSystems_WithTheWaterPortsReplaced_NoLongerListThem`, `AbsentTypes_HaveNoStateNoHashAndNoInputs`

- [x] CA-MON018-7: la raíz entrega `HydrologyRollPurposes.TextIds` (hidrología 012) al registro de propósitos de azar; un mundo con agua sortea el pico sin error de propósito no registrado y el orden de registro no cambia el hash. — `ThePurposesOfHydrology_AreThoseOfTheRoot`; `ADayWithSettlers_RegisteredInAnotherOrder_GivesTheSameHash` (ya con el agua montada)

## Notas de implementación
- La cama sale de `TerrainGrid`. El asentamiento del agua al crear la partida (hidrología 009 y 010) es de `estado-de-la-partida`: aquí el agua arranca vacía o la que traiga el guardado.
- Revisión r36: `AbsentSystems` marca «water» por `IWaterSource` (el agua para beber de necesidades), no por la hidrología. Con esta historia la hidrología está montada y el puerto de necesidades sigue neutro: la cabecera seguiría diciendo «water» ausente. Se renombra la entrada para que nombre el puerto (`needs_water_source` `[PREGUNTA: aplicada la recomendada; ID nuevo, va al glosario por la principal]`) y se actualiza la lista esperada.
- Revisión r36: con el agua montada cambia el hash de SimCli a propósito; el soak se resuelve como dice 017 (lista de ausentes esperada + renovar la línea base con OK).
- El disparador de TD-422 (cruce de presupuestos del núcleo) es anterior: hidrología 003.

## Sobre main tras hidrología 015 (comprobado en el código, 2026-12-13; sustituye a lo del 12 donde difiera)
- `WaterProcesses(water, sources)` da `All` (`water.inputs`, `water.step`, `water.publish`, fase `PerStep`) y `State`: registrar los dos.
- `terrain.changes` **ya** está en `SessionProcesses.Build` (`states.Terrain.ChangeRecorder`): solo hay que pasar su `Changes` a `WaterInputSources`.
- La instantánea inicial **no** es `WaterSnapshot.Initial` (pone `NextStep` = 0): `water.step` exige `NextStep` = primer paso del mundo (`StepCount + 1`). Se construye con `new WaterSnapshot(primerPaso, estado, resumen repetido R veces)`.
- R es `read_delay_steps` de `data/`, que ya llega como `SessionRequest.DeferredDelaySteps` (al cargar, el de la cabecera). La raíz no lee `WaterCoreParameters`.
- CA-MON018-7: `HydrologyRollPurposes.TextIds` ya está en `GameSession.PurposeIds`; falta solo el test.
- Ningún `water.*` declara `Anchor.First` ni arista con los demás de la fase 2. ADR-0002 D3 pide que el agua abra la fase: comprobar el orden con `needs.step` en la lista dorada y, si no queda delante, fijarlo en `WaterProcesses.cs` (cabe en el hueco de `BaseGameContent.cs`).
- `SessionPorts` no puede llevar un `IWaterSolver` ya hecho (necesita la forma y la cama del terreno): lleva una función que lo crea. `[PREGUNTA: aplicada la recomendada]`
- El estado, los publicadores y el ausente se pueden añadir desde `GameSession` y `SessionWater`, sin tocar `SessionProcesses.cs` ni `SessionStates.cs`.
- `SessionStates.RequireSavable` rechaza `State` hasta que exista el guardado (016).

## Bloqueos: resueltos (comprobado contra main el 2026-12-13, sesión r113-montaje)
1. Hidrología 016 (guardado del agua): Implementada. `WaterProcesses.State` es `ISavableState`.
2. Render 021 (publicador de la cota): Implementada. `WaterCeilingPublisher` existe; su registro y el primer resumen pendiente tras crear o cargar son de esta historia.
3. Parámetros del solver: montaje 029, Implementada. `WaterCoreParameters` está en `TheGrass.Simulation.Content` con `MinFlowDepthMetres`; Manning es `settlement_manning_n` de hidrología.
4. Celdas del río: montaje 030, Implementada. `InitialTerrain.RiverInlets`/`RiverOutlets`.

## Sobre main tras hidrología 025 y render 021 (2026-12-13)
- `WaterProcesses` pide ahora `CellWaterStates` e `ICellMoisture`, y da un cuarto proceso, `water.cell_states` (fase 3, `DeferredDayClose`). La humedad del suelo no existe: neutro `AbsentCellMoisture` (0 %, todo lo que no tiene lámina es Seco).
- El paso diferido supone que el retardo de `DeferredDayState` es la R del agua (deuda 2 de hidrología 025): la raíz da a los dos `SessionRequest.DeferredDelaySteps`, que es `read_delay_steps` de `data/` al crear y el de la cabecera al cargar.
- La cota publicada sale de `WaterPublication.Summary`; mientras es nula (partida que no ha dado un paso), del primer resumen pendiente de la instantánea del agua.
- El orden de la fase 2 con el desempate ordinal ya deja `water.*` delante de `work.assign` y `needs.step`; lo fija la lista dorada. `WaterProcesses.cs` no cambia.
- D60 (estados de las celdas evaluados al empezar con el agua asentada): aquí el agua arranca vacía, así que evaluar al empezar no cambia nada; depende del asentamiento al crear la partida y queda pendiente en `production/stories/generacion-del-mapa/historia-021-asentamiento-del-agua.md`.

## D79: la gemela con todos los núcleos (2026-12-14, sesión r124-gpu)
**Decisión del usuario (D79)**: la gemela de CPU se calcula por defecto con todos los núcleos en la raíz; el resultado no depende de los hilos (ADR-0002 D6). Resuelve la sugerencia 1 de la revisión sin tocar `tools/`.
- `SessionWater.CpuSolver` da a `CpuWaterSolver` un `PooledPartitionRunner` (nuevo, `src/Simulation/Water/`) con `Environment.ProcessorCount` hilos como mucho, sobre el grupo de hilos de .NET (`Parallel.For`). No usa `PartitionRunner`: este crea hilos propios que solo se liberan con `Dispose`, y nadie libera el solver de una partida (sugerencia 2); cada partida de los tests dejaría hilos colgados. `[PREGUNTA: aplicada la recomendada]`
- Mismo contrato que `IPartitionRunner`: todas las particiones corren y se lanza la excepción de la de índice menor.
- Tests: `TheCpuTwin_ComputesWithEveryCore`, `AnHourOfTheRiver_WithEveryCoreOrOne_GivesTheSameHash` (lenta: una hora de río con todos los núcleos y con un hilo, mismo hash total) y `PooledPartitionRunnerTests` (todas una vez, cuatro a la vez, la excepción de la menor, argumentos).
- **Fallo inicial** (commit `cdb24204`, firmas que lanzan `NotImplementedException`): 8 con error de 24 en `PooledPartitionRunnerTests` y `SessionWaterTests`, todos por `NotImplementedException`. El de hash pasaba ya (la raíz aún usaba un hilo): es la guarda de D6.
- **Verde** (commit `5270c932`): rápidas 7344 (`Simulation.Tests`) y 1303 (`Presentation.Tests`); lentas de `Session` y `Water`, 29 de 29; build sin warnings; `dotnet format` limpio.

### Medida: un día del valle real en SimCli (2026-12-14)
`dotnet run -c Release --no-build --project tools/SimCli -- --seed 1 --days 1`, compilado antes en Release, sin nada más en marcha; equipo con 24 procesadores lógicos. Un hilo se fuerza con `DOTNET_PROCESSOR_COUNT=1` (cambia `Environment.ProcessorCount`; `tools/` no se toca). La partida empieza a las 06:00: el día son 1080 pasos.

| Hilos | Creación | 06:00→12:00 (360 pasos) | 12:00→24:00 (720 pasos) | Día entero | ms por paso |
|---|---|---|---|---|---|
| 24 | 4,3 s | 104 s (289 ms/paso) | 492 s (683 ms/paso) | **596 s (9 min 56 s)** | 552 |
| 1 | ~11 s | 741 s (2058 ms/paso) | no llegó: cortado a los 20 min | >20 min (≈70 min si sigue la proporción) | — |

- Hash a las 12:00 igual con 1 y con 24 hilos (`f0111ffd7b28c296`): D6 se cumple también en el valle real. Hash del día con 24 hilos: `0d59f30b7b59b9c9` (paso 1080); sin violaciones de conservación.
- Todos los núcleos dan ×7,1 en la primera media jornada. El coste crece con el agua del río (la segunda mitad cuesta 2,4 veces más por paso).
- Consecuencia: un día de SimCli sigue costando ~10 min; las lentas de `SimCli` (unos 20 días) serían más de 3 horas y el soak de 30 días, unas 5. Lo decide la principal (sugerencia 1, opción (b): perfil del gemelo sobre el valle).

## Fuera de alcance
- Solver de GPU y su montaje en `Game` (hidrología 029 y 013). Humedad, acuífero y estados por celda (sus historias amplían el mismo montaje).

## Archivos
- src/Simulation/Session/SessionWater.cs (nuevo)
- src/Simulation/Session/SessionPorts.cs
- src/Simulation/Session/AbsentPorts.cs
- src/Simulation/Session/GameSession.cs
- tests/Simulation.Tests/Session/SessionWaterTests.cs (nuevo), SessionFixture.cs, ProcessOrderGoldenTests.cs, GameSessionTests.cs, AbsentPortsTests.cs

4 archivos de 6, sin contar los de test. `BaseGameContent.cs` y `WaterProcesses.cs` no cambian.

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial**: con firmas vacías (`SessionWater.CpuSolver`, `GameSession.Water` y los tres neutros lanzan `NotImplementedException`), `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~Session.SessionWaterTests|FullyQualifiedName~Session.ProcessOrderGoldenTests|FullyQualifiedName~Session.AbsentPortsTests|FullyQualifiedName~Session.GameSessionTests"`: 14 con error de 49. `SessionWaterTests`: `NotImplementedException` (tres días con el río, cota entre pasos, neutros), `Assert.Single() Failure: The collection was empty` (el puerto del solver no se usa), `Assert.Contains() Failure` (agua fuera del hash y del guardado; `climate`, `soil_moisture`, `needs_water_source` sin anotar), `Assert.NotEmpty() Failure` (cota tras cargar), `Collections differ` (procesos del agua). Listas doradas de orden, estados y ausentes: `Collections differ`. Pasan ya, sin cambio de código, los que lo cubren desde antes: propósitos de hidrología en la raíz (CA-MON018-7, nota del 13) y la partida nueva sin agua.
El commit `7a795343` ajusta los tests tras el rojo: el río de `data/` cuesta unos 100 s por día de juego en el mapa de 32×32, así que los del agua corren una hora de juego con el río (lentos) y el resto de la raíz usa un río que no trae agua (`DryRiverSolver` del fixture).
**Verde final**: commit `11b75b2e`. Rápidas (`Category!=Slow`): 7228 (`Simulation.Tests`) y 1259 (`Presentation.Tests`) en verde; lentas de `Session`: 12 de 12. Build sin warnings y `dotnet format --verify-no-changes` limpio. `data/` no cambia: no tocaba pasar las lentas de `Content` ni de `SimCli`.

## Desviaciones
- **SimCli con agua no termina un día en un tiempo razonable.** `dotnet run --project tools/SimCli -- --seed 1 --days 1` llevaba 30 min de CPU sin acabar el primer día y lo paré: el gemelo de CPU con un hilo (`PartitionRunner(1)`) sobre el valle real y el río de `data/`. Las lentas de `SimCli` (unos 20 días en total) quedan inviables; no se han pasado (no tocaba: `data/` no cambia) y no hay hash de SimCli que anotar. Lo decide la principal (ver Revisión, 1).
- CA-MON018-2 «3 días con agua»: los tres días corren con todos los procesos del agua, incluido el paso diferido, pero con el río sin agua; el río real se prueba una hora de juego. Con el río real serían unos 5 min.
- Soak: sin línea base del agua; no se renueva ninguna (prompt). La lista de ausentes de `tests/Simulation.Tests/soak/baseline-s1-d30.json` sigue diciendo «water»: cambia a `climate`, `needs_water_source` y `soil_moisture` cuando se renueve.

## Decisiones propias
- (Sustituida por D79, ver arriba.) Solver por defecto: el gemelo de CPU con un hilo; un host que quiera más da su propio `WaterSolverFactory` (el resultado no depende de los hilos, ADR-0002 D6). `[PREGUNTA: aplicada la recomendada]` `SessionWater.CpuSolver`.
- Neutros nuevos: `AbsentRain` (nunca llueve), `AbsentYearType` (año normal) y `AbsentCellMoisture` (0 %). IDs nuevos de `AbsentSystems`: `climate` (lluvia o tipo de año neutros; el tipo de año es del clima `[PREGUNTA: aplicada la recomendada]`), `soil_moisture` y `needs_water_source` (sustituye a «water»). Van al glosario por la principal.
- La instantánea inicial: agua vacía, `NextStep` = `CompletedSteps + 1` y R = `DeferredDelaySteps` copias del resumen del agua vacía, con el paso `CompletedSteps`.
- La cota antes del primer paso sale de `WaterSimulation.Export().PendingSummaries[0]` (copia el estado; solo mientras `Publication.Summary` es nulo).
- Fixture de la raíz: río de una celda de entrada en la esquina con dos salidas al lado, para que el agua quede en un trozo.

## Dependencias
- Depende de: 004, 010a; hidrología 008, 011, 012, 014, 015, 016 y 025; render-del-terreno-y-camara 021; montaje 029 y 030 (todas implementadas).
- Desbloquea: 019, 020.
- Conflictos: `GameSession.cs`, `SessionPorts.cs` y `AbsentPorts.cs` con 011, 013, 019 y 020; no a la vez.

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Sin línea base hasta 017: anotar como desviación.) Además, SimCli con agua no acaba un día: ver Desviaciones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [x] /revisar-codigo aprobado (con sugerencias).

## Revisión de código
Fecha: 2026-12-13 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: SessionWater.cs, SessionPorts.cs, AbsentPorts.cs, GameSession.cs y sus tests
Arquitectura, determinismo y datos sin defectos: ningún valor de diseño en la raíz, la misma R para el agua y el paso diferido, el orden de la fase 2 fijado por la lista dorada, el estado del agua en el hash y en el guardado. Sugerencias:
1. **Coste del agua en SimCli** (bloquea la medición, no el código). Con el gemelo de un hilo, un día del valle real pasa de 30 min. — Consecuencia: SimCli, sus pruebas lentas y el soak dejan de ser utilizables. — Propuesta: la principal decide entre (a) que SimCli dé su `WaterSolverFactory` con `PartitionRunner` de varios hilos (`tools/SimCli`, una historia pequeña) y medir; (b) una historia de rendimiento del gemelo sobre el valle (perfil con /perf-profile); (c) una opción de SimCli sin río. Recomendada: (a) y medir; si no basta, (b).
2. **Nadie libera el solver.** `GameSession` no es `IDisposable`; el gemelo no tiene nada que liberar, el de GPU sí. — Propuesta: deuda (disparador: hidrología 029 o 013, el montaje del solver de GPU).
3. El constructor de `GameSession` pasa de las 30 líneas (ya lo hacía): los pasos 1 a 10 de ADR-0029 D3 en orden. Excepción justificada; si crece más, extraer los pasos 7 y 8.
4. La cota antes del primer paso exporta el estado entero (`Export`). Solo ocurre al entregar una partida que no ha dado un paso. Sin acción.

## Revisión de código (D79)
Fecha: 2026-12-14 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: PooledPartitionRunner.cs, SessionWater.cs y sus tests (revisión ligera de la propia sesión r124-gpu)
Comprobaciones: build sin warnings, `dotnet format` limpio, rápidas y lentas de `Session` y `Water` en verde (la batería completa es de la principal). ADR-0002 D6 y manifiesto (`IPartitionRunner`; `Parallel.For` sin estado por hilo): cumple. TDD: test (`cdb24204`) antes que la implementación (`5270c932`).
1. El primer `Run` creaba un cierre y un array por sección, y el gemelo promete que un subpaso no reserva memoria propia. — Consecuencia: basura en cada subpaso del valle. — Propuesta: arreglado en `5080761d` (delegado cacheado, fallo por campos con cerrojo).
2. `Parallel.For` comparte el grupo de hilos con el resto del proceso: en `Game`, la creación del valle (`Task.Run`) y la gemela compiten por él. — Consecuencia: ninguna en el resultado (D6); quizá en el tiempo. — Propuesta: medir con la partida en marcha (029e mide el paso).
3. El coste del gemelo sobre el valle sigue en ~10 min por día con 24 hilos (ver la medida). — Consecuencia: SimCli, sus lentas y el soak siguen sin ser utilizables. — Propuesta: la principal decide la opción (b) de la sugerencia 1 (perfil del gemelo).
