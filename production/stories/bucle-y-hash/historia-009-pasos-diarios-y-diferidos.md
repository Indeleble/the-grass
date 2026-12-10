# Historia 009: Pasos diarios y diferidos

> **Épica**: bucle-y-hash (`production/epics/bucle-y-hash.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/cadena-bucle
> **Versión del manifiesto**: 2026-12-03c
> **Última actualización**: 2026-12-10

## Contexto
**Especificación**: `docs/10-sistemas/partida/tiempo/especificacion.md` (estado: aprobado), reglas 4 y 12 (paso diario diferido)
**Pruebas**: `docs/10-sistemas/partida/tiempo/pruebas.md`, CA-07, CA-23d (a, e1, f, g), CA-46b, CA-61
**Requisitos**: TR-tiempo-004, TR-tiempo-005
**ADR**: ADR-0002 — Bucle, fases, orden y hash (estado: aprobado), D5
**Resumen del ADR**: el cierre del día corre en la fase 3 del paso que termina a las 24:00 con la fecha y los días naturales sumados; el diferido corre en p + R con la lámina de p, y el diferido pendiente es estado.
**Versión del ADR**: 2026-12-01 (nota del 2026-12-01: R = 8, en `data/`)
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: solo los diarios usan la diferencia de días naturales; cada proceso diario declara su método de integración; el diferido pendiente es estado.
- Prohibido: repartir un paso diario en varios (salvo el diferido).
- Límite: cierre del día ≤ 50 ms de simulación.

## Criterios de aceptación
- [x] CA-23d (a, f, g) y CA-07: los pasos diarios corren en su orden en el paso que cierra el día y leen los días naturales hasta las 24:00; una tasa de 7 mm por día natural suma 639,1875 mm por estación con 15, 10 y 90 días. — `Run_ClosingStep_RunsTheDailyStepsInOrderAndEachReadsThePrevious`, `Run_FirstCloseOfAGameFromSix_DailyStepsReadTheNaturalDaysUpToMidnight`, `Run_SlowRateOverASeason_AddsUpToTheSameForAnySeasonLength`
- [x] CA-46b: el primer anuncio trae 4,565625 días naturales y los demás 6,0875; el año 1 suma 363,728125. — `Run_FirstYearFromSix_AnnouncesTheNaturalDaysOfEachClosedDay`
- [x] CA-61: un diario diferido del día d corre en la fase 3 del paso R del día d + 1 con la foto del último paso de d (doble de agua) y la fecha de d; uno no diferido corre en el paso que cierra. — `Run_DeferredDailyStep_RunsRStepsAfterTheCloseAndThePlainOneInTheClose`, `Run_DeferredDailyStep_ReadsThePhotographAndTheDateOfTheClosedDay`, `Run_DeferredStepAfterTheFirstShortDay_ReadsTheDaysThatCloseAdded`, `Run_DeferredStep_AnnouncesNothingToTheOtherPhases`, `Run_DeferredStepAfterTheLastDayOfAYear_ReadsTheSeasonAndYearChangesFromTheState`
- [x] CA-B009-1: el diferido pendiente aparece en `WriteState`; R ≤ 0 o ≥ pasos del día → `ArgumentOutOfRangeException`. — `WriteState_AfterTheCloseAndBeforeTheDeferredStep_HoldsThePendingDay`, `WriteState_TwoRunsOfTheSameGame_GiveTheSameHash`, `DeferredDayState_DelayOutsideTheDay_Throws`

## Notas de implementación
- De la 026 (2026-12-05): TD-083 a TD-087 se resuelven allí, así que las notas de TD-086, TD-087, TD-047 y TD-049 de abajo quedan atendidas (las dos últimas, en la 027). Las cadencias por fase y la regla de aristas están en la nota de ADR-0002 del 2026-12-05. La lista dorada de `ProcessScheduleTests` declara `avisos.inundaciones` y `avisos.reinicio_estacion` como `DayClose`, y ADR-0002 los hace diferidos: al corregirlo, `avisos.inundaciones` necesita un proceso diferido de hidrología con otro identificador; `caminos.reinicio_estacion` también tendrá que ser diferido.
- R llega de `data/`; su carga la hace la épica del agua si el parámetro es suyo. El método de integración lo declara cada proceso: el bucle no integra.
- De la revisión de la historia 005 (sugerencia 4, TD-086): no se comprueba la coherencia entre fase y cadencia de un `ProcessDescriptor`.
- De la revisión de la historia 005 (sugerencia 5, TD-087): se admiten aristas de fase 3 entre `DayClose` y `DeferredDayClose`, que corren en pasos distintos: la arista no garantiza ningún orden entre ellos.
- Deuda asignada (triaje 2026-12-04): TD-049 (`Calendar.Factor` y `NaturalDays.At` reconstruyen los `Ratio` en cada llamada: medir y, si hace falta, calcular en el constructor) y TD-047 (`YearByYear_AndAtOnce_DifferByZero` es tautológico: comprobar que cada año difiere exactamente 1461/4). Si con ello pasa de 6 archivos, la deuda sale a otra historia.

## Fuera de alcance
- Historia 010: paralelismo. La exportación del diferido pendiente se completa con guardado-y-carga.

## Archivos
- src/Simulation/Loop/DailyScheduler.cs
- src/Simulation/Loop/DeferredDayState.cs
- src/Simulation/Loop/SimulationStep.cs
- src/Simulation/Loop/StepContext.cs (solo documentación)
- tests/Simulation.Tests/Loop/DailyStepTests.cs
- tests/Simulation.Tests/Loop/SimulationStepTests.cs (el diferido sin estado pasa de `NotSupportedException` a `ArgumentException`)

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Loop/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
`dotnet test TheGrass.sln --filter "FullyQualifiedName~DailyStepTests|FullyQualifiedName~SimulationStepTests"` → 13 con error, 26 superados.
- `DailyStepTests.Run_DeferredDailyStep_*`, `Run_DeferredStep*`, `WriteState_*`, `DeferredDayState_DelayOutsideTheDay_Throws` (12 casos): `System.NotImplementedException` en `DeferredDayState..ctor`.
- `SimulationStepTests.Constructor_DeferredDayCloseProcessWithoutItsState_ThrowsNamingIt`: `Expected: typeof(System.ArgumentException) / Actual: typeof(System.NotSupportedException)`.
- Los tests de CA-23d (a, f, g), CA-07 y CA-46b pasan ya en rojo: ese comportamiento lo entregaron las historias 006 y 007; quedan como tests de aceptación.
**Verde final** (lo rellena /dev-story):
`dotnet test TheGrass.sln` → 4344 (Simulation) y 605 (Presentation) superados, 0 con error; `dotnet build` sin advertencias; `dotnet format --verify-no-changes` limpio.

**Desviaciones**: /soak-test aplazado (no existe SimCli). Se trabaja con el manifiesto vigente, no con el 2026-12-03c de la cabecera. La lista dorada de `ProcessScheduleTests` sigue declarando `alerts.floods` como `DayClose` cuando ADR-0002 la hace diferida (nota de arriba): no se toca, porque corregirla exige dar nombre a un proceso diferido de hidrología y no lo pide ningún criterio.

**Decisiones propias** (Decidido (2026-12-10): se quedan):
- El punto de registro de los pasos diarios es el que ya había: la lista de procesos de `SimulationStep`, con fase `Daily` y sus aristas `After`/`Before`. No se cablea ningún proceso concreto.
- R entra con `DeferredDayState(time, delaySteps)`, que el llamante pasa a `SimulationStep` (quinto parámetro opcional) y registra en el hash. Un proceso diferido sin ese estado falla al construir.
- Id del estado en el hash: `loop.deferred_day`. Guarda el paso en que se suelta y el anuncio entero; R no se escribe (es de `data/`).
- El anuncio del paso diferido solo lo leen los procesos diferidos: los suscriptores y las demás fases no reciben el cierre dos veces.

**Deuda del disparador de esta historia** (ninguna queda resuelta; no hay todavía raíz de composición):

| TD | Estado tras la 009 |
|---|---|
| TD-232 | Lista para cablear: un proceso `Daily` recibe en `context.CompletedSteps` los pasos terminados. Faltan `ISettlerAgeSource` real, `SetWorkdayCommand` y `DayScheduleBook.StartNewDay()`. |
| TD-266 | Lista para cablear (proceso diario de ciclo de vida, tras las muertes). |
| TD-269 | Lista para cablear, tras parejas. |
| TD-273 | Lista para cablear, tras concepción; faltan registrar `GiveBirthCommand` y su handler. |
| TD-285 | Lista para cablear, pero va en el proceso de necesidades de la fase 2 (`PerStep`), no en el diario. |
| TD-287 | No lista: antes hay que cambiar `DieHandler` para admitir varios suscriptores (fuera de las rutas de esta sesión). |

## Revisión de código
Fecha: 2026-12-10 · Veredicto: APPROVED WITH SUGGESTIONS (autorrevisión de la sesión que implementó, sin contexto limpio) · Archivos: `DailyScheduler.cs`, `DeferredDayState.cs`, `SimulationStep.cs`, `StepContext.cs`, `DailyStepTests.cs`

Build, format y tests: OK. ADR-0002 D5: conforme. Arquitectura: sin Godot, sin azar, sin iteración no ordenada, sin números de diseño. TDD: test (`f661f0d9`) antes que implementación (`a18f00b2`). Godot: N/A. Cambios obligatorios: ninguno.

1. El constructor de `SimulationStep` tiene cinco parámetros (umbral 4), para que un diferido sin estado falle al construir. — Consecuencia: ninguna. — Propuesta: descartar.
2. Nada comprueba que el `DeferredDayState` se haya creado con el mismo `WorldTimeParameters` que el paso, ni que se registre en el `StateHasher`. — Consecuencia: la raíz de composición podría dejar el diferido fuera del hash. — Propuesta: deuda (disparador: la historia que escriba la raíz de composición). Anotada como TD-311.
3. Si se reanuda con `StepCount` entre un cierre y su diferido sin importar el pendiente, ese diferido no corre. — Consecuencia: una partida cargada perdería un paso de hidrología. — Propuesta: deuda (disparador: guardado-y-carga; ya está en «Fuera de alcance»). Anotada como TD-312.
4. La lista dorada declara `alerts.floods` como `DayClose` y ADR-0002 la hace diferida. — Consecuencia: la lista dorada no describe el orden real. — Propuesta: deuda (disparador: primera historia de hidrología o de avisos que escriba su proceso diario). Anotada como TD-313.

## Dependencias
- Depende de: production/stories/bucle-y-hash/historia-001-escritor-canonico-y-hash.md; historia-007-anuncios-y-fase-del-reloj.md
- Desbloquea: historia 011 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Aplazado: no existe SimCli.)
- [x] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A: nada visible.)
- [ ] /revisar-codigo aprobado. (No ejecutada: autorrevisión.)

## Notas de cierre
**Cerrada**: 2026-12-10 · **Criterios**: 4 de 4 · **Desviaciones**: soak aplazado (no existe SimCli, aceptada por el usuario); sin `/revisar-codigo`, solo autorrevisión sin contexto limpio (aceptada); manifiesto de la cabecera (2026-12-03c) anterior al vigente; la lista dorada sigue con `alerts.floods` como `DayClose` (TD-313) · **Evidencias**: `tests/Simulation.Tests/Loop/DailyStepTests.cs`, `SimulationStepTests.cs`; al cerrar, build sin avisos, format limpio y 4492 (Simulation) + 605 (Presentation) tests en verde
**Revisión**: APPROVED WITH SUGGESTIONS (autorrevisión) · **Captura revisada por**: N/A
**Deuda**: no cablea ningún sistema. TD-232, 266, 269 y 273 siguen abiertas, ya cableables; TD-285 va en el proceso de necesidades de la fase 2; TD-287 exige antes varios suscriptores en `DieHandler`. Nuevas: TD-311 a TD-313.

## Decisiones fuera del diseño
- Los pasos diarios se registran en la lista de procesos de `SimulationStep` (`SimulationStep.cs`) · se queda, 2026-12-10
- Los pasos diarios corren en la fecha de cierre y los diferidos R pasos después, con el estado `loop.deferred_day` (`DeferredDayState.cs`) · se queda, 2026-12-10
- R entra como quinto parámetro opcional del constructor (`DeferredDayState`) (`SimulationStep.cs`) · se queda, 2026-12-10
- En el paso diferido los suscriptores y las demás fases no ven el anuncio (`SimulationStep.cs`) · se queda, 2026-12-10
