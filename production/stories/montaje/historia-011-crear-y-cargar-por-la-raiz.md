# Historia 011: Crear y cargar por la raíz; continuidad de hash con guardado en medio

> **Épica**: montaje (`production/epics/montaje.md`)
> **Estado**: Lista
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: sesion/dev-montaje-011
> **Sesión**: normal
> **Versión del manifiesto**: 2026-12-08b (no incluye ADR-0029: regenerar antes de empezar)
> **Última actualización**: 2026-12-12

## Contexto
**Especificación**: `docs/10-sistemas/partida/guardado` e `inicio-y-fin` (aprobadas)
**Requisitos**: TR-guardado-002, TR-partida-002, TR-tiempo-006
**ADR**: ADR-0029 (aprobado), D2, D6 (carga), D9, D10 historia 11 y criterios 4 y 5; ADR-0012 (aprobado), D2, D13, P7; ADR-0024 (aprobado), D1–D5
**Resumen del ADR**: crear = el orquestador de ADR-0024 llena el mundo montado por la raíz; cargar = `WorldLoader`/`SaveCoordinator.Restore` importan en un mundo recién montado, con el anfitrión de mods iniciado con el contador de pasos de la cabecera. La entrega (pausa a 1x, primera publicación completa con `StandAt`) es de ADR-0024 D5. La raíz conecta el registro de órdenes (015).
**Versión del ADR**: ADR-0029 2026-12-12 · ADR-0012 2026-12-02 · ADR-0024 (vigente)
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Resuelve**: D2; TD-359 (parte: `StandAt` al crear y cargar); comprueba A3 (versiones por trozo de `TerrainChangeRecorder`)
**Comprobado en el código (2026-12-12)**: `CreationOrchestrator` e `ICreationStep` no existen (estado-de-la-partida 004, Lista). `SaveCoordinator.Restore(StateSectionSet, SimulationWorld, ILoadContext)` existe. Nadie llama a `PublisherRegistry.StandAt`.

## Criterios de aceptación
- [ ] CA-MON011-1 (criterio 4 de ADR-0029): GIVEN semilla fija, colonos creados por comando y un mod de prueba con estado (de `tests/TestMods`) THEN N días seguidos dan el mismo hash que N/2 + guardar + montar de nuevo con la raíz + cargar + N/2.
- [ ] CA-MON011-2 (criterio 5): misma semilla y días dan el mismo hash con `InlineSimulationRunner` y con `ThreadedSimulationRunner`, con guardados y publicaciones entre pasos pedidos desde otro hilo durante la ejecución (por `RunBetweenSteps`, 005).
- [ ] CA-MON011-3: al cargar, el anfitrión de mods se inicia con el paso de la cabecera antes de construir el mundo; un mod que cuenta pasos sigue contando sin salto.
- [ ] CA-MON011-4: crear por el orquestador y cargar terminan con `StandAt` y una publicación completa igual a la de un mundo que llegó a ese paso sin guardar.
- [ ] CA-MON011-5: el registro de órdenes tras cargar es igual al de antes de guardar (conectado con 015).
- [ ] CA-MON011-6 (A3): un cambio de terreno antes de guardar: tras cargar, las versiones por trozo de `TerrainChangeRecorder` dan los mismos trozos «cambiados» que sin guardar. Si falla, se anota y se propone historia en la épica del terreno (no se arregla aquí).

- [ ] CA-MON011-7 (revisión de montaje, M-3): crear la partida por el orquestador y dar un paso da cero violaciones de `resources.audit`, también con existencias iniciales. Entran por `resources.enter` o, si el orquestador las pone directamente, se llama a `Restart` de la cuenta al terminar la creación (hoy solo se reabre al importar, `ResourceSites.cs:321`).

## Notas de implementación
- El orquestador es de estado-de-la-partida 004; aquí solo se conecta con la raíz.
- Revisión de montaje, M-2: los códecs de recursos escriben cada ID de texto en línea, no un ordinal sobre una lista delante (ADR-0012 D1), y ante un ID desconocido lanzan por el primero, sin alias ni lista de ausentes (D11). `[PREGUNTA: aplicada la recomendada: no se cambia el formato aquí (nota ADR-0012 2026-12-03: sin compatibilidad hasta el vertical slice); queda en deuda TD-430]`.

## Fuera de alcance
- `Game` (013). Fundadores (ADR-0024, espera a D7).

## Archivos
- src/Simulation/Session/GameSession.cs
- src/Simulation/Session/SessionLoad.cs (nuevo)
- src/Simulation/Saving/WorldLoader.cs (si hay que pasarle el mundo montado)
- tests/Simulation.Tests/Session/SessionContinuityTests.cs (nuevo)
- tests/Simulation.Tests/Session/RunnerEquivalenceTests.cs (nuevo)

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit antes que la implementación y en verde; los de hilos con tiempo máximo.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: 005, 010a, 015; estado-de-la-partida 004 (orquestador).
- Desbloquea: 017.
- En paralelo con: 010b, 013, 014.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (La línea base nace en 017.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.
