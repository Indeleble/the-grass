# Historia 010: Sorteo diario de muerte

> **Épica**: ciclo-de-vida (`production/epics/ciclo-de-vida.md`)
> **Estado**: Hecha
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/dev-ciclo-010
> **Versión del manifiesto**: 2026-12-08a
> **Última actualización**: 2026-12-08

## Contexto
**Especificación**: `docs/10-sistemas/colonos/ciclo-de-vida/especificacion.md` (estado: aprobado), regla 10, F3, caso 12, requisito 3
**Pruebas**: `docs/10-sistemas/colonos/ciclo-de-vida/pruebas.md`, CA-11, CA-12, CA-18, CA-50 (parte de muerte), CA-54
**Requisitos**: TR-ciclo-001, TR-ciclo-005, TR-ciclo-007
**ADR**: ADR-0005 — Azar determinista (estado: aprobado); ADR-0002 (estado: aprobado)
**Resumen del ADR**: tirada por clave (semilla, colono, día, propósito) sin flujo secuencial; el paso diario (fase 3) corre en orden de proceso declarado, en orden de id y sin partir el paso.
**Versión del ADR**: ADR-0005 2026-11-30 · ADR-0002 2026-12-01
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: paso diario de este sistema ordenado trabajo → atributos → ciclo de vida → necesidades; propósito `lifecycle.death` (nombre derivado del glosario) declarado una vez; muere si la tirada `u` es **estrictamente menor** que `p`.
- Prohibido: flujo secuencial de azar; que el orden de la lista de colonos cambie quién muere; `Parallel.For` con estado por hilo.
- Límite: O(colonos) por paso diario, medido en 026.

## Criterios de aceptación
- [x] CA-11: GIVEN `p` = 0,25 WHEN la tirada es 0,2499 THEN emite `die(settler, risk)`; con 0,25 exacto y con 0,2501, no. — `IsFatal_WithAChanceOfAQuarter_…`, `Run_WithASureDeath_SendsDieWithTheRiskCause`
- [x] CA-12 y CA-54: GIVEN el mismo mundo y la semilla S WHEN se invierte el orden de la lista de colonos THEN mueren los mismos el mismo día; con semillas distintas la lista difiere y con la misma, dos ejecuciones son idénticas. — `Dies_WithTheSettlersInReverseOrder_…`, `Run_TwiceWithTheSameSeed_…`, `Run_WithAnotherSeed_…`
- [x] CA-18: GIVEN tres colonos con `p` = 1 el mismo día WHEN corre el paso diario THEN se emiten tres `die` ordenados por id, se aplican en la fase 1 siguiente y el aviso (022) los agrupa. — `Run_WithThreeSureDeaths_…` (el aviso, en 022)
- [x] CA-50 (muerte): GIVEN el primer día parcial con inicio a las 06:00 WHEN se calcula `p` con riesgo 0,003 THEN usa 4,565625 días naturales: 0,0000375. — `ClosingDay_OfAPartialFirstDay_…`, `Run_UsesTheChanceAndTheNumberOfTheDayThatCloses`

## Notas de implementación
- El sorteo recorre solo Vivos por id ascendente; los sorteados para morir ese día quedan marcados para excluirlos de pareja, concepción y parto (013, 015, 016; C17).
- El proceso se registra en la lista de procesos con su orden parcial (ADR-0002 D5); su ID sigue el glosario (`lifecycle.daily`).

## Fuera de alcance
- Historia 009: la aplicación. Historia 026: la cohorte estadística.

## Archivos
- src/Simulation/Settlers/Lifecycle/DailyDeathRoll.cs
- src/Simulation/Settlers/Lifecycle/LifecycleDailyProcess.cs
- tests/Simulation.Tests/Settlers/Lifecycle/DailyDeathRollTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Settlers/Lifecycle/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
`dotnet test TheGrass.sln --filter FullyQualifiedName~DailyDeathRollTests` — `Con error: 18, Superado: 0, Total: 18`. Todos por `System.NotImplementedException` en las firmas (`DailyDeathRoll.IsFatal`, `ClosingDay.Of`, `LifecycleDailyProcess.Run` y `.Descriptor`).
**Verde final** (lo rellena /dev-story):
`dotnet test TheGrass.sln` — Simulation 3697 y Presentation 598 en verde, 0 fallos, 0 omitidos. Build con 0 advertencias; `dotnet format --verify-no-changes` sin cambios. Commits: test `99f2ec33` → feat `f7ba1c16` (sin refactor).

