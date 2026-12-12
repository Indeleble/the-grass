# Historia 018: El agua en la raíz — procesos, hash, guardado y publicador de cota

> **Épica**: montaje (`production/epics/montaje.md`)
> **Estado**: Lista
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: sesion/dev-montaje-018
> **Sesión**: normal
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-12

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
- Depende de: 004, 010a; hidrología 008, 011, 012, 014, 015 y 016; render-del-terreno-y-camara 021.
- Desbloquea: 019, 020.
- Conflictos: `GameSession.cs`, `SessionPorts.cs` y `AbsentPorts.cs` con 011, 013, 019 y 020; no a la vez.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Sin línea base hasta 017: anotar como desviación.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.
