# Historia 005: Descriptores de proceso y orden topológico

> **Épica**: bucle-y-hash (`production/epics/bucle-y-hash.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/dev-bucle-005
> **Versión del manifiesto**: 2026-12-04c
> **Última actualización**: 2026-12-04

## Contexto
**Especificación**: `docs/10-sistemas/partida/tiempo/especificacion.md` (estado: aprobado), regla 12 y «Pendiente de arquitectura» (órdenes y repetición)
**Pruebas**: `docs/10-sistemas/partida/tiempo/pruebas.md`, CA-23g (a)
**Requisitos**: TR-tiempo-008, TR-tiempo-013
**ADR**: ADR-0002 — Bucle, fases, orden y hash (estado: aprobado), D4
**Resumen del ADR**: cada proceso declara ID `<sistema>.<proceso>`, fase, cadencia, antes/después y ancla; orden topológico por fase con desempate ordinal; ciclo, ID inexistente o ancla doble fallan al arrancar.
**Versión del ADR**: 2026-12-01
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: `ProcessDescriptor` con ID estable; orden topológico con desempate ordinal.
- Prohibido: fijar el orden por registro o carga.
- Límite: sin presupuesto propio.

## Criterios de aceptación
- [x] CA-B005-1 (CA-23g a): GIVEN tres procesos «agua», «río» y «rescate de caminos» (ancla `último`) registrados en orden inverso THEN el orden es agua, río, rescate. — `Build_WaterRiverAndAnchoredRescueRegisteredInReverse_RunsInDeclaredOrder`
- [x] CA-B005-2: GIVEN procesos sin dependencias, también `prueba.x_` y `prueba.x1` (par en el que la comparación ordinal y la cultural difieren), THEN el desempate es ordinal (`prueba.x1` antes que `prueba.x_`) y la lista es la misma con cualquier orden de registro; la lista de un conjunto de descriptores falsos con las aristas de D4 coincide con una lista dorada. — `Build_ProcessesWithoutEdges_AreOrderedByOrdinalComparisonInAnyRegistrationOrder`, `Build_FakeProcessesWithTheEdgesOfTheDesign_MatchTheGoldenListInAnyRegistrationOrder`
- [x] CA-B005-3: GIVEN un ciclo, un «después de» a un ID inexistente, dos anclas iguales en una fase o un ID repetido THEN error de arranque (`InvalidOperationException`) que nombra los procesos. — `Build_Cycle_…`, `Build_AfterAnUnknownId_…`, `Build_BeforeAnUnknownId_…`, `Build_TwoEqualAnchorsInAPhase_…`, `Build_RepeatedId_…`
- [x] Tipo de valor: ID vacío o sin la forma `<sistema>.<proceso>` → `ArgumentException`; una arista entre fases distintas es un error; `default` de `StepPhase` (0) no es una fase válida y se rechaza. Aristas entre fases = error (decidido por el usuario, 2026-12-04). — `Descriptor_IdNotOfTheForm_…`, `Build_EdgeBetweenPhases_…`, `Descriptor_ValueThatIsNotAPhase_…`

## Notas de implementación
- Los descriptores se declaran en código. La lista dorada del MVP la fijan las épicas de cada sistema al registrar sus procesos reales.
- Nota posterior de ADR-0002 (2026-12-03): la lista dorada incluye `avisos.inundaciones` y `avisos.reinicio_estacion` (fase 3, diferidos) y `avisos.resolver` (fase 6).
- Decidido por el usuario (2026-12-04): el ID sigue los ADR (ADR-0005 y ADR-0007, que cita D4): ASCII en minúsculas y «_». «Z» no puede ser un ID y se rechaza; el desempate ordinal se prueba con `prueba.x1` antes que `prueba.x_`.

## Fuera de alcance
- Historia 006: ejecutar las fases.

## Archivos
- src/Simulation/Loop/ProcessDescriptor.cs
- src/Simulation/Loop/ProcessSchedule.cs
- src/Simulation/Loop/GlobalSuppressions.cs (CA1716 sobre el espacio de nombres `Loop`, fijado por ADR-0002)
- tests/Simulation.Tests/Loop/ProcessScheduleTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Loop/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
`dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~TheGrass.Simulation.Tests.Loop" --logger "console;verbosity=minimal"` (solo firmas; compila)
```
Con error TheGrass.Simulation.Tests.Loop.ProcessScheduleTests.Build_RepeatedId_ThrowsNamingIt
 System.NotImplementedException : The method or operation is not implemented.
   at TheGrass.Simulation.Loop.ProcessDescriptor..ctor(...)
Con error ...ProcessScheduleTests.Descriptor_IdNotOfTheForm_ThrowsArgumentException(id: "agua paso")
 Expected: typeof(System.ArgumentException)
 Actual:   typeof(System.NotImplementedException)
```
Los demás tests nuevos fallan igual (`NotImplementedException` en el constructor de `ProcessDescriptor`).
**Verde final** (lo rellena /dev-story):
`dotnet test tests/Simulation.Tests --logger "console;verbosity=minimal"` → 1271 superados, 0 con error · `dotnet build`: 0 advertencias, 0 errores · `dotnet format --verify-no-changes`: sin cambios.

## Desviaciones
- Soak: aplazado hasta que exista SimCli (decisión del usuario, 2026-12-04). Aceptada.
- Implementada en la propia sesión, sin agente especialista (`.claude/rules/sesiones.md`, ahorro de tokens).
- `/story-readiness` no consta ejecutado.

## Dependencias
- Depende de: production/stories/numeros-exactos/historia-001-ratio-exacto.md
- Condición previa (permiso del usuario, **concedido el 2026-12-04**): crear las carpetas nuevas `src/Simulation/Loop/` y `tests/Simulation.Tests/Loop/`.
- Desbloquea: historia 006 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (No ejecutado: no existe SimCli; desviación aceptada.)
- [x] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A: no cambia nada visible.)
- [x] /revisar-codigo aprobado. (APPROVED WITH SUGGESTIONS, sin cambios obligatorios.)

