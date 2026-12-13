# Historia 018: El agua en la raíz — procesos, hash, guardado y publicador de cota

> **Épica**: montaje (`production/epics/montaje.md`)
> **Estado**: Bloqueada — faltan hidrología 016, render 021 y dos historias previas sin escribir
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: sesion/dev-montaje-018
> **Sesión**: normal
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-13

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
- [ ] CA-MON018-1: `GameSession.Build` monta `water.inputs`, `water.step` y `water.publish` en la fase 2 (`PerStep`), con las fases y aristas que declaren sus historias de hidrología (si alguna declara otra fase, manda la de hidrología y se corrige este criterio), con `CpuWaterSolver` por defecto; `SessionPorts` permite inyectar otro `IWaterSolver` (el de GPU, hidrología 029) sin escribir otro montaje.
- [ ] CA-MON018-2: la lista dorada del orden de procesos de la raíz incluye los tres, y un mundo con agua da 3 días de pasos sin excepción.
- [ ] CA-MON018-3: el estado del agua entra en el hash y en el guardado; guardar en una frontera, cargar y continuar da el mismo hash que no parar.
- [ ] CA-MON018-4: el publicador de la cota máxima por trozo (render 021) queda registrado en `PublisherRegistry`; las filas llegan también en una publicación entre pasos.
- [ ] CA-MON018-5: los parámetros del núcleo y de hidrología salen de `BaseGameContent.Load`; ningún valor en la raíz.
- [ ] CA-MON018-6: las fuentes sin sistema (tipo de año, lluvia) tienen un neutro `Absent…` en `AbsentPorts`, anotado en `AbsentSystems`.

- [ ] CA-MON018-7: la raíz entrega `HydrologyRollPurposes.TextIds` (hidrología 012) al registro de propósitos de azar; un mundo con agua sortea el pico sin error de propósito no registrado y el orden de registro no cambia el hash.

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

## Bloqueos (2026-12-13)
1. **Hidrología 016** (guardado) está «Lista», sin hacer: sin ella no hay CA-MON018-3 y la raíz rechaza el estado.
2. **Render 021** (publicador de la cota) está «Lista», y depende de render 012 y 007, sin hacer: sin ella no hay CA-MON018-4. 021 deja su registro en `GameSession` a esta historia.
3. **Parámetros del solver sin datos:** `WaterSolverParameters` pide `ManningRoughness` y `MinFlowDepthMetres` (`lamina_minima`), que no están en `data/water/core/core.jsonc`, y nada en `Content` lo construye; `Simulation` no ve `WaterCoreParameters`. `[PREGUNTA: aplicada la recomendada: historia previa (core.jsonc, core.schema.json, WaterCoreBinding.cs y un tipo de Simulation que la raíz lea); los dos valores, con revisión de balance]`
4. **Celdas de entrada y salida del río:** `RiverBoundary` exige entradas; `StaticWaterMap.Entries`/`Exits` se quedan en la generación y `InitialTerrain` no las lleva. `[PREGUNTA: aplicada la recomendada: historia previa que las añada a InitialTerrain desde TerrainHandOff; así valen al crear y al cargar sin cambiar SessionRequest]`

## Fuera de alcance
- Solver de GPU y su montaje en `Game` (hidrología 029 y 013). Humedad, acuífero y estados por celda (sus historias amplían el mismo montaje).

## Archivos
- src/Simulation/Session/SessionWater.cs (nuevo)
- src/Simulation/Session/SessionPorts.cs
- src/Simulation/Session/AbsentPorts.cs
- src/Simulation/Session/GameSession.cs
- src/Content/BaseGameContent.cs
- tests/Simulation.Tests/Session/SessionWaterTests.cs (nuevo)

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: 004, 010a; hidrología 008, 011, 012, 013, 014, 015 y 016; render-del-terreno-y-camara 021; las dos historias previas de «Bloqueos» (sin escribir).
- Desbloquea: 019, 020.
- Conflictos: `GameSession.cs`, `SessionPorts.cs` y `AbsentPorts.cs` con 011, 013, 019 y 020; no a la vez.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Sin línea base hasta 017: anotar como desviación.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.
