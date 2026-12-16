# Historia 008: Retardo de lectura y estado exportable

> **Épica**: hidrologia (`production/epics/hidrologia.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Núcleo
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: sesion/r52-hidrologia
> **Versión del manifiesto**: 2026-12-12b (implementada con 2026-12-08b)
> **Última actualización**: 2026-12-12

## Contexto
**Condición previa: permiso del usuario** (`src/Simulation/Water/`).
**Especificación**: `docs/10-sistemas/agua/hidrologia/especificacion.md` (aprobado), regla 17
**Pruebas**: `pruebas.md` (en borrador), CA-22d (parte en memoria)
**Requisitos**: TR-agua-007, TR-agua-008
**ADR**: ADR-0001 — Método del agua (aprobado), D5, D13 (guardado)
**Resumen del ADR**: el paso k usa el resumen k − R; si no ha llegado se espera; se guardan los R resúmenes pendientes.
**Versión del ADR**: 2026-11-29 (con sus notas; R = 8)
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: la gemela aplica el mismo retardo R.
- Prohibido: usar un resumen más viejo o más nuevo.
- Límite: sin impacto esperado.

## Criterios de aceptación
- [x] El paso k pide N con el resumen del paso k − R; los pasos 0 a R − 1 usan el del estado inicial. — `EachStep_PlansWithTheSummaryOfTheStepRBefore` (R = 1, 3 y 8)
- [x] Un doble de solver que no entrega el resumen a tiempo fuerza `WaitSummary` y no cambia el resultado. — `LateSummary_IsWaitedForWhenItsTurnComes`, `SolverThatDeliversLate_GivesTheSameResult`
- [x] Exportar en una frontera de paso (estado más R resúmenes), cargar en un solver nuevo y seguir da el mismo estado que no parar. — `ExportedAtABoundaryAndLoadedInANewSolver_ContinuesAsWithoutStopping` (cortes en los pasos 0, 1, 3 y 11), con `DamBreakOfTheseTests_ChangesItsSubstepCountWithinTheDelay` como guarda de que el escenario distingue un resumen de otro

## Notas de implementación
- `WaterSimulation` es el dueño del ciclo: planifica, llama a `BeginStep`/`Advance` y publica el resumen k − R.
- Comprobado en el código (2026-12-12): `IWaterSolver` ya tiene `TryTakeSummary` y `WaitSummary`. `CpuWaterSolver.Load` borra sus resúmenes, así que los R pendientes los guarda y los exporta `WaterSimulation`, no el solver.

## Fuera de alcance
- 015: procesos del bucle. 016: formato del guardado.

## Archivos
- src/Simulation/Water/WaterSimulation.cs
- src/Simulation/Water/WaterSnapshot.cs
- tests/Simulation.Tests/Water/WaterSimulationDelayTests.cs
- `CpuWaterSolver.cs` estaba previsto y no ha hecho falta tocarlo: el retardo lo aplica `WaterSimulation`, igual para cualquier solver.

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit antes que la implementación; /soak-test si cambia la simulación.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Simulation.Tests --filter FullyQualifiedName~WaterSimulationDelayTests`, con solo las firmas:
```
System.NotImplementedException : The method or operation is not implemented.
  at TheGrass.Simulation.Water.WaterSnapshot.Initial(...)
Con error:    15, Superado:     0, Omitido:     0, Total:    15
```
**Verde final** (lo rellena /dev-story): tras el arreglo de la revisión, `dotnet build TheGrass.sln` (0 advertencias), `dotnet format --verify-no-changes` y `dotnet test TheGrass.sln`: Presentation 1119 pasan; Simulation 7071 pasan, 1 omitido, 0 fallan (17 min 19 s).

**Desviaciones**: sin `/soak-test` (aún no hay SimCli que ejecute el agua).

**Decisiones propias**:
- `WaterSnapshot` (paso siguiente, estado y R resúmenes pendientes) es lo que exporta y lo que carga `WaterSimulation`; una partida nueva sale de `WaterSnapshot.Initial`. R es el número de resúmenes pendientes, así que el guardado lo conserva (agua-nucleo §2).
- Los pasos se numeran desde 0. El resumen del estado inicial lo entrega quien crea la simulación.
- `read_delay_steps` ya está en `data/` y en `WaterCoreBinding`; quien monte la simulación (015) se lo pasa a `WaterSnapshot.Initial`.
- `WaterSimulation` recoge los resúmenes según llegan, así que la gemela ya no los acumula (deuda de la historia 004, con disparador en esta).
- No libera el solver: es de quien lo crea.

## Revisión de código
Fecha: 2026-12-12 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: WaterSimulation.cs, WaterSnapshot.cs, WaterSimulationDelayTests.cs
1. Con R = 1, un `BeginStep` a mitad de otro adelantaba el contador de lecturas antes de que `WaitSummary` lanzase — Consecuencia: la simulación no podía volver a dar un paso — Propuesta: arreglado en e5515194 (test 9490aee9).
2. `Published` es nulo tras cargar hasta el primer `BeginStep`, y el resumen que se publicó en el último paso no va en la instantánea — Consecuencia: quien lea la publicación en la fase 1 del primer paso tras cargar ve otra cosa que sin parar — Propuesta: deuda (disparador: historias 015 y 016; decidir allí si se guarda).

## Dependencias
- Depende de: production/stories/hidrologia/historia-003-planificador-de-subpasos.md; historia-005-activacion-hilos-y-reparto.md
- Desbloquea: historias 015 y 029 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)
