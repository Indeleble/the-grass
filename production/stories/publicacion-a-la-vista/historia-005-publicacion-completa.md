# Historia 005: Publicación completa para la carga y el primer fotograma

> **Épica**: publicacion-a-la-vista (`production/epics/publicacion-a-la-vista.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/r1-publicacion
> **Versión del manifiesto**: 2026-12-03c
> **Última actualización**: 2026-12-11

## Contexto
**Especificación**: `docs/10-sistemas/interfaz/capas-de-informacion/especificacion.md` (estado: aprobado), «Pendiente de arquitectura»
**Pruebas**: criterios de ADR-0010 (D4 «Carga y primer fotograma»; criterio de validación 7)
**Requisitos**: TR-capas-001
**ADR**: ADR-0010 — Publicación de la simulación a la vista (estado: aprobado)
**Resumen del ADR**: la publicación completa (`FullSnapshot`) va como objeto inmutable aparte, pedido por el interés y construido entre pasos; la réplica se inicia con él y aplica solo trozos posteriores.
**Versión del ADR**: 2026-12-01
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: la vista solo lee publicaciones inmutables con número de paso.
- Prohibido: publicar cambia estado.
- Límite: la publicación completa no entra en los búferes del conjunto.

## Criterios de aceptación
- [x] CA-PUB005-1: GIVEN `NeedsFullSnapshot` WHEN la simulación está entre pasos THEN construye un `FullSnapshot` con todos los trozos de las capas replicadas de prueba y su paso de origen. — `ARequestIsMetBetweenStepsWithEveryChunkAndTheStepItComesFrom`, `ALoadedGameIsPublishedBeforeItsFirstStep`
- [x] CA-PUB005-2: GIVEN una petición ya atendida WHEN el interés no cambia THEN no se construye otro. — `ARequestAlreadyMetIsNotBuiltAgain`, `ANewRequestAfterTheViewStoppedAskingBuildsAnother`, `ItIsNotLostWhenTheViewHasNoBufferToSpare`
- [x] CA-PUB005-3: GIVEN un paso posterior que edita un trozo THEN su publicación lleva ese trozo con versión mayor que el paso de origen del `FullSnapshot`. — `AChunkEditedLaterCarriesAVersionAfterTheOrigin`
- [x] CA-PUB005-4: sus arrays salen del conjunto reutilizable y vuelven cuando la vista lo suelta. — `ItsArraysGoBackWhenTheViewLetsGoOfIt`
- [x] Determinismo: pedirlo no cambia el hash. — `AskingForItChangesNothingThatIsComputed` (el hash con y sin publicación lo cubre la historia 009)
- [x] Rendimiento: sin impacto por paso cuando no se pide. — `AStepNeverBuildsOne`

## Notas de implementación
- Cada publicador escribe sus trozos completos con el mismo contrato que los sucios; una publicación completa de avisos (nota de ADR-0010 del 2026-12-03) la cierra la épica de avisos.

## Fuera de alcance
- Historia 012: iniciar la réplica con él.

## Archivos
- src/Simulation/Publication/FullSnapshot.cs
- src/Simulation/Publication/IStatePublisher.cs
- src/Simulation/Publication/PublicationPool.cs
- tests/Simulation.Tests/Publicacion/FullSnapshotTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Publicacion/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~FullSnapshotTests"` → `Con error: 7, Superado: 2, Total: 9`: `Assert.Single() Failure: The collection was empty`, `Expected: 1 Actual: 0`, `NotImplementedException` en `StandAt`. Los 2 que ya pasan comprueban que un paso no construye nada y que no cambia el cálculo.
**Verde final** (lo rellena /dev-story): `dotnet test TheGrass.sln` → Presentation 627/627, Simulation 5346/5346. Build sin warnings; `dotnet format --verify-no-changes` OK. Soak aplazado (no existe SimCli).

**Desviaciones y decisiones**:
- Archivos reales (5 sin contar tests): `FullSnapshot.cs`, `IStatePublisher.cs` (`PublishContext.WholeLayers`), `PublisherRegistry.cs`, `PublicationWriter.cs`, `ChunkDeltaSet.cs` (arrays alquilados). `PublicationPool.cs` no cambió.
- `[PREGUNTA: aplicada la recomendada]` Una petición está atendida hasta que la vista publica un interés sin `NeedsFullSnapshot`.
- `PublisherRegistry.StandAt` da el paso en que está una partida creada o cargada, para publicar antes del primer paso (resuelve la sugerencia 2 de la historia 004).

## Revisión de código
Fecha: 2026-12-11 · Veredicto: APPROVED WITH SUGGESTIONS (autorrevisión) · Archivos: FullSnapshot, ChunkDeltaSet, IStatePublisher, PublisherRegistry, PublicationWriter, FullSnapshotTests
1. Nadie llama a `StandAt` ni a `PublishBetweenSteps` al crear o cargar — Consecuencia: la vista no recibe la publicación completa — Propuesta: deuda (disparador: historia del ejecutor o de la carga).
2. La publicación completa mete cada trozo por un diccionario (62.500 por capa a 4 km) sin medir — Consecuencia: la carga podría tardar más de lo previsto — Propuesta: deuda (disparador: historia 010, coste de la publicación).
3. Un publicador que ignore `WholeLayers` deja su capa fuera sin error — Consecuencia: réplica incompleta al cargar — Propuesta: deuda (disparador: primera historia que publique una capa real, con su test).

## Dependencias
- Depende de: production/stories/publicacion-a-la-vista/historia-003-formas-referencia-y-trozo.md; production/stories/publicacion-a-la-vista/historia-004-interes-de-la-vista-y-capas-diarias.md
- Desbloquea: historia 012

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-11 · **Criterios**: 6 de 6 · **Desviaciones**: soak aplazado (no existe SimCli); nadie llama todavía a `StandAt` · **Evidencias**: `FullSnapshotTests`; test `840f13ba` antes que feat `7fd70c66`; al cerrar, build completo sin warnings y `dotnet format --verify-no-changes` limpio; batería no repetida (última pasada tras integrar la ronda 1: 5687 de Simulation y 641 de Presentation en verde)
**Revisión**: autorrevisión de la sesión que implementó (sin contexto limpio), APPROVED WITH SUGGESTIONS · **Captura revisada por**: N/A
**Veredicto**: COMPLETE WITH NOTES · **Deuda**: TD-359, TD-362, TD-363; TD-336 sigue abierta, con otro disparador

## Decisiones fuera del diseño
- Las de «Desviaciones y decisiones», con su marca `[PREGUNTA: aplicada la recomendada]`: pendientes de que el usuario las confirme; no bloquean.
