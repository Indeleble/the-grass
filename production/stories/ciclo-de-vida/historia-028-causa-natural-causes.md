# Historia 028: Causa `natural_causes`

> **Épica**: ciclo-de-vida (`production/epics/ciclo-de-vida.md`)
> **Estado**: Hecha
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/dev-ciclo-028
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-08

## Contexto
**Especificación**: `docs/10-sistemas/colonos/ciclo-de-vida/especificacion.md` (estado: aprobado), reglas 8 y 10, «Requisitos de interfaz» (ID de la causa)
**Pruebas**: `docs/10-sistemas/colonos/ciclo-de-vida/pruebas.md`, CA-11
**Origen**: `production/informes/cambios-de-diseno/propuesta-2026-12-08-muerte-solo-causas-explicitas.md` (N2)
**Requisitos**: TR-ciclo-007, TR-idioma-001
**ADR**: ADR-0003 — Comandos (estado: aprobado); ADR-0026 — Identificadores en inglés (estado: aprobado)
**Resumen del ADR**: la muerte es un comando con la causa como ID de texto en inglés; el estado guarda su código interno, que no se renumera.
**Versión del ADR**: ADR-0003 2026-11-30 · ADR-0026 2026-12-06
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: la causa `risk` pasa a `natural_causes` **conservando el código 1**; el sorteo diario la usa.
- Prohibido: renumerar causas; dejar `risk` como alias (no hay guardados publicados); texto para el jugador en el código.
- Límite: sin impacto de rendimiento.

## Criterios de aceptación
- [x] CA-11: GIVEN `p` = 0,25 WHEN la tirada es 0,2499 THEN emite `die(settler, natural_causes)`; con 0,25 exacto y con 0,2501, no. — `DailyDeathRollTests.IsFatal_WithAChanceOfAQuarter_IsTrueOnlyStrictlyBelowIt` y `Run_WithASureDeath_SendsDieWithTheNaturalCausesCause`
- [x] GIVEN `natural_causes` WHEN se pide su código THEN es 1; `water_deprivation`, `food_deprivation` y `heat_deprivation` siguen siendo 2, 3 y 4. — `DieHandlerTests.Die_WithACauseOfTheBaseGame_StoresItsStableCode`
- [x] GIVEN un `die` con la causa `risk` WHEN se comprueba su forma THEN se rechaza como causa desconocida. — `DieHandlerTests.Emit_WithACauseThatIsNotKnown_Throws("risk")`

## Notas de implementación
- `DeathCauses.Risk` se renombra a `DeathCauses.NaturalCauses`.
- El estado guarda el código: el hash no cambia.

## Fuera de alcance
- Historia 029: los textos. Historia 011: causas de mods.

## Archivos
- src/Simulation/Settlers/Lifecycle/DieCommand.cs
- src/Simulation/Settlers/Lifecycle/LifecycleDailyProcess.cs
- tests/Simulation.Tests/Settlers/Lifecycle/DailyDeathRollTests.cs
- tests/Simulation.Tests/Settlers/Lifecycle/DieHandlerTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Settlers/Lifecycle/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): con solo la firma `DeathCauses.NaturalCauses`,
`dotnet test TheGrass.sln --filter "FullyQualifiedName~DailyDeathRollTests|FullyQualifiedName~DieHandlerTests"` → 13 con error, 29 superados.
- `DailyDeathRollTests.Run_WithASureDeath_SendsDieWithTheNaturalCausesCause` y `Run_WithAMortalityFreeAgeOf30_…(30, 1)`: `Expected: 0, Actual: 1` (`natural_causes` no tiene código y el sorteo aún emite `risk`).
- `DieHandlerTests.Die_WithACauseOfTheBaseGame_StoresItsStableCode("natural_causes", 1)` y otros 9 que emiten la causa: `ArgumentException : … 'natural_causes' is not a cause of death`.
- `DieHandlerTests.Emit_WithACauseThatIsNotKnown_Throws("risk")`: `No exception was thrown`.
**Verde final** (lo rellena /dev-story): `dotnet test TheGrass.sln` → Simulation 3854 y Presentation 598 superados, 0 con error · `dotnet build` sin warnings · `dotnet format --verify-no-changes` OK.

**Desviaciones**: soak aplazado (no existe SimCli).
**Decisiones propias**: en los casos de causa desconocida, `"Risk"` (mayúscula) pasa a `"Natural_causes"` y se añade `"risk"`; CA-96 comprueba ahora también la causa (`DailyDeathRollTests.cs`).

## Revisión de código
Fecha: 2026-12-08 · Veredicto: APPROVED · Archivos: `DieCommand.cs`, `LifecycleDailyProcess.cs`, `DailyDeathRollTests.cs`, `DieHandlerTests.cs`
Sin cambios obligatorios ni sugerencias.

## Dependencias
- Depende de: 009, 010 (Hechas). No comparte archivos de código con la 027, pero sí `DailyDeathRollTests.cs` (y quizá `DieHandlerTests.cs`): se hace después de ella, no en paralelo.
- Desbloquea: 029

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Aplazado: no existe SimCli.)
- [x] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A: no cambia nada visible.)
- [x] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-08 («Cierra así») · **Criterios**: 3 de 3 (aplazados: ninguno) · **Desviaciones**: soak aplazado, no existe SimCli · **Evidencias**: `DailyDeathRollTests` y `DieHandlerTests`; tras `git merge main` (sin cambios), build sin warnings, format OK y tres pasadas de `dotnet test TheGrass.sln` con 3854 de Simulation y 598 de Presentation en verde; `0dc92973` (test) antes que `2a288d68` (feat)
**Revisión**: /revisar-codigo APPROVED, sin sugerencias; es autorrevisión de la misma sesión que implementó, sin contexto limpio · **Captura revisada por**: N/A
**Deuda nueva**: ninguna

## Decisiones fuera del diseño
- El caso de causa desconocida `"Risk"` pasa a `"Natural_causes"` (`DieHandlerTests.cs`) · se queda, 2026-12-08
- Se añade `"risk"` como causa rechazada (`DieHandlerTests.cs`) · se queda, 2026-12-08
- CA-96 comprueba también la causa (`DailyDeathRollTests.cs`) · se queda, 2026-12-08