## Desviaciones
- Decidido (2026-12-08): se sigue sin `bucle-y-hash` 006 y 009, que siguen `Lista` (005 `Hecha`; 008 y 009 de ciclo de vida, `Hecha`); los criterios se prueban sin el bucle. No hay contexto de paso: `LifecycleDailyProcess.Run(completedSteps, sink)` deriva él la fecha y los días naturales con `ClosingDay`, y todavía no lo llama ningún bucle. Al llegar 006/009 hay que conectarlo.
- Soak aplazado: no existe SimCli (decisión del usuario).
- CA-18: el aviso agrupado es de la historia 022 y no se prueba aquí.
- CA-12: se prueba sobre la tirada (`DailyDeathRoll`), porque el proceso no recibe una lista que invertir: recorre la tabla por id.

## Decisiones propias
- Decidido (2026-12-08, confirmado expresamente por el usuario): clave de la tirada: A = id del colono, B = número del día de juego **desde 1**, C = 0 (`DailyDeathRoll.PurposeId`). No se podrá cambiar cuando haya guardados.
- Decidido (2026-12-08): la edad del sorteo es la del final del día que se cierra (`ClosingDay.Counter`).
- Decidido (2026-12-08): el propósito `lifecycle.death` se declara en `DailyDeathRoll`, no en `LifecycleRollPurposes.TextIds`, porque ese archivo estaba fuera de los reclamos (TD-130).
- `lifecycle.daily` declara solo «después de `attributes.daily`», como la lista dorada; «antes de necesidades» lo declara `needs.daily`.
- `Run` devuelve los sorteados para morir, en orden de id, para 013, 015 y 016 (C17).

## Revisión de código
Fecha: 2026-12-08 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: DailyDeathRoll.cs, LifecycleDailyProcess.cs, DailyDeathRollTests.cs
1. El proceso deriva la fecha del cierre desde `completedSteps` y no la recibe del contexto del paso (ADR-0002 D5, desviación menor); nada comprueba que ese número cierre un día — Consecuencia: si quien lo conecte pasa el índice del paso (k) en vez de los terminados (k + 1), la parte del primer día y las edades salen algo cortas sin ningún error — Propuesta: deuda (disparador: bucle-y-hash 009, o la historia que llame a `Run`).
2. `Run` recorre los id de 1 a `Count` porque `SettlerTable` no ofrece sus id; incluye a los fallecidos y busca cada ficha entera — Consecuencia: el coste crece con los muertos acumulados, no solo con los vivos — Propuesta: deuda (disparador: medición de la historia 026).
3. `lifecycle.death` no está en `LifecycleRollPurposes.TextIds` — Consecuencia: quien monte el registro de arranque solo con esa lista verá `KeyNotFoundException` al crear `DailyDeathRoll` — Propuesta: deuda (disparador: TD-130).
4. `lifecycle.daily` va «después de `attributes.daily`», que aún no existe — Consecuencia: `ProcessSchedule.Build` falla si se registra sin atributos — Propuesta: deuda (disparador: la historia que monte la lista real de procesos).

## Dependencias
- Depende de: 008, 009; `production/stories/bucle-y-hash/` (005, 006, 009)
- Desbloquea: 013, 015, 016, 025

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. — Aplazado: no existe SimCli (desviación).
- [x] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. — N/A: nada visible.
- [x] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-08 · **Criterios**: 4 de 4 (el aviso agrupado de CA-18 queda para la historia 022) · **Desviaciones**: soak aplazado (no existe SimCli); implementada con `bucle-y-hash` 006 y 009 sin `Hecha`, así que ningún bucle llama todavía a `LifecycleDailyProcess` (aceptada por el usuario) · **Evidencias**: `DailyDeathRollTests`; tras fusionar `main`, build con 0 advertencias, `dotnet format --verify-no-changes` sin cambios y tres pasadas de `dotnet test TheGrass.sln` con 3719 de Simulation y 598 de Presentation en verde, sin omitidos
**Revisión**: /revisar-codigo APPROVED WITH SUGGESTIONS (sugerencias en TD-232, TD-233, TD-130 y TD-234) · **Captura revisada por**: N/A

## Decisiones fuera del diseño
- Clave de la tirada: id del colono y día de juego desde 1 (`DailyDeathRoll`) · se queda, 2026-12-08
- La edad del sorteo es la del final del día (`ClosingDay.Counter`) · se queda, 2026-12-08
- `lifecycle.death` declarado en `DailyDeathRoll` · se queda, 2026-12-08
