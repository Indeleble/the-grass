# Historia 022: Calendario de subpasos de humedad

> **Épica**: hidrologia (`production/epics/hidrologia.md`)
> **Estado**: En curso
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/r247-hidrologia-022
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-17

## Contexto
**Condición previa: concedido** (`src/Simulation/Water/`; permiso del usuario, D128, 2026-12-17, «doy permisos»).
**Especificación**: `docs/10-sistemas/agua/hidrologia/especificacion.md` (aprobado), F0
**Pruebas**: `pruebas.md` (en borrador), CA-41
**Requisitos**: TR-agua-017
**ADR**: ADR-0013 — Humedad y acuífero (aprobado), D2
**Resumen del ADR**: N = ⌈4 × `factor_calendario`⌉ subpasos repartidos en los 1.440 pasos, como mucho uno por paso; el último corre en p − R_h.
**Versión del ADR**: 2026-12-01
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: función pura del número de paso y los parámetros.
- Prohibido: reloj, velocidad o llegada de lecturas.
- Límite: un subpaso por paso como mucho.

## Criterios de aceptación
- [ ] CA-41: 25 subpasos con factor 6,0875, uniformes; el último en p − R_h.
- [ ] Cada subpaso lleva el Δt transcurrido desde el anterior; el primer día parcial suma exactamente (24 − `hora_inicio_h`) / 24 del día.
- [ ] Un parámetro que no permita un subpaso por paso (N > 1.440 − R_h) lanza al construir.

## Notas de implementación
- El planificador solo dice cuándo y con qué Δt; quien ejecuta es la gemela (018–021) en su integración posterior con `IWaterSolver` (032a), y quien lo llama en la partida es la 033a.
- Esta historia **no añade ningún campo a `WaterStepInput`**: lo añade la 032a. `RiverlessWaterSolver` copia hoy los campos uno a uno (`src/Simulation/Session/SessionWater.cs:114-124`), así que un campo añadido aquí se perdería sin avisar en las partidas sin río.

## Fuera de alcance
- Meter el subpaso en la entrada del paso y ejecutarlo (032a) o llamarlo desde la partida (033a). La foto de H (034a, 034b).

## Archivos
- src/Simulation/Water/SoilSubstepPlanner.cs
- tests/Simulation.Tests/Water/SoilSubstepPlannerTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~SoilSubstepPlannerTests"`, con firmas que compilan y sin comportamiento: 23 fallan, 0 pasan. Aserciones:
- `TheLastSubstepRunsTheLeadStepsBeforeTheLastStepOfTheDay(day: 61)`: `Assert.Equal() Failure: Values differ — Expected: 88900, Actual: 0`
- `TheNaturalDaysInQ16DoNotDriftFromTheExactTotal`: `Assert.Equal() Failure: Values differ — Expected: 299213, Actual: 0`
- `AsManySubstepsAsStepsLeftByTheLeadIsAccepted`: `Assert.Equal() Failure: Values differ — Expected: 1420, Actual: 0`
- `MoreSubstepsThanStepsLeftByTheLeadIsRefused`: `Assert.Throws() Failure: No exception was thrown — Expected: typeof(System.ArgumentOutOfRangeException)`
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/hidrologia/historia-002-estado-y-contratos.md; historia-011-datos-de-hidrologia.md
- Desbloquea: 032a, 033a, 037

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