## Notas de cierre
**Cerrada**: 2026-12-04 · **Criterios**: 4 de 4 (aplazados: ninguno) · **Desviaciones**: soak no ejecutado (no existe SimCli), aceptada por el usuario; `GlobalSuppressions.cs` añadido a «Archivos» durante el desarrollo, dentro del límite de 6, aceptado; avisos de la revisión anotados como deuda técnica (TD-083 a TD-090).
**Evidencias**: tras traer `main`, `dotnet build` 0 advertencias y 0 errores, `dotnet test tests/Simulation.Tests` 1332 superados y 0 con error, `dotnet format --verify-no-changes` sin cambios; commit de test (547f6f0) anterior al de implementación (e5fe31b).
**Revisión**: /revisar-codigo APPROVED WITH SUGGESTIONS (ejecutada en la sesión de desarrollo), sin cambios obligatorios · **Captura revisada por**: N/A
**CA-B005-2**: texto corregido al cerrar. El original pedía «Z» y «a» como IDs; el usuario decidió (2026-12-04) seguir los ADR (IDs en ASCII minúsculas y «_»). El desempate ordinal se prueba con `prueba.x1` antes que `prueba.x_`. No se tocan la especificación ni los ADR.

## Decisiones fuera del diseño
- El ID es `<sistema>.<proceso>` en ASCII minúsculas, dígitos y «_», empezando cada parte por letra (`ProcessDescriptor.IdForm`) · se queda, 2026-12-04
- Una arista entre fases distintas es un error de arranque (`ProcessSchedule.RejectUnusableEdge`) · se queda, 2026-12-04
- Una fase fuera del enumerado, incluido 0, se rechaza (`ProcessDescriptor`) · se queda, 2026-12-04
- Un ancla equivale a una arista con todos los demás procesos de su fase; si otra arista la contradice, es un ciclo (`ProcessSchedule.AddAnchorEdges`) · se queda, 2026-12-04
- El mismo ancla en fases distintas se admite, y la misma arista declarada desde los dos extremos no es un ciclo (`ProcessSchedule`) · se queda, 2026-12-04
