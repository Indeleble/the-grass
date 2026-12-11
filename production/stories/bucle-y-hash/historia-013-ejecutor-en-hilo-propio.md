# Historia 013: Ejecutor en hilo propio

> **Épica**: bucle-y-hash (`production/epics/bucle-y-hash.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: sesion/r1-bucle
> **Versión del manifiesto**: 2026-12-03c
> **Última actualización**: 2026-12-11

## Contexto
**Especificación**: `docs/10-sistemas/partida/tiempo/especificacion.md` (estado: aprobado), reglas 9 y 11
**Pruebas**: `docs/10-sistemas/partida/tiempo/pruebas.md`, CA-16 (el ejecutor para), CA-24, CA-24b
**Requisitos**: TR-tiempo-006, TR-tiempo-010
**ADR**: ADR-0002 — Bucle, fases, orden y hash (estado: aprobado), D7, D8
**Resumen del ADR**: hilo propio que ejecuta los pasos autorizados; se pueden retirar los no empezados; para tras un paso con aviso crítico nuevo; una excepción detiene el ejecutor y se muestra.
**Versión del ADR**: 2026-12-01
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna en `Simulation`; hilo .NET con Godot mono al cerrar o recargar: sin verificar
**Reglas del manifiesto (esta capa)**:
- Obligatorio: entre hilos solo colas o intercambios seguros; mismo hash que en línea; para tras aviso crítico nuevo.
- Prohibido: llamar a Godot o al solver de GPU desde el hilo de simulación; tragar excepciones.
- Límite: coste de la simulación en el hilo principal ≤ 0,5 ms (se mide con Game).

## Criterios de aceptación
- [x] CA-B013-1: las mismas órdenes en los mismos pasos, en línea y en hilo propio, dan los mismos hashes (criterio 3 de ADR-0002). — `Authorize_SameOrdersAsInline_GivesTheSameHashes`
- [x] CA-B013-2: autorizar hasta k y retirar deja sin ejecutar solo los no empezados; el paso en curso termina; un resultado por paso ejecutado, en orden. — `RevokeNotStarted_DuringAStep_EndsThatStepAndRunsNoMore`, `Authorize_AfterARevoke_Resumes`, `Authorize_UpToAStep_GivesOneResultPerStepInOrder`
- [x] CA-B013-3: con un aviso crítico falso en el paso k no se ejecuta k + 1 aunque esté autorizado; una excepción en un proceso detiene el ejecutor y llega al anfitrión. — `Authorize_PastACriticalAlert_StopsAfterThatStep`, `Authorize_BeforeTheAlertIsTaken_DoesNothing`, `Authorize_AProcessThatThrows_StopsTheRunnerAndReachesTheHost`
- [x] Tipo de valor: autorizar hacia atrás no hace nada; usar el ejecutor tras cerrarlo → `ObjectDisposedException`; `default(StepResult)` no se devuelve (`TryTakeResult` falso). (confirmado por el usuario, 2026-12-05) — `Authorize_UpToAStep_GivesOneResultPerStepInOrder`, `AnyUse_AfterDispose_Throws`

## Notas de implementación
- El hash y el guardado se piden desde el anfitrión y se atienden entre dos pasos. La cola del agua es de la épica del agua.
- La interpolación (TR-tiempo-016) es de la historia 021 y de publicación.

## Fuera de alcance
- Planificador de velocidades (historias 016 a 021).

## Archivos
- src/Simulation/Loop/ThreadedSimulationRunner.cs
- src/Simulation/Loop/ISimulationRunner.cs
- src/Simulation/Loop/SimulationWorld.cs
- tests/Simulation.Tests/Loop/ThreadedRunnerTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit en `tests/Simulation.Tests/Loop/`, escrito antes que la implementación y en verde, sin dependencias de tiempo real; /soak-test.
**Fallo inicial** (2026-12-11): `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~ThreadedRunnerTests"` — 13 con error, 0 superados, todos `System.NotImplementedException : The method or operation is not implemented.`
**Verde final** (2026-12-11): `dotnet test TheGrass.sln` — 5362 (Simulation) + 627 (Presentation), 0 con error; los 13 del ejecutor, repetidos 8 veces sin fallos. Build sin warnings y `dotnet format --verify-no-changes` sin cambios. Soak aplazado: no existe SimCli.

## Desviaciones y decisiones
- Soak no ejecutado (no existe SimCli).
- Tras un paso con aviso crítico, `Authorize` no hace nada hasta que el anfitrión recoge ese resultado, para que una autorización dada antes de saberlo no reanude el mundo. [PREGUNTA: aplicada la recomendada]
- El fallo de un paso llega como `InvalidOperationException` (con el original dentro) desde `Authorize`, `HashState` y, agotados los resultados, `TryTakeResult`; `RevokeNotStarted` no lanza. [PREGUNTA: aplicada la recomendada]
- `HashState` aparca el hilo entre dos pasos y calcula en el hilo que lo pide, en vez de calcularlo el hilo de simulación como dice ADR-0002 D7: mismo estado y mismo hash.
- La espera del agua entre dos pasos (D7) queda para la épica del agua.

## Revisión de código
Fecha: 2026-12-11 · Veredicto: APPROVED WITH SUGGESTIONS (autorrevisión) · Archivos: ThreadedSimulationRunner.cs, ISimulationRunner.cs, SimulationWorld.cs, ThreadedRunnerTests.cs
Build, format y tests en verde; test antes que la implementación; ADR-0002 D7 y D8 cumplidos (ver la desviación de `HashState`); solo cruzan hilos datos bajo cerrojo.
1. `InlineSimulationRunner` no para tras un aviso crítico (D8 dice «el ejecutor se detiene siempre») ni retiene el fallo — Consecuencia: ninguna hoy (no hay avisos); con avisos, SimCli seguiría de largo, que puede ser lo que se quiera — Propuesta: deuda (disparador: sistema de avisos con aviso crítico).
2. El hilo no se ha probado dentro de Godot mono al cerrar o recargar (la historia lo marca «sin verificar») — Consecuencia: un cierre del editor podría dejar el hilo vivo si `Game` no llama a `Dispose` — Propuesta: deuda (disparador: primera historia de `Game` que cree el ejecutor).

## Dependencias
- Depende de: production/stories/bucle-y-hash/historia-011-hash-del-mundo-y-ejecutor-en-linea.md
- Desbloquea: historias 017 y 022 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-11 · **Criterios**: 4 de 4 · **Desviaciones**: soak aplazado (no existe SimCli); `HashState` en el hilo que lo pide (pendiente, abajo); límite de 0,5 ms en el hilo principal sin medir (se mide con `Game`) · **Evidencias**: `ThreadedRunnerTests`; test `6a69abe8` antes que feat `416fabc1`; al cerrar, build completo sin warnings y `dotnet format --verify-no-changes` limpio; batería no repetida (última pasada tras integrar la ronda 1: 5687 de Simulation y 641 de Presentation en verde)
**Revisión**: autorrevisión de la sesión que implementó (sin contexto limpio), APPROVED WITH SUGGESTIONS · **Captura revisada por**: N/A
**Veredicto**: COMPLETE WITH NOTES · **Deuda**: TD-330 (ampliada), TD-356

## Pendiente de confirmar
- `[PREGUNTA]` `HashState` calcula el hash en el hilo que lo pide, parando el de simulación entre dos pasos; ADR-0002 D7 dice que lo atiende la simulación. El estado y el hash son los mismos. Falta que el usuario confirme si se acepta (con nota en el ADR) o se cambia.

## Decisiones fuera del diseño
- Las de «Desviaciones y decisiones», con su marca `[PREGUNTA: aplicada la recomendada]`: pendientes de que el usuario las confirme; no bloquean.
