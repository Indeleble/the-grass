# Historia 022: Calendario de subpasos de humedad

> **Épica**: hidrologia (`production/epics/hidrologia.md`)
> **Estado**: Hecha (2026-12-17)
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
- [x] CA-41: 25 subpasos con factor 6,0875, uniformes; el último en p − R_h. — `TheSubstepsOfADayAreTheNaturalOnesTimesTheFactorRoundedUp`, `TheSubstepsAreUniformAlsoAcrossDays`, `TheLastSubstepRunsTheLeadStepsBeforeTheLastStepOfTheDay`, `TheAnswerForAStepDoesNotDependOnWhatWasAskedBefore`
- [x] Cada subpaso lleva el Δt transcurrido desde el anterior; el primer día parcial suma exactamente (24 − `hora_inicio_h`) / 24 del día. — `EachSubstepCarriesTheStepsSinceThePreviousOne`, `TheFirstDayAddsUpToExactlyThePartOfTheDayThatIsLeft`, `TheNaturalDaysInQ16DoNotDriftFromTheExactTotal`
- [x] Un parámetro que no permita un subpaso por paso (N > 1.440 − R_h) lanza al construir. — `MoreSubstepsThanStepsLeftByTheLeadIsRefused`, `AsManySubstepsAsStepsLeftByTheLeadIsAccepted`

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
**Verde final** (lo rellena /dev-story): 23/23 de `SoilSubstepPlannerTests`; rápidas `dotnet test TheGrass.sln --filter "Category!=Slow"`: 9.800 pasan, 0 fallan (8.319 + 1.481); lentas de `Water`: 28 pasan, 0 fallan; `dotnet format --verify-no-changes` limpio en los dos archivos. SimCli `--seed 1 --days 1`: día 1 12:00 `f0111ffd7b28c296`, sin cambio (la ejecución se cortó después por el límite de 10 min, no llegó al final del día). El planificador no está montado en ninguna raíz.

**Decisiones propias**:
- `SoilSubstepPlanner` es una clase de instancia (valida al construir) y no el método estático que proponía el ADR-0013; `SoilSubstep` lleva `ElapsedSteps` y `NaturalDaysQ16`, sin ET0 todavía.
- El primer subpaso de la partida integra desde el inicio en tiempo de humedad, es decir, incluye los R_h pasos de adelanto.
- Q16 se redondea sobre el total acumulado, no subpaso a subpaso, para que la suma no derive.
- También lanza al construir si el primer día parcial no tiene paso p − R_h (R_h ≥ pasos que quedan del primer día).

## Revisión de código
Fecha: 2026-12-17 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: `SoilSubstepPlanner.cs`, `SoilSubstepPlannerTests.cs`
Filtro previo: `comprobar-premisas.ps1` sin hallazgos y rápidas en verde. Arquitectura limpia, ADR-0013 D2 cumplido, test antes que implementación, sin cambios obligatorios.
1. El reloj de humedad va R_h pasos por delante: el primer subpaso lleva en su Δt esos R_h pasos (es lo que hace que el primer día parcial sume 18/24 con inicio a las 6) y el de p − R_h ya integra hasta medianoche. — Consecuencia: si la 032a o la 033a suman R_h por su cuenta, o miden el Δt desde el paso de mundo, el día integra de más o de menos. — Propuesta: tomar el Δt de `SoilSubstep` tal cual (disparador: 032a y 033a).

## Dependencias
- Depende de: production/stories/hidrologia/historia-002-estado-y-contratos.md; historia-011-datos-de-hidrologia.md
- Desbloquea: 032a, 033a, 037

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-17 (cierre en lote) · **Evidencias**: 2026-12-17-bateria-b.md (commit 847f69fc), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Cierre en lote 2026-12-17 (bateria-b PASS). Decision propia confirmada: en 024, si varios aportes de un sistema superan su saldo se conceden por orden de celda y peticionario sin reparto proporcional.
