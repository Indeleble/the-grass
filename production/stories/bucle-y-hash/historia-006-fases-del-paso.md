# Historia 006: Las fases del paso y su contexto

> **Épica**: bucle-y-hash (`production/epics/bucle-y-hash.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: sesion/cadena-bucle
> **Versión del manifiesto**: 2026-12-03c
> **Última actualización**: 2026-12-10

## Contexto
**Especificación**: `docs/10-sistemas/partida/tiempo/especificacion.md` (estado: aprobado), regla 12
**Pruebas**: `docs/10-sistemas/partida/tiempo/pruebas.md`, CA-23g, CA-23h (a, b), CA-23e2
**Requisitos**: TR-tiempo-012
**ADR**: ADR-0002 — Bucle, fases, orden y hash (estado: aprobado), D2; ADR-0003 (fase 1)
**Resumen del ADR**: fases 0–7; la fecha del inicio del paso queda fija para las fases 1 a 4; el contador suma al terminar la fase 2; cada proceso escribe solo su estado.
**Versión del ADR**: ADR-0002 2026-12-01; ADR-0003 2026-11-30
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: fases fijas; un proceso escribe solo el estado de su sistema; los procesos por paso aplican `StepSeconds`.
- Prohibido: partir un paso; leer reloj, fps, hilos o velocidad dentro de un paso.
- Límite: paso normal sin agua p99 ≤ 4 ms (1.000 colonos); aquí se anota el coste del bucle vacío.

## Criterios de aceptación
- [x] CA-23g (c, e): en el paso que empieza a las 23:59 del día 15 de primavera los procesos de la fase 2 leen la fecha del inicio; el contador cuenta el paso k solo desde la fase 3; los de la fase 2 leen los días naturales del inicio y la fase 6 los del final. — `Run_PhasesOneToFour_ReadTheDateOfTheStartOfTheStep`, `Run_Counter_CountsTheStepFromPhaseThree`, `Run_PhasesFiveAndSix_ReadTheDateOfTheEndOfTheStep`
- [x] CA-23g (b, d) y CA-23b (con un proceso falso): lo escrito por una orden de la fase 1 y por un proceso anterior de la fase 2 se lee en el mismo paso; un comando de un proceso se aplica en la fase 1 de k + 1. — `Run_Order_IsReadByThePerStepProcessesOfTheSameStep`, `Run_WriteOfAnEarlierProcess_IsReadByALaterOneInTheSameStep`, `Run_CommandOfAProcess_AppliesInPhaseOneOfTheNextStep`
- [x] CA-23e2: un proceso que intenta cambiar el estado de otro sistema solo puede hacerlo por comando, que se aplica en k + 1. — `Run_ProcessOfAnotherSystem_ChangesItOnlyThroughACommandOfTheNextStep`
- [x] Determinismo: dos ejecuciones con procesos falsos dan el mismo estado. — `Run_SameProcessesAndOrders_GiveTheSameState`, `Run_History_IsTheExpectedOne`

## Notas de implementación
- La garantía de escritura propia es por construcción: un proceso recibe del resto interfaces de solo lectura; el «sumidero de errores» de CA-23e2 queda para quien lo especifique. (confirmado por el usuario, 2026-12-05: sin detección de escrituras en ejecución)
- Las fases 5, 6 y 7 son huecos con interfaces que rellenan clima, avisos y publicación.
- De la revisión de la historia 005 (sugerencia 1, TD-083): `ProcessSchedule.InPhase` crea una lista y su envoltorio en cada llamada; precalcularlas por fase en `Build`, o pedirlas una vez y guardarlas, antes de usarlas en cada paso.
- De la revisión de la historia 005 (sugerencia 4, TD-086): no se comprueba la coherencia entre fase y cadencia de un `ProcessDescriptor`.
- Deuda asignada (triaje 2026-12-04): TD-084 (`ProcessDescriptor` guarda `After` y `Before` sin copiarlas) y TD-085 (acepta valores de `Cadence` y `Anchor` fuera del enumerado). Si con ello pasa de 6 archivos, la deuda sale a otra historia.

## Fuera de alcance
- Historia 007: anuncios y fase 5. 008: fase 4. 009: pasos diarios.

## Archivos
- src/Simulation/Loop/StepContext.cs
- src/Simulation/Loop/IStepProcess.cs
- src/Simulation/Loop/SimulationStep.cs
- tests/Simulation.Tests/Loop/SimulationStepTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit en `tests/Simulation.Tests/Loop/`, escrito antes que la implementación y en verde; /soak-test cuando exista SimCli.
**Fallo inicial** (lo rellena /dev-story): con `SimulationStep.Run()` vacío, 20 de 21 casos de `SimulationStepTests` en rojo (listas vacías, estado y fecha sin avanzar, constructor que no lanza). El de doble ejecución pasaba porque dos historias vacías son iguales; lo cubre `Run_History_IsTheExpectedOne`.
**Verde final** (lo rellena /dev-story): `dotnet test TheGrass.sln` 4290 (Simulation) + 605 (Presentation), sin fallos; `dotnet format --verify-no-changes` limpio.
**Coste del bucle vacío**: 0,86 µs por paso y 0 B por paso (Release, 1.000.000 de pasos sin procesos, test temporal no guardado).
**Desviaciones**: /soak-test aplazado (no existe SimCli). Un archivo más que los previstos: `src/Simulation/Loop/IStepPublisher.cs` (fase 7). `Announcement` y `Partitions` del `StepContext` de ADR-0002 no se añaden (historias posteriores). La cadencia diferida se rechaza al construir el paso hasta que exista su ejecución.

## Dependencias
- Depende de: production/stories/bucle-y-hash/historia-002-reloj-y-calendario.md; historia-005-orden-de-procesos.md; production/stories/comandos/historia-004-resultados-y-rechazos.md
- Desbloquea: historias 007 a 011 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Aplazado: no existe SimCli.)
- [x] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A: nada visible.)
- [ ] /revisar-codigo aprobado. (No ejecutada: autorrevisión.)

## Revisión de código
Fecha: 2026-12-10 · Veredicto: APPROVED WITH SUGGESTIONS (autorrevisión) · Archivos: `SimulationStep.cs`, `StepContext.cs`, `IStepProcess.cs`, `IStepPublisher.cs`, `SimulationStepTests.cs`
1. Un proceso declarado en la fase `Commands` se ejecuta tras aplicar la cola; ni ADR-0002 D2 lo prevé ni hay test — Consecuencia: un proceso podría escribir estado en la fase 1 sin que nada lo avise — Propuesta: deuda (disparador: primer proceso declarado en `Commands`, o historia 009). Anotada como TD-308.

## Notas de cierre
**Cerrada**: 2026-12-10 · **Criterios**: 4 de 4 · **Desviaciones**: soak aplazado (no existe SimCli, aceptada por el usuario); sin `/revisar-codigo`, solo autorrevisión sin contexto limpio (aceptada); manifiesto de la cabecera (2026-12-03c) anterior al vigente; un archivo más que los previstos (`IStepPublisher.cs`) · **Evidencias**: `tests/Simulation.Tests/Loop/SimulationStepTests.cs`; al cerrar, build sin avisos, format limpio y 4492 (Simulation) + 605 (Presentation) tests en verde
**Revisión**: APPROVED WITH SUGGESTIONS (autorrevisión) · **Captura revisada por**: N/A
**Deuda**: TD-083 a TD-086, que citan las notas de implementación, ya estaban cerradas (bucle-y-hash 026); comprobado en `ProcessDescriptor`. Nueva: TD-308.

## Decisiones fuera del diseño
- `SimulationStep` ejecuta las fases 0–7, con la cola de comandos en la fase 1 (`SimulationStep.cs`) · se queda, 2026-12-10
- La fase 7 es el puerto `IStepPublisher` (`IStepPublisher.cs`) · se queda, 2026-12-10
- La cadencia diferida se rechazaba al construir el paso hasta que la 009 la ejecuta (`SimulationStep.cs`) · se queda, 2026-12-10
