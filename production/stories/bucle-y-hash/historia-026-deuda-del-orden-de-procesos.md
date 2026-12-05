# Historia 026: Deuda del orden de procesos

> **Épica**: bucle-y-hash (`production/epics/bucle-y-hash.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/dev-bucle-026
> **Versión del manifiesto**: 2026-12-04c
> **Última actualización**: 2026-12-05

## Contexto
**Especificación**: `docs/10-sistemas/partida/tiempo/especificacion.md` (estado: aprobado), orden de los procesos
**Pruebas**: criterios de ADR-0002
**Requisitos**: TR-determinismo-001
**ADR**: ADR-0002 (estado: aprobado), orden de procesos
**Resumen del ADR**: los procesos se declaran con fase, cadencia y aristas, y el orden se valida al arrancar.
**Versión del ADR**: 2026-12-01
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: orden validado al arrancar, con error que nombra el proceso.
- Prohibido: cambiar el orden que hoy se obtiene para declaraciones válidas.
- Límite: sin presupuesto propio.

## Criterios de aceptación
- [x] TD-083: `InPhase` no crea objetos en cada llamada. — `InPhase_CalledAgain_ReturnsTheSameListWithoutAllocating`
- [x] TD-084: `ProcessDescriptor` copia `After` y `Before`; cambiarlas después no afecta, y la igualdad compara su contenido. — `Descriptor_ListsChangedAfterwards_KeepsTheDeclaredContent`, `Descriptor_ExposedLists_CannotBeWritten`, `Equals_*`
- [x] TD-085: un valor de `Cadence` o `Anchor` fuera del enumerado se rechaza. — `Descriptor_ValueThatIsNotACadence_ThrowsNamingTheProcess`, `Descriptor_ValueThatIsNotAnAnchor_ThrowsNamingTheProcess`
- [x] TD-086: una combinación de fase y cadencia incoherente con ADR-0002 se rechaza nombrando el proceso. — `Descriptor_CadenceThatThePhaseDoesNotRun_ThrowsNamingTheProcess`, `Descriptor_CadenceThatThePhaseRuns_IsAccepted`
- [x] TD-087: una arista de fase 3 entre `DayClose` y `DeferredDayClose` sin garantía de orden se rechaza. Si ADR-0002 la admite expresamente, se documenta en vez de rechazarla y se marca `[PREGUNTA]`. — `Build_EdgeBetweenDayCloseAndDeferred_ThrowsNamingBoth`, `Build_EdgesWithinEachDailyCadence_AreAccepted` (ADR-0002 no la admite expresamente)

## Notas de implementación
- Origen: triaje de deuda del 2026-12-04; adelantada el 2026-12-05 (decisión del usuario: centrarse en la deuda).

## Fuera de alcance
- Fases del paso (historia 006) y pasos diarios y diferidos (historia 009).

## Archivos
- src/Simulation/Loop/ProcessDescriptor.cs
- src/Simulation/Loop/ProcessSchedule.cs
- tests/Simulation.Tests/Loop/ProcessScheduleTests.cs
- tests/Simulation.Tests/Loop/ProcessDescriptorTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Loop/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~TheGrass.Simulation.Tests.Loop"` (68 casos; 22 fallan contra el código anterior: 21 en esa ejecución y `Descriptor_ExposedLists_CannotBeWritten` al ejecutarlo solo tras pasarle listas escribibles). Pasan desde el principio las guardas de lo que no debe cambiar (combinaciones aceptadas, aristas dentro de una cadencia, desigualdad).
```
InPhase_CalledAgain_ReturnsTheSameListWithoutAllocating            Expected: 0  Actual: 664000
Descriptor_ListsChangedAfterwards_KeepsTheDeclaredContent          Expected: "prueba.antes"  Actual: "prueba.otro"
Descriptor_ExposedLists_CannotBeWritten                            Assert.True() Failure  Actual: False
Equals_SameContentInDifferentLists_IsEqualWithTheSameHashCode      Assert.Equal() Failure: Values differ
Descriptor_ValueThatIsNotACadence_ThrowsNamingTheProcess           Assert.Throws() Failure: No exception was thrown
Descriptor_ValueThatIsNotAnAnchor_ThrowsNamingTheProcess           Assert.Throws() Failure: No exception was thrown
Descriptor_CadenceThatThePhaseDoesNotRun_ThrowsNamingTheProcess    Assert.Throws() Failure: No exception was thrown
Build_EdgeBetweenDayCloseAndDeferred_ThrowsNamingBoth              Assert.Throws() Failure: No exception was thrown
```
**Verde final** (lo rellena /dev-story): `dotnet test tests/Simulation.Tests` — 1781 pasan, 0 fallan · `dotnet build` sin warnings · `dotnet format --verify-no-changes` OK. Los tests `InPhase_ValueThatIsNotAPhase_IsEmpty` y `Equals_SameEdgesDeclaredInAnotherOrder_IsNotEqual` se añadieron en la revisión como guardas (pasan desde el principio).

## Desviaciones
- /soak-test aplazado hasta que exista SimCli (decisión del usuario): desviación aceptada.
- /story-readiness no se ejecutó sobre esta historia antes de implementarla.
- Implementada y revisada por la propia sesión, sin subagentes (ahorro de tokens).

## Decisiones propias
- TD-086 (confirmada por el usuario, 2026-12-05), tabla fase → cadencias: fases 1, 2, 4 y 6, solo `EveryStep`; fase 3, `DayClose` o `DeferredDayClose`; fase 5, `EveryStep` (reloj) o `DayClose` (clima). ADR-0002 no fija las de las fases 1, 4 y 6; los mods de la fase 4 no declaran procesos en el MVP (ADR-0021).
- TD-087 (confirmada por el usuario, 2026-12-05): en la fase 3 se rechaza cualquier arista entre las dos cadencias, también la de un diferido «después de» un cierre del día (el tiempo ya la cumple, pero no la arista). Consecuencia: `caminos.reinicio_estacion`, que va después de la evaluación de Inundado, tendrá que declararse diferido, y el paso diario de hidrología, repartirse en un proceso del cierre y otro diferido con identificadores distintos.
- TD-084: la igualdad compara las aristas en el orden declarado; el código hash sale solo del identificador, con el hash estable.
- TD-085 y TD-086 se rechazan en el constructor (`ArgumentException`); TD-087, al construir el orden (`InvalidOperationException`).

## Preguntas abiertas
Ninguna. La tabla fase → cadencias de TD-086 y el alcance del rechazo de TD-087 (las dos direcciones) quedan confirmados por el usuario (2026-12-05); la principal añade una nota en ADR-0002.

## Dependencias
- Depende de: production/stories/bucle-y-hash/historia-005-orden-de-procesos.md
- Desbloquea: nada; las historias 006 y 009 la dan por hecha

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (No ejecutado: no existe SimCli; desviación aceptada.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A: no cambia lo visible.)
- [x] /revisar-codigo aprobado (2026-12-05, APPROVED WITH SUGGESTIONS, sin cambios obligatorios).

## Notas de cierre
**Cerrada**: 2026-12-05 · **Criterios**: 5 de 5 (aplazados: ninguno) · **Desviaciones**: soak no ejecutado (no existe SimCli) y /story-readiness no ejecutado, ambas aceptadas por el usuario · **Evidencias**: `dotnet build` sin warnings; `dotnet test tests/Simulation.Tests` 1781 de 1781; `dotnet format --verify-no-changes` sin cambios; el commit `test(bucle-026)` (87eb54a) precede al `feat` (ef7da17) y el refactor va aparte (c8857fe); sin soak ni captura
**Revisión**: /revisar-codigo APPROVED WITH SUGGESTIONS (ejecutado en la sesión de desarrollo), sin cambios obligatorios. Sugerencia 1 (lista dorada con cadencias que no son las reales): la principal la anota en la historia 009. Sugerencia 2: descartada · **Captura revisada por**: N/A
## Decisiones fuera del diseño
- TD-086: tabla fase → cadencias (`src/Simulation/Loop/ProcessDescriptor.cs`) · se queda, confirmada por el usuario, 2026-12-05
- TD-087: se rechaza en la fase 3 cualquier arista entre `DayClose` y `DeferredDayClose`, en las dos direcciones (`src/Simulation/Loop/ProcessSchedule.cs`) · se queda, confirmada por el usuario, 2026-12-05
- TD-084: la igualdad compara las aristas en el orden declarado y el código hash sale solo del identificador (`ProcessDescriptor.cs`) · se queda; sin pregunta individual, entra con el cierre pedido por el usuario, 2026-12-05
- TD-085 y TD-086 se rechazan con `ArgumentException` en el constructor; TD-087, con `InvalidOperationException` al construir el orden · se queda; sin pregunta individual, entra con el cierre pedido por el usuario, 2026-12-05
