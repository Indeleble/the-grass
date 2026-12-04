# Historia 003: Días naturales y factor de calendario exactos

> **Épica**: bucle-y-hash (`production/epics/bucle-y-hash.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/dev-bucle-003
> **Versión del manifiesto**: 2026-12-04c
> **Última actualización**: 2026-12-04

## Contexto
**Especificación**: `docs/10-sistemas/partida/tiempo/especificacion.md` (estado: aprobado), reglas 3 a 5 y F2
**Pruebas**: `docs/10-sistemas/partida/tiempo/pruebas.md`, CA-06, CA-09, CA-46, CA-48
**Requisitos**: TR-tiempo-002, TR-tiempo-005 (parte: los días naturales de cada anuncio)
**ADR**: ADR-0002 — Bucle, fases, orden y hash (estado: aprobado), D1; ADR-0004 D3
**Resumen del ADR**: el contador de días naturales y `factor_calendario` son `Ratio` exactos derivados del contador de pasos.
**Versión del ADR**: ADR-0002 2026-12-01; ADR-0004 2026-11-30
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: contador `long`; fecha y hora derivadas en enteros y `Ratio` (A-0002 D1).
- Obligatorio: factores no enteros como `Ratio`; ninguna división pierde el resto (A-0004 D3).
- Obligatorio: `Ratio` es el de `TheGrass.ModApi.Numerics`, una sola implementación (A-0021 D1).
- Prohibido: acumular días naturales en `double`.
- Límite: sin presupuesto propio.

## Criterios de aceptación
- [x] CA-06: `factor_calendario` con `dias_por_estacion` = 15, 10 y 90 es 6,0875, 9,13125 y 1,0145833 (± 1e-6), obtenido de un `Ratio` exacto (1461/240, …). — `Factor_IsAnExactRatio`
- [x] CA-09: 0, 60 y 6.000 días desde las 00:00 dan 0; 365,25 y 36.525; de una vez o año a año, diferencia 0. — `DaysFromMidnight_GiveTheExactNaturalDays`, `YearByYear_AndAtOnce_DifferByZero`
- [x] CA-46 (valores): con `hora_inicio_h` = 6 y 9, el contador vale 4,565625 y 3,8046875 al cerrar el día 1, y 363,728125 y 362,9671875 al empezar el año 2. — `ClosingDay1_CountsOnlyThePartialDay`, `StartingYear2_YearOneIsShortByThePartialDay`
- [x] CA-48: 60 días con 15 y 360 con 90 suben exactamente 1 año natural. Desbordamiento: 6.000.000 de días dan 36.525.000 (CA-39) sin error. — `ACalendarYearOfDays_RaisesExactlyOneNaturalYear`, `SixMillionDays_Give36525000NaturalDays`

## Notas de implementación
- La utilidad de días naturales es una función pura del contador y del calendario; no hay acumulado guardado.
- Un contador negativo → `ArgumentOutOfRangeException`.

## Fuera de alcance
- Acumulador racional (numeros-exactos 003); pasos diarios (historia 009).

## Archivos
- src/Simulation/Time/Calendar.cs
- src/Simulation/Time/NaturalDays.cs
- tests/Simulation.Tests/Time/NaturalDaysTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Time/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
`dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~NaturalDaysTests" --logger "console;verbosity=minimal"` con solo las firmas (`Calendar.Factor` y `NaturalDays.At`): build sin warnings y fallan 19 de 19 (por ejemplo `Factor_IsAnExactRatio`, `DaysFromMidnight_GiveTheExactNaturalDays`, `ClosingDay1_CountsOnlyThePartialDay`, `StartingYear2_YearOneIsShortByThePartialDay`, `NegativeStepCounter_IsRejected`). Líneas del fallo:
```
System.NotImplementedException : The method or operation is not implemented.
   at TheGrass.Simulation.Time.NaturalDays.At(Calendar calendar, Int64 stepCount) in ...\src\Simulation\Time\NaturalDays.cs:line 10
System.NotImplementedException : The method or operation is not implemented.
   at TheGrass.Simulation.Time.Calendar.get_Factor() in ...\src\Simulation\Time\Calendar.cs:line 37
Con error:    19, Superado:     0, Omitido:     0, Total:    19
```
**Verde final** (lo rellena /dev-story):
`dotnet test tests/Simulation.Tests`: 1073 pasan, 0 fallan (19 de ellos de `NaturalDaysTests`) · `dotnet build` sin warnings · `dotnet format --verify-no-changes` sin cambios. Sin refactor.
**Refuerzo tras la revisión**: `SameWorldTime_GivesTheSameNaturalDays_WhateverTheWorldStep` (pasos de 30 y 1.800 s) falla en sus 4 casos con el paso fijado a 60 en `NaturalDays.At` (cambio temporal, no commiteado; los otros 19 pasan) y pasa con la implementación actual: 1077 pasan, 0 fallan, build sin warnings y formato sin cambios.

## Desviaciones
- Soak: aplazado hasta que exista SimCli. Desviación aceptada por el usuario; la casilla de la definición de hecho queda sin marcar.
- Manifiesto: la historia citaba la versión 2026-12-03c; se actualizó a 2026-12-04c y sus reglas (opción (a)). Las versiones de ADR-0002 y ADR-0004 coincidían.
- Implementada por la propia sesión, sin subagentes (`.claude/rules/sesiones.md`, «Sin subagentes por defecto»). `/story-readiness` no consta ejecutado.

## Decisiones propias
- API: `Calendar.Factor` (el `factor_calendario` como `Ratio`) y `NaturalDays.At(calendar, stepCount)`, clase estática sin estado (`Calendar.cs`, `NaturalDays.cs`).
- El año natural de 365,25 días queda como constante universal 1461/4 en el código, con comentario (`Calendar.cs`).
- Un contador cuyo resultado reducido no cabe en un `Ratio` lanza `OverflowException` (ADR-0004 D2); los productos intermedios no desbordan porque el contador se reduce antes contra el denominador, sin `Int128` (`NaturalDays.cs`).
- `Calendar` expone como `internal` `WorldStepSeconds` y `SecondsPerDay` para `NaturalDays` (`Calendar.cs`).

## Dependencias
- Depende de: production/stories/bucle-y-hash/historia-002-reloj-y-calendario.md
- Desbloquea: historias 007 y 009 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (No ejecutado: desviación aceptada.)
- [x] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A: no cambia lo visible.)
- [x] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-04 · **Veredicto**: COMPLETE WITH NOTES · **Criterios**: 4 de 4 · **Desviaciones**: soak no ejecutado (no existe SimCli; aceptada por el usuario); `/story-readiness` no consta; avisos 2 a 4 de la revisión a deuda (TD-047 a TD-049) · **Evidencias**: `tests/Simulation.Tests/Time/NaturalDaysTests.cs`; al cierre, con `main` traído (56ab6d1), `dotnet build` sin warnings, 1143 de 1143 tests y `dotnet format --verify-no-changes` sin cambios; commit de test 6ae7bc0 anterior al de implementación e9724de
**Revisión**: /revisar-codigo APPROVED WITH SUGGESTIONS, sin cambios obligatorios · **Captura revisada por**: N/A
**Sugerencia 1 de la revisión** (todos los tests usaban paso de 60 s): resuelta en f3bae82, no va a deuda. Es un test posterior a la implementación, `SameWorldTime_GivesTheSameNaturalDays_WhateverTheWorldStep`, que falla si se fija el paso a 60.

## Decisiones fuera del diseño
- API `Calendar.Factor` y `NaturalDays.At(calendar, stepCount)`, clase estática sin estado (`Calendar.cs`, `NaturalDays.cs`) · se queda, 2026-12-04
- El año natural de 365,25 días es la constante universal 1461/4 en el código, con comentario (`Calendar.cs`) · se queda, 2026-12-04
- Un resultado reducido que no cabe en un `Ratio` lanza `OverflowException`; el contador se reduce antes contra el denominador, sin `Int128` (`NaturalDays.cs`; TD-048) · se queda, 2026-12-04
- `Calendar` expone como `internal` `WorldStepSeconds` y `SecondsPerDay` para `NaturalDays` (`Calendar.cs`) · se queda, 2026-12-04
- Un contador negativo lanza `ArgumentOutOfRangeException` (`NaturalDays.cs`; ya en las notas de implementación) · se queda, 2026-12-04
