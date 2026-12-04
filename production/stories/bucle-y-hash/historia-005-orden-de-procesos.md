# Historia 005: Descriptores de proceso y orden topológico

> **Épica**: bucle-y-hash (`production/epics/bucle-y-hash.md`)
> **Estado**: En curso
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
- [x] CA-B005-2: GIVEN procesos sin dependencias, también «Z» y «a», THEN el desempate es ordinal y la lista es la misma con cualquier orden de registro; la lista de un conjunto de descriptores falsos con las aristas de D4 coincide con una lista dorada. — `Build_ProcessesWithoutEdges_AreOrderedByOrdinalComparisonInAnyRegistrationOrder` (con la salvedad sobre «Z» de las notas), `Build_FakeProcessesWithTheEdgesOfTheDesign_MatchTheGoldenListInAnyRegistrationOrder`
- [x] CA-B005-3: GIVEN un ciclo, un «después de» a un ID inexistente, dos anclas iguales en una fase o un ID repetido THEN error de arranque (`InvalidOperationException`) que nombra los procesos. — `Build_Cycle_…`, `Build_AfterAnUnknownId_…`, `Build_BeforeAnUnknownId_…`, `Build_TwoEqualAnchorsInAPhase_…`, `Build_RepeatedId_…`
- [x] Tipo de valor: ID vacío o sin la forma `<sistema>.<proceso>` → `ArgumentException`; una arista entre fases distintas es un error; `default` de `StepPhase` (0) no es una fase válida y se rechaza. `[PREGUNTA: aplicada la recomendada: aristas entre fases = error]` — `Descriptor_IdNotOfTheForm_…`, `Build_EdgeBetweenPhases_…`, `Descriptor_ValueThatIsNotAPhase_…`

## Notas de implementación
- Los descriptores se declaran en código. La lista dorada del MVP la fijan las épicas de cada sistema al registrar sus procesos reales.
- Nota posterior de ADR-0002 (2026-12-03): la lista dorada incluye `avisos.inundaciones` y `avisos.reinicio_estacion` (fase 3, diferidos) y `avisos.resolver` (fase 6).
- `[PREGUNTA: aplicada la recomendada: el ID sigue la convención de ADR-0005 y ADR-0007 (ASCII en minúsculas y «_», que cita D4). «Z» (CA-B005-2) no puede ser un ID y se rechaza; el desempate ordinal se prueba con un par en el que ordinal y cultural difieren («x1» antes que «x_»)]`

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
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
