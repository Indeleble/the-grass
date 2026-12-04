# Historia 002: Reloj y calendario en enteros

> **Épica**: bucle-y-hash (`production/epics/bucle-y-hash.md`)
> **Estado**: En curso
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
- [ ] CA-01: GIVEN pasos de 60 s WHEN pasa un día de 00:00 a 00:00 THEN son 1.440 pasos, la suma es exactamente 86.400 s, tras 1.439 son las 23:59 y la hora vuelve a 00:00, nunca 24:00 (aquí sin las dos duraciones reales, que son de la historia 014).
- [ ] CA-02: las fechas de CA-02 con `dias_por_estacion` = 15, 10 y 90.
- [ ] CA-39: GIVEN la utilidad de test que adelanta el calendario 6.000.000 días THEN año 100.001, primavera, día 1, sin desbordamiento (la parte de días naturales, historia 003; la de interfaz, Presentación).
- [ ] Tipo de valor: `paso_mundo_s` que no divide 86.400 o 1.800, `dias_por_estacion` ≤ 0 o contador negativo → `ArgumentOutOfRangeException`; `default(WorldDate)` no es una fecha válida: el año, el día y la estación se crean solo desde el calendario y `default` se lee como año 1, primavera, día 1, 00:00. `[PREGUNTA: aplicada la recomendada: `default(WorldDate)` = inicio, guardando desplazados año y día]`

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

## Dependencias
- Depende de: production/stories/numeros-exactos/historia-001-ratio-exacto.md
- Condición previa (cumplida: permiso del usuario concedido el 2026-12-04): crear las carpetas nuevas `src/Simulation/Time/` y `tests/Simulation.Tests/Time/`.
- Desbloquea: historias 003, 004 y 006 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
