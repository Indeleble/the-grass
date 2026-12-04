# Historia 002: Reloj y calendario en enteros

> **Épica**: bucle-y-hash (`production/epics/bucle-y-hash.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/dev-bucle-002
> **Versión del manifiesto**: 2026-12-04c
> **Última actualización**: 2026-12-04

## Contexto
**Especificación**: `docs/10-sistemas/partida/tiempo/especificacion.md` (estado: aprobado), reglas 1, 2 y 13; caso 12
**Pruebas**: `docs/10-sistemas/partida/tiempo/pruebas.md`, CA-01, CA-02, CA-39
**Requisitos**: TR-tiempo-001, TR-tiempo-002
**ADR**: ADR-0002 — Bucle, fases, orden y hash (estado: aprobado), D1; ADR-0004 D3
**Resumen del ADR**: paso de 60 s, contador `long`; hora, fecha y días naturales derivados en enteros y `Ratio`, con intermedios de 128 bits.
**Versión del ADR**: ADR-0002 2026-12-01; ADR-0004 2026-11-30
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: paso de mundo en `data/`; contador `long`; fecha y hora derivadas en enteros.
- Prohibido: `float` (tampoco disfrazado en otros tipos), `double` acumulado, trascendentales y FMA del sistema; `DateTime`, `DateTimeOffset`, `Stopwatch`, `TimeProvider`, `Environment.TickCount`, generadores de azar con estado y hash por proceso (A-0004 y A-0005, notas del 2026-12-04).
- Límite: sin presupuesto propio.

## Criterios de aceptación
- [x] CA-01: GIVEN pasos de 60 s WHEN pasa un día de 00:00 a 00:00 THEN son 1.440 pasos, la suma es exactamente 86.400 s, tras 1.439 son las 23:59 y la hora vuelve a 00:00, nunca 24:00 (aquí sin las dos duraciones reales, que son de la historia 014). — `FullDay_FromMidnight_…`, `LastStepOfTheDay_…`, `TimeOfDay_NeverReaches24Hours`
- [x] CA-02: las fechas de CA-02 con `dias_por_estacion` = 15, 10 y 90. — `DaysLater_GivesTheExpectedDateAtTheSameHour`
- [x] CA-39: GIVEN la utilidad de test que adelanta el calendario 6.000.000 días THEN año 100.001, primavera, día 1, sin desbordamiento (la parte de días naturales, historia 003; la de interfaz, Presentación). — `SixMillionDaysLater_…`, `LargestStepCounter_DoesNotOverflow`
- [x] Tipo de valor: `paso_mundo_s` que no divide 86.400 o 1.800, `dias_por_estacion` ≤ 0 o contador negativo → `ArgumentOutOfRangeException`; `default(WorldDate)` no es una fecha válida: el año, el día y la estación se crean solo desde el calendario y `default` se lee como año 1, primavera, día 1, 00:00. Decidido (usuario, 2026-12-04): `default(WorldDate)` = inicio, guardando desplazados año y día. — `DefaultDate_…`, `Dates_AreCreatedOnlyByTheCalendar`, `WorldStep_…` (rechazo y límites), `DaysPerSeason_NotPositive_IsRejected`, `NegativeStepCounter_IsRejected`

## Notas de implementación
- Los parámetros llegan inyectados (los carga la historia 004). La hora de inicio forma parte del calendario.

## Fuera de alcance
- Historia 003: factor de calendario. Historia 004: datos. Historia 007: anuncios.

## Archivos
- src/Simulation/Time/Calendar.cs
- src/Simulation/Time/WorldDate.cs
- src/Simulation/Time/Season.cs
- tests/Simulation.Tests/Time/CalendarTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Time/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
`dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~Simulation.Tests.Time" --logger "console;verbosity=minimal"` con solo las firmas: build sin warnings y fallan 27 de 27 tests de `CalendarTests` (por ejemplo `FullDay_FromMidnight_Takes1440StepsThatAddUpTo86400Seconds`, `DaysLater_GivesTheExpectedDateAtTheSameHour`, `SixMillionDaysLater_IsSpringDay1OfYear100001`, `NegativeStepCounter_IsRejected`, `DaysPerSeason_NotPositive_IsRejected`). Líneas del fallo:
```
System.NotImplementedException : The method or operation is not implemented.
   at TheGrass.Simulation.Time.Calendar..ctor(Int32 worldStepSeconds, Int32 daysPerSeason, Int32 startSecondOfDay) in ...\src\Simulation\Time\Calendar.cs:line 10
```
`DefaultDate_ReadsAsTheFirstMidnightOfYear1` falla con la misma excepción desde las propiedades de `WorldDate`.
**Verde final** (lo rellena /dev-story):
`dotnet test tests/Simulation.Tests`: 976 pasan, 0 fallan (27 de ellos de `CalendarTests`) · `dotnet build` sin warnings · `dotnet format --verify-no-changes` sin cambios. Sin refactor.

## Desviaciones
- Soak: aplazado hasta que exista SimCli (bucle-y-hash 012). Desviación aceptada por el usuario; la casilla de la definición de hecho queda sin marcar.
- Manifiesto: la historia citaba la versión 2026-12-03c; se actualizó a 2026-12-04c y sus reglas (opción (a)). Las versiones de ADR-0002 y ADR-0004 coincidían.
- Implementada por la propia sesión, sin subagentes (`.claude/rules/sesiones.md`, «Sin subagentes por defecto»). `/story-readiness` no consta ejecutado.

## Decisiones propias
- API: `new Calendar(worldStepSeconds, daysPerSeason, startSecondOfDay)` y `DateAt(stepCount)`; el calendario no guarda el contador (`Calendar.cs`).
- La hora de inicio llega en segundos desde las 00:00 y no se valida aquí: su rango y su múltiplo del paso son de la validación de datos (historia 004) (`Calendar.cs`).
- `WorldDate` expone `Year` (`long`), `Season`, `Day` (desde 1), `SecondOfDay`, `Hour` y `Minute` (`WorldDate.cs`).
- Un paso ≤ 0 también lanza `ArgumentOutOfRangeException` (`Calendar.cs`).
- No hizo falta `Ratio` ni `DetMath`: `Simulation.csproj` sigue sin referencia a `ModApi`.

## Dependencias
- Depende de: production/stories/numeros-exactos/historia-001-ratio-exacto.md
- Condición previa (cumplida: permiso del usuario concedido el 2026-12-04): crear las carpetas nuevas `src/Simulation/Time/` y `tests/Simulation.Tests/Time/`.
- Desbloquea: historias 003, 004 y 006 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (No ejecutado: desviación aceptada.)
- [x] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A: no cambia lo visible.)
- [x] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-04 · **Veredicto**: COMPLETE WITH NOTES · **Criterios**: 4 de 4 (de CA-01 y CA-39, las partes de las historias 003, 014 y Presentación quedan en ellas) · **Desviaciones**: soak no ejecutado (no existe SimCli; aceptada por el usuario); `/story-readiness` no consta; avisos de la revisión a deuda (TD-024, TD-025) · **Evidencias**: `tests/Simulation.Tests/Time/CalendarTests.cs`; al cierre, `dotnet build` sin warnings, 976 de 976 tests y `dotnet format --verify-no-changes` sin cambios; commit de test 61898df anterior al de implementación d1e8dbe
**Revisión**: /revisar-codigo APPROVED WITH SUGGESTIONS, sin cambios obligatorios · **Captura revisada por**: N/A

## Decisiones fuera del diseño
- API `new Calendar(worldStepSeconds, daysPerSeason, startSecondOfDay)` y `DateAt(stepCount)`; el calendario no guarda el contador (`Calendar.cs`) · se queda, 2026-12-04
- La hora de inicio llega en segundos desde las 00:00 y no se valida en el calendario (`Calendar.cs`; historia 004, TD-024) · se queda, 2026-12-04
- `WorldDate` expone `Year` (`long`), `Season`, `Day` (desde 1), `SecondOfDay`, `Hour` y `Minute` (`WorldDate.cs`) · se queda, 2026-12-04
- Un paso ≤ 0 lanza `ArgumentOutOfRangeException` (`Calendar.cs`) · se queda, 2026-12-04
- `default(WorldDate)` se lee como año 1, primavera, día 1, 00:00 (`WorldDate.cs`) · se queda, 2026-12-04
- Sin `Ratio` ni `DetMath`: `Simulation.csproj` sigue sin referencia a `ModApi` · se queda, 2026-12-04
