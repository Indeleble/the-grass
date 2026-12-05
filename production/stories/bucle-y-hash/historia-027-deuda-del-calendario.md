# Historia 027: Deuda del calendario

> **Épica**: bucle-y-hash (`production/epics/bucle-y-hash.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/dev-bucle-027
> **Versión del manifiesto**: 2026-12-04c
> **Última actualización**: 2026-12-05

## Contexto
**Especificación**: `docs/10-sistemas/partida/tiempo/especificacion.md` (estado: aprobado), calendario
**Pruebas**: `docs/10-sistemas/partida/tiempo/pruebas.md`
**Requisitos**: TR-determinismo-001
**ADR**: ADR-0002 (estado: aprobado); ADR-0004 (estado: aprobado)
**Resumen del ADR**: el calendario deriva la fecha del número de paso con fracciones exactas.
**Versión del ADR**: ADR-0002 2026-12-01; ADR-0004 2026-11-30
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: ningún resultado cambia para entradas válidas.
- Prohibido: valores de diseño en el código.
- Límite: sin presupuesto propio.

## Criterios de aceptación
- [x] TD-024: `Calendar` rechaza un `startSecondOfDay` negativo, fuera del día o que no sea múltiplo del paso. — `StartSecond_OutsideTheDay_IsRejected`, `StartSecond_ThatIsNotAMultipleOfTheWorldStep_IsRejected`, `StartSecond_AtTheLimitsOfTheDay_IsAccepted`
- [x] TD-047: el test comprueba que cada año difiere exactamente 1461/4 días naturales. — `EveryYear_AddsExactly1461Quarters_AndTheyMatchTheValueAtOnce`
- [x] TD-049: los factores se calculan una vez y no en cada llamada, midiendo antes y después. — medida en Evidencias; resultados cubiertos por `NaturalDaysTests`

## Notas de implementación
- Origen: triaje de deuda del 2026-12-04; adelantada el 2026-12-05 (decisión del usuario: centrarse en la deuda).
- La validación de los datos de tiempo sigue en la historia 004.

## Fuera de alcance
- Historias 004 y 009.

## Archivos
- src/Simulation/Time/Calendar.cs
- src/Simulation/Time/NaturalDays.cs
- tests/Simulation.Tests/Time/CalendarTests.cs
- tests/Simulation.Tests/Time/NaturalDaysTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Time/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
`dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~CalendarTests|FullyQualifiedName~NaturalDaysTests"`
- `StartSecond_OutsideTheDay_IsRejected` (7 casos) y `StartSecond_ThatIsNotAMultipleOfTheWorldStep_IsRejected` (4 casos):
  ```
  Assert.Throws() Failure: No exception was thrown
  Expected: typeof(System.ArgumentOutOfRangeException)
  Con error: 11, Superado: 54, Total: 65
  ```
- `StartSecond_AtTheLimitsOfTheDay_IsAccepted` y `EveryYear_AddsExactly1461Quarters_AndTheyMatchTheValueAtOnce` (TD-047) pasan ya: fijan un comportamiento que existe.
**Verde final** (lo rellena /dev-story):
`dotnet test tests/Simulation.Tests`: 1758 superados, 0 con error. `dotnet build` sin warnings y `dotnet format --verify-no-changes` sin cambios.

**Medida de TD-049** (Release, .NET 8.0.34, 7 rondas de 5.000.000 de llamadas con un test temporal con `Stopwatch`, no versionado; paso 60 s, estación de 15 días, inicio 6:00):

| Llamada | Antes (mediana; rango) | Después (mediana; rango) |
|---|---|---|
| `Calendar.Factor` | 97 ns; 82–140 | 0,3 ns; 0,3–0,5 |
| `NaturalDays.At` | 761 ns; 701–833 | 327 ns; 311–374 |

La misma suma de resultados antes y después en las dos mediciones. Se aplica el cambio: `NaturalDays.At` cuesta menos de la mitad.

**Desviaciones**
- /soak-test aplazado hasta que exista SimCli (decisión del usuario): desviación aceptada.
- TD-047 y TD-049 no tienen fallo inicial: uno refuerza un test sobre un comportamiento que ya se cumplía y el otro es un refactor sin cambio de resultados.
- Sin subagentes: la sesión escribió tests e implementación (prompt de la sesión, ahorro de tokens).
- La rama es `sesion/dev-bucle-027`, no la que nombraba la historia.

**Decisiones propias**
- La hora de inicio válida es `[0, 86400)` y múltiplo del paso; el rango de diseño de 6 a 10 h queda para la validación de datos (historia 004).
- El valor de días naturales por paso se guarda en `Calendar` (`internal NaturalDaysPerStep`); `WorldStepSeconds` y `SecondsPerDay` pasan a privados porque ya nadie los usa fuera.

## Dependencias
- Depende de: production/stories/bucle-y-hash/historia-003-dias-naturales-y-factor.md
- Desbloquea: nada

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Aplazado: no existe SimCli.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (No aplica: nada visible.)
- [x] /revisar-codigo aprobado. (2026-12-05: APPROVED, sin sugerencias pendientes, hecha por la misma sesión que implementó.)

## Notas de cierre
**Cerrada**: 2026-12-05 · **Criterios**: 3 de 3 (aplazados: ninguno) · **Desviaciones**: /soak-test sin ejecutar porque no existe SimCli (NOT ASSESSED; el usuario cierra aceptándola); sin /story-readiness (aceptado); TD-047 y TD-049 sin fallo inicial; que los factores se calculen una sola vez (TD-049) no lo fija un test, se apoya en el código y en la medida · **Evidencias**: en el cierre, `dotnet build` sin advertencias, `dotnet test tests/Simulation.Tests` 1758 de 1758 y `dotnet format --verify-no-changes` sin cambios; test (57928d5) antes que la implementación (6fdd30d) y refactors aparte (d958111, 8c64260); 4 archivos de código y tests, todos en `## Archivos`; sin soak ni capturas
**Revisión**: /revisar-codigo APPROVED, sin sugerencias pendientes · **Captura revisada por**: N/A
## Decisiones fuera del diseño
- La hora de inicio válida es `[0, 86400)` y múltiplo del paso; el rango de diseño de 6 a 10 h queda para la validación de datos, historia 004 (`src/Simulation/Time/Calendar.cs`) · se queda, 2026-12-05
- Los días naturales por paso se guardan en `Calendar` (`internal NaturalDaysPerStep`); `WorldStepSeconds` y `SecondsPerDay` pasan a privados (`src/Simulation/Time/Calendar.cs`, `NaturalDays.cs`) · se queda, 2026-12-05
