# Historia 018: El agua en la raíz — procesos, hash, guardado y publicador de cota

> **Épica**: montaje (`production/epics/montaje.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: sesion/r113-montaje
> **Sesión**: normal
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-14 (D79 y D90, sesión r124-gpu)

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

## D90: perfil y optimización de la gemela en el valle real (2026-12-14, sesión r124-gpu)
**Encargo**: medir dónde se va el tiempo de un día de SimCli y aplicar solo las optimizaciones que no cambian el resultado (hash idéntico). Las que cambian la física se proponen.

### Dónde se va el tiempo (sonda temporal, no commiteada; semilla 1, Release, 24 hilos)
Ventanas de 60 pasos, ms por paso de mundo. La sonda medía con cronómetro cada fase del subpaso y el tiempo de CPU de cada partición.

| Hasta el paso | Subpasos/paso | Trozos activos (de 15 625) | Caras | Aplicar | Activación | Resúmenes y fin del paso | CPU de las particiones |
|---|---|---|---|---|---|---|---|
| 60 | 197 | 96 | 83,8 | 20,6 | 6,2 | 0,5 | 830 |
| 120 | 122 | 263 | 113,8 | 25,0 | 1,4 | 0,8 | 1309 |
| 180 | 122 | 404 | 143,6 | 33,1 | 2,2 | 1,1 | 2112 |
| 240 | 140 | 562 | 208,4 | 45,2 | 3,5 | 1,6 | 3442 |

- El gemelo es el 99,7 % del paso; el resto de la raíz no se nota.
- **Caras ~80 %**, aplicar ~17 %, activación ~1 %. Resúmenes, desagüe de salidas, fuentes y foto del día: menos del 1 % entre todos. La humedad no corre (`soil_moisture` ausente).
- **Reparto entre hilos**: unas 13 veces el tiempo de pared en CPU (24 hilos lógicos): el paralelismo no es el cuello de botella.
- **Por qué crece**: el valle empieza seco y el río lo va llenando, así que los trozos activos pasan de 96 a más de 660 en 300 pasos. Los subpasos los fija la lámina más honda del mapa (120-200 por paso). En un trozo activo, la mayoría de las celdas están secas: es el bloque de 3 × 3 alrededor del agua.
- Coste por celda activa y subpaso: ~140 ns en caras; ~60 ns tras optimizar.

### Optimizaciones aplicadas (no cambian ni un bit)
1. **Película antes que flujos** (`FaceMoves`, `SurfaceFlux.IsFilm`/`MoveSheet`): la cara se descarta por película antes de leer sus cuatro flujos viejos y su resto. La prueba es entera (`profundidad ≤ FilmUnits`): la profundidad en metros crece con las unidades y `FilmUnits` se halla con la misma comparación en metros, así que la respuesta es la misma.
2. **Raíz cúbica por tabla** (`DepthCubeRoots`, nuevo): la profundidad de una cara siempre es un número entero de unidades, así que su raíz (la suma más cara de la cara: `DetMath.Pow`, que es exp(log)) se calcula una vez por profundidad y queda en una tabla de 2 MB (hasta 6,5 m; lo más hondo se calcula cada vez). Son los mismos bits; varios hilos pueden rellenar la misma entrada con el mismo valor.
3. **Sin delegado por celda**: el trozo se recorre en un bucle directo (`FaceMoves.MoveChunk`, `CpuWaterSolver.ApplyChunk`).

**Guardas**: `CpuWaterSolverGoldenTests` (hash del estado tomado *antes* de optimizar, con 1 y 4 hilos: un río, un pozo de 10 m más allá del límite de la raíz, películas y salida) y `DepthCubeRootsTests` (mismos bits que `SurfaceFlux.CubeRoot`, también más allá de la tabla).

### Antes y después (mismo equipo y misma sesión, una tras otra)
| Versión | 06:00→12:00 | 12:00→24:00 | Día entero | ms por paso | Hash 12:00 | Hash 24:00 |
|---|---|---|---|---|---|---|
| antes (`e068d202`) | 87 s | 404 s | 492 s | 455 | `f0111ffd7b28c296` | `0d59f30b7b59b9c9` |
| después (`b37fdc9a`) | 62 s | 303 s | **365 s** | **338** | `f0111ffd7b28c296` | `0d59f30b7b59b9c9` |

- ×1,35 en el día (×1,4 en la mañana, ×1,33 en la tarde); un A/B intercalado hasta las 12:00 dio 51 y 54 s frente a 84 y 83 s. Sin violaciones de conservación.
- El «antes» de hoy (492 s) es más rápido que el de D79 (596 s): el equipo tenía otra carga. Por eso se compara en la misma sesión. Una medida suelta del «después» con otra carga en el equipo dio 1770 s y se descartó.
- Por paso, a las 240: caras de 208 a 94 ms y aplicar de 45 a 26 ms. La tarde gana menos porque hay más celdas mojadas, y en esas sigue mandando la ecuación de la cara.

### Propuestas que cambian el resultado (no aplicadas; decide el usuario)
Ganancias estimadas sobre los 365 s de hoy; todas cambian el hash salvo la 1.
1. **Activar solo el vecino al que puede llegar el agua.** Hoy un trozo con agua activa sus 8 vecinos; en un periodo de 8 subpasos el agua avanza como mucho 8 celdas, así que basta con activar el lado al que esté cerca. *Ganancia*: un 25-40 % (menos trozos activos, que son casi todos celdas secas). *Pérdida*: ninguna en el resultado (los tests ya comparan lo disperso con todo activo), pero cambia la regla de `agua-nucleo.md` (aprobado: «un vecino (3 × 3)») y el solver de GPU tendría que hacer lo mismo para seguir igual que la gemela.
2. **Subpasos un 30 % más largos** (`cfl_surface_factor` de 0,7 a 1,0). *Ganancia*: ~30 %. *Pérdida*: menos margen de estabilidad. Con riadas o pendientes fuertes, el agua puede oscilar o dar picos; habría que repetir las pruebas de estabilidad (lámina plana, pico de riada).
3. **Lámina mínima más gruesa** (`min_flow_depth_m` de 0,1 a 1 mm). *Ganancia*: un 10-30 % (menos celdas mojadas y trozos activos). *Pérdida*: las láminas finas (charcos someros, el borde de una crecida, el agua que escurre por una ladera) se quedan quietas antes; se ve menos agua moviéndose y el suelo húmedo cambia.
4. **Subpasos por zona en vez de por todo el mapa.** Hoy la lámina más honda del mapa fija el paso de todo. *Ganancia*: grande donde el agua es somera, quizá un 30-50 %. *Pérdida*: es otro esquema numérico (ADR-0001 y agua-nucleo), y la conservación y el determinismo hay que demostrarlos de nuevo. Es una historia de núcleo, no un ajuste.
5. **Celdas de 4 m en vez de 2 m.** *Ganancia*: ~×8 (4 veces menos celdas y la mitad de subpasos). *Pérdida*: las acequias, los caminos y las orillas pierden el detalle que pide el diseño. No recomendada.
6. **Empezar con el agua ya asentada** (D60, generación 021). No acelera el día 1 en sí, pero evita repetir el llenado del valle en cada prueba lenta y en cada soak. Es otra historia, ya prevista.

Recomendación: la 1 (no cambia el resultado; es una enmienda pequeña de agua-nucleo y del solver de GPU) y, si no basta, medir la 2 con las pruebas de estabilidad. El camino de fondo sigue siendo el solver de GPU (hidrología 029).

## D104: la partida sin río (2026-12-14, sesión r124-gpu)
`NewGameRequest.River` (por defecto `true`). Con `false`, `SessionCreation.PortsOf` envuelve el solver (el de los puertos o el del host, D91) en `RiverlessWaterSolver` (`SessionWater.WithoutRiver`): recibe toda la entrada del paso salvo `RiverInflows`. El río se quita en el solver para que su reloj, sus picos y sus tiradas sigan igual que con río; solo falta el agua que entraría. Es lo mismo que ya hacía `DryRiverSolver` de `SessionFixture` para las pruebas que montan con `SessionRequest`.
- **Fallo inicial** (`c4bd7e4b`): 2 de 5 en rojo («Assert.Empty() Failure»: el río seguía llegando). **Verde** (`123cc094`): 6 de 6, con una lenta nueva (una hora del valle real sin río, sin una celda mojada: ~12 s con la generación). En ese commit también se corrigió la comparación del test, que comparaba las listas por referencia.
- `[PREGUNTA: aplicada la recomendada: el río apagado no se guarda; una partida cargada vuelve a tenerlo. Es una opción de pruebas y de consola, no del jugador]`
- **Pruebas lentas fuera de `Water` que no terminan por el río:** solo las de `tests/Simulation.Tests/SimCli/SimCliProcessTests.cs` (13, de 1 a 3 días cada una, a unos 6 min por día). Todas pasan por `tools/SimCli`, que no es de esta sesión: ver el informe. Las demás lentas que crean la partida real (`SessionCreationTests`, `HostedGameTests`) no avanzan pasos o avanzan uno, y las de `Session` montan con `SessionFixture.Request()`, que ya va sin río.

### Nota: `--no-river` en SimCli (2026-12-14, aprobado por el usuario)
- `SimCli --no-river` crea la partida con `NewGameRequest.River = false` y la cabecera escribe `river: off` (con río no se escribe nada). Es la sugerencia 3 de la revisión de D104. Archivos: `SimCliOptions.cs`, `Program.cs`, `RunReport.cs` y `SimCliProcessTests.cs`; las pruebas lentas van con `--no-river`.
- **Fallo inicial**: `Run_Help_PrintsEveryOptionAndSucceeds` («Not found: "--no-river"») y `Run_TwoDays_...` (SimCli rechazaba la opción y no imprimía hashes).
- **Verde**: las 27 de `Category=Slow&FullyQualifiedName~SimCli`, en **41,6 min**, y las 9 rápidas de SimCli. `Run_HashEachStep_PrintsOneHashPerStep` se lleva 36 min 41 s (calcula el hash completo en cada uno de sus 2520 pasos); las demás suman unos 5 min.

### Nota: batería completa y prueba del hash por paso (2026-12-14, D112)
- **Causa de los dos fallos de la batería completa** (`Run_FourThreads_RunsFourPartitionsAtTheSameTime` y `ThreadedRunnerWithSavesAndPublicationsBetweenSteps_GivesTheHashOfTheInlineOne`): el grupo de hilos de .NET, ocupado por las demás pruebas. No era solo de las pruebas: `Parallel.For` manda al grupo también su primera parte, y el hilo de la simulación, que no es del grupo, no puede hacerla él mismo; con el grupo ocupado, cada subpaso del agua esperaba a que el grupo tuviera un hilo libre. El juego no se colgaba para siempre (el grupo acaba creando hilos), pero se atascaba.
- **Corrección**: `PooledPartitionRunner` ya no usa `Parallel.For`: el hilo que llama toma particiones y el grupo solo le ayuda; nunca espera a que arranque un ayudante, solo a que terminen las particiones ya tomadas. Test: `Run_FromItsOwnThreadWhileThePoolIsBusy_EndsWithoutThePool`. **Fallo inicial**: `Assert.True() Failure` (la sección no terminó en 30 s con el grupo bloqueado).
- **Aislamiento de las pruebas**: las de `PooledPartitionRunnerTests` van en la colección `thread pool`, sin paralelismo (la de la barrera necesita cuatro hilos del grupo a la vez; la nueva bloquea el grupo entero). La de equivalencia lanza al anfitrión en un hilo propio (`LongRunning`), como el de Godot.
- **D112**: `Run_HashEachStep_PrintsOneHashPerStep` cubre un día (1080 pasos) y comprueba además el último hash (24:00, paso 1080). Con la de equivalencia, 15 min 4 s (antes, 36 min 41 s sola).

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

## Revisión de código (D90)
Fecha: 2026-12-14 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: DepthCubeRoots.cs (nuevo), SurfaceFlux.cs, FaceMoves.cs, CpuWaterSolver.cs y sus tests (4 de 6). Revisión ligera de la propia sesión r124-gpu, sin subagentes.
Comprobaciones: build sin warnings, `dotnet format --verify-no-changes` limpio, rápidas en verde (7353 `Simulation.Tests`, 1303 `Presentation.Tests`) y lentas de `Water` (16 de 16). SimCli: hash idéntico a las 12:00 y a las 24:00. TDD: dorado (`e068d202`, en verde antes de tocar nada: guarda de que el resultado no cambia) y tabla (`99b75d6f`, rojo con `NotImplementedException` en 7 de 7) antes que `55a04741` (tabla) y `b37fdc9a` (refactor). El refactor va en un commit aparte del cambio funcional.
1. `DepthCubeRoots` confía en que escribir un `double` es atómico (x64 y ARM64 de 64 bits) para que varios hilos rellenen la misma entrada sin cerrojo. — Consecuencia: ninguna mientras el proceso sea de 64 bits (lo exige Godot 4 mono). — Propuesta: sin acción; está explicado en la clase.
2. `MoveFace` lleva seis parámetros (umbral, 4). — Consecuencia: legibilidad. — Propuesta: excepción del bucle caliente, comentada; pasarlos a campos obligaría a que los compartieran las particiones.
3. El recorrido sin delegado de un trozo aparece dos veces (`FaceMoves.MoveChunk` y `CpuWaterSolver.ApplyChunk`), y `ChunkCells.ForEachCellOf` sigue para lo que no es caliente. — Consecuencia: una duplicación de 8 líneas. — Propuesta: sin acción salvo que aparezca un tercer bucle caliente.
4. `IsFilm` por unidades depende de que `FilmUnits` no se recorte en `int.MaxValue` (una lámina mínima de más de 53 km). — Propuesta: sin acción; el esquema de `data/` no lo admite.

## Revisión de código (D104)
Fecha: 2026-12-14 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: SessionCreation.cs, SessionWater.cs, SessionWaterCreationTests.cs (2 de 6). Revisión ligera de la propia sesión r124-gpu, sin subagentes.
Comprobaciones: build sin warnings, `dotnet format --verify-no-changes` limpio, rápidas en verde (7625 + 1303), lentas de `Session` (14 de 14) y de `Hosting` (2 de 2). TDD: `c4bd7e4b` antes que `123cc094`; en el verde se corrigió también una aserción del test (comparaba por referencia).
1. `RiverlessWaterSolver` copia la entrada campo a campo (`WaterStepInput` no es un `record`). — Consecuencia: si la entrada gana un campo, la partida sin río lo perdería sin avisar. — Propuesta: deuda (disparador: un campo nuevo en `WaterStepInput`): dar a `WaterStepInput` una copia sin el río, o un test que compare sus propiedades por reflexión.
2. `DryRiverSolver` (`tests/.../SessionFixture.cs`) es una copia de `RiverlessWaterSolver`. — Consecuencia: dos copias que pueden divergir. — Propuesta: la principal (o la próxima sesión de `Session`): `SessionFixture.Request()` con `SessionWater.WithoutRiver(new SessionPorts().WaterSolver)` y borrar `DryRiverSolver`.
3. La partida sin río da otro hash que con río, y nada en `AbsentSystems` lo dice. — Consecuencia: dos ejecuciones de SimCli no se podrían comparar sin saber cuál era. — Propuesta: SimCli lo escribe en la cabecera (ver el informe).

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)
