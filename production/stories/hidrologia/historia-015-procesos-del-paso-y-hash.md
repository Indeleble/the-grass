# Historia 015: Procesos del paso y hash del agua

> **Épica**: hidrologia (`production/epics/hidrologia.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Núcleo
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: sesion/r76-hidrologia
> **Versión del manifiesto**: 2026-12-12b (implementada con 2026-12-08b)
> **Última actualización**: 2026-12-13

## Contexto
**Condición previa: permiso del usuario** (`src/Simulation/Water/`).
**Especificación**: `docs/10-sistemas/agua/hidrologia/especificacion.md` (aprobado), F0 y regla 17
**Pruebas**: `pruebas.md` (en borrador), CA-22a, CA-18e (publicación por celda)
**Requisitos**: TR-agua-005, TR-agua-007
**ADR**: ADR-0002 — Bucle y determinismo (aprobado), D3, D4, D7, D11; ADR-0001 D13
**Resumen del ADR**: subfases `water.inputs`, `water.step` y `water.publish`; cada proceso declara su `ProcessDescriptor`; el estado del agua entra en el hash.
**Versión del ADR**: la vigente al empezar
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: ID `<system>.<name>`; xxHash64 por sistema.
- Prohibido: que otro sistema lea el solver.
- Límite: paso sin agua con coste casi nulo.

## Criterios de aceptación
- [x] Los tres procesos corren en la fase 2 en el orden 2a, 2b, 2c; los comandos de la fase 1 se ven en el agua del mismo paso. — `Step_RunsTheWaterOfTheWorldStep_AndPublishesAfterIt`, `CommandsOfPhaseOne_AreInTheWaterOfTheSameStep`, `RequestsInAnyOrder_CloseInCanonicalOrder_WithTheDepositsSummedByCell`, `RequestsOfAStep_AreClosedOnce`, `StormOfAStep_FallsInThatStep`, `River_EntersAndLeavesTheMapInEveryStep`
- [x] La publicación da el resumen del paso k − R y, bajo petición en p, la lámina a partir de p + R, con su número de paso. — `Publication_GivesTheSummaryOfStepKMinusR`, `SheetAskedForInStepP_IsPublishedFromStepPPlusR`, `WaterOfAnotherStep_IsRejected`
- [x] El hash incluye lámina, caudales (por sus bits), entradas y resúmenes pendientes; dos mundos con la misma semilla dan el mismo hash (CA-22a). — `SameWorldAndOrders_GiveTheSameHash` y los siete `Hash_Includes…`/`Hash_ReadsTheFlowsByTheirBits` (lámina, caudal ±0, resto por cara, resúmenes pendientes, peticiones sin cerrar, restos del río y de las entradas, lámina pedida). CA-22a de un año en dos procesos queda para /soak-test.
- [x] Un test de `WaterProcessesTests` fija la lista dorada `water.inputs`, `water.step`, `water.publish` en un mundo de prueba. — `Processes_RunFirstInPhaseTwo_InTheOrderInputsStepPublish`

## Notas de implementación
- El resto por cara (`WaterState.RemainderAt`) es estado y entra en el hash junto con los caudales (decisión D9 del 2026-12-12; agua-nucleo §2).
- Los procesos, el hash y el guardado se montan en la partida en montaje 018 (ADR-0029 D4); ningún host los registra por su cuenta. Aquí, mundo de prueba.
- CA-22a incluye además suelo, acuífero y días sin lámina: sus historias amplían `WaterStateHashing`.

## Fuera de alcance
- 016: guardado.

## Archivos
- src/Simulation/Water/WaterProcesses.cs (nuevo: `WaterInputSources`, `WaterRequests`, `WaterProcesses` y los tres procesos)
- src/Simulation/Water/WaterPublication.cs (nuevo)
- src/Simulation/Water/WaterStateHashing.cs (nuevo)
- src/Simulation/Water/WaterSimulation.cs (`NextStep`, `ReadDelaySteps`, `RequestSheet`, `TryTakeSheet`)
- tests/Simulation.Tests/Water/WaterProcessesTests.cs (nuevo)

4 archivos de 6, sin contar el de test.

## Decisiones propias
1. ID del sistema en el hash: `water` (nuevo; va al glosario por la principal). `[PREGUNTA: aplicada la recomendada]`
2. `water.step` atiende la cola del agua en línea (`BeginStep` y `Advance` hasta acabar), como SimCli y los tests de ADR-0002 D7; la cola hacia el hilo principal con el solver de GPU es de la historia 029. `[PREGUNTA: aplicada la recomendada]`
3. `water.step` exige que el agua esté en el mismo paso que el mundo (`InvalidOperationException` si no): así el resumen k − R lleva el número de paso del mundo. Consecuencia para montaje 018: la instantánea inicial debe tener `NextStep` = primer paso del mundo (`StepCount + 1`), no el 0 de `WaterSnapshot.Initial`.
4. Peticiones (`WaterRequests`): dos con la misma clave se suman (extracción: celda, sistema, quien pide; traslado: además destino; aporte: celda). Dos traslados con la misma fuente, sistema y quien pide pero otro destino los rechaza `WaterStepInput` al cerrar el paso. Las pedidas en la fase 1 de k entran en k; las de las fases 2 y 3 después de 2a, en k + 1.
5. Lámina: una petición se atiende en la 2c siguiente; si hay otra pendiente, en la 2c del paso en que esa se publica. Si a p + R la lámina no ha llegado, `InvalidOperationException` (la gemela la da al momento; la espera de la de GPU es de 029).
6. Las ediciones de cota salen de `TerrainChangeSet` solo si su `Step` es el del paso: si `terrain.changes` no está montado, no hay ediciones (montaje 018 debe registrarlo).
7. En el hash del agua entran, en este orden: siguiente paso, lámina por celda, caudal (por sus bits) y resto por cara, los R resúmenes pendientes (trozos, servidos, entrada del río y salida), `RiverInflow.Remainder`, `RiverBoundary.Remainder`, las peticiones sin cerrar (en forma cerrada) y la lámina pedida (si se quiere, paso pedido y lámina ya llegada).

## Notas para otras historias
- 016 (guardado): guardar lo mismo que entra en el hash, incluida la lámina pedida y llegada; `Published` tras cargar sigue siendo nulo hasta la 2c del primer paso (deuda de la 008: no afecta a quien lee después de 2c; un lector de la fase 1 del primer paso tras cargar vería nulo).
- 018 (montaje): registrar `WaterProcesses.All` y `State`, `terrain.changes` y la instantánea con `NextStep` alineado; `read_delay_steps` de `data/` va a la instantánea inicial (nota de la 008).
- 029: cola del agua al hilo principal y espera de la lámina de GPU.

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit antes que la implementación; /soak-test cuando haya línea base.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~WaterProcessesTests"` — los 18 tests fallan con `System.NotImplementedException` (solo firmas en `WaterProcesses` y `WaterPublication`):
```
Con error! - Con error:    18, Superado:     0, Omitido:     0, Total:    18
```
**Verde final** (lo rellena /dev-story): `dotnet build TheGrass.sln` sin warnings; `dotnet format --verify-no-changes` sin cambios; `dotnet test tests/Simulation.Tests` — 7624 superados, 0 fallan (41 min); `dotnet test tests/Presentation.Tests` — 1128 superados, 1 falla: `PatternValidatorTests.ExamplePattern_ValidatesInUnder50MicrosecondsOnAverage` (test de tiempo; aislado pasa en 691 ms; ajeno a esta historia, que no toca Presentation). Sin soak (decisión de la principal; CA-22a de un año queda para /soak-test).

## Dependencias
- Depende de: production/stories/hidrologia/historia-006-entradas-y-extracciones.md; historia-008-retardo-y-estado-exportable.md; production/stories/bucle-y-hash/historia-006-fases-del-paso.md; production/stories/bucle-y-hash/historia-011-hash-del-mundo-y-ejecutor-en-linea.md
- Desbloquea: historias 016, 025 y 029 de esta épica; production/stories/montaje/historia-018-agua-en-la-raiz.md

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde (salvo el test de tiempo de Presentation, intermitente y ajeno). El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Sin soak en esta sesión; los procesos aún no están montados en la raíz: montaje 018.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [x] /revisar-codigo aprobado.

## Revisión de código
**Veredicto**: APROBADA con sugerencias (misma sesión, 2026-12-13).
- Arquitectura: solo `Simulation`, sin Godot; el agua escribe solo su estado y lee terreno y clima por interfaces de lectura. Nadie lee el solver: la publicación da resumen y lámina con su número de paso (D13.4).
- Determinismo: peticiones cerradas por clave con `OrderBy` estable, sin `Dictionary` recorrido; el hash escribe las peticiones en forma cerrada, así que el orden de llegada no lo cambia (probado). Sin reloj ni números de diseño en el código.
- TDD: test (6879d248) antes que la implementación; dos correcciones de los propios tests en el commit `feat` (orden canónico de aportes y un caudal sin fracción que no dejaba probar el resto del río), anotadas.
- Código limpio: métodos cortos; `WaterRequests.WriteState` ronda las 30 líneas (tres bloques de escritura iguales en forma), aceptable.
- Sugerencias pendientes (no bloquean):
  1. Un traslado repetido con otro destino tumba el paso en 2a; si un sistema puede emitirlo, rechazarlo al pedir con un aviso (cuando exista el primer emisor de traslados, riego).
  2. `water.step` atiende en línea: con el solver de GPU y el ejecutor en hilo violaría «nunca `IWaterSolver` de GPU desde el hilo de simulación»; 029 tiene que poner la cola antes de montarlo.
  3. `WaterStateHashing` exporta la lámina entera en cada hash (copia); bien a las 12:00 y 24:00, revisar si SimCli pide hash por paso en mapas grandes.

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)
