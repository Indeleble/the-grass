# Historia 026: Deuda del orden de procesos

> **Épica**: bucle-y-hash (`production/epics/bucle-y-hash.md`)
> **Estado**: En curso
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
- [ ] TD-083: `InPhase` no crea objetos en cada llamada.
- [ ] TD-084: `ProcessDescriptor` copia `After` y `Before`; cambiarlas después no afecta, y la igualdad compara su contenido.
- [ ] TD-085: un valor de `Cadence` o `Anchor` fuera del enumerado se rechaza.
- [ ] TD-086: una combinación de fase y cadencia incoherente con ADR-0002 se rechaza nombrando el proceso.
- [ ] TD-087: una arista de fase 3 entre `DayClose` y `DeferredDayClose` sin garantía de orden se rechaza. Si ADR-0002 la admite expresamente, se documenta en vez de rechazarla y se marca `[PREGUNTA]`.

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
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/bucle-y-hash/historia-005-orden-de-procesos.md
- Desbloquea: nada; las historias 006 y 009 la dan por hecha

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
