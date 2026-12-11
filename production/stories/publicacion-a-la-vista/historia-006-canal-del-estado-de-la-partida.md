# Historia 006: Canal del estado de la partida y del resumen final

> **Épica**: publicacion-a-la-vista (`production/epics/publicacion-a-la-vista.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/r2-publicacion
> **Versión del manifiesto**: 2026-12-03c
> **Última actualización**: 2026-12-11

## Contexto
**Especificación**: `docs/10-sistemas/partida/inicio-y-fin/especificacion.md` (estado: aprobado), «Estados y transiciones» y regla 12
**Pruebas**: `docs/10-sistemas/partida/inicio-y-fin/pruebas.md`, CA-08 (error visible), CA-29 (resumen)
**Requisitos**: TR-partida-001, TR-partida-004
**ADR**: ADR-0010 — Publicación de la simulación a la vista (estado: aprobado), D11
**Resumen del ADR**: canal propio, porque al crear no hay pasos: `GameStatePublication` inmutable (estado, fase de creación, progreso, error) sustituida por referencia de forma atómica; el resumen es un objeto inmutable referenciado desde ella.
**Versión del ADR**: 2026-12-01
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: entre hilos solo intercambios seguros; la vista solo lee publicaciones inmutables.
- Prohibido: publicar cambia estado.
- Límite: sin impacto por paso.

## Criterios de aceptación
- [x] CA-PUB006-1: GIVEN el canal recién creado THEN la vista lee «Sin partida», sin fase, progreso 0, sin error y sin resumen. — `A_new_channel_reads_no_game_with_nothing_else`
- [x] CA-PUB006-2: GIVEN el dueño publica un estado nuevo sin que haya ningún paso THEN la vista lo lee entero; una referencia leída antes no cambia. — `The_view_reads_a_state_published_without_any_step_and_an_earlier_read_does_not_change`
- [x] CA-PUB006-3: GIVEN un estado Terminada con resumen THEN las lecturas sucesivas devuelven la misma instancia del resumen (semilla, tamaño, fecha de extinción, días vividos, máxima población, nacidos, fallecidos, último colono y su edad). — `A_finished_state_gives_the_same_summary_instance_on_every_read`
- [x] CA-PUB006-4: un progreso fuera de [0, 1] o un resumen en un estado distinto de Terminada lanza `ArgumentException` (confirmado por el usuario, 2026-12-05: validaciones y tipo; ADR-0010 no los fija). — `A_progress_outside_zero_to_one_is_rejected`, `The_bounds_of_the_progress_are_valid`, `A_summary_outside_a_finished_game_is_rejected`
- [x] Determinismo: sin impacto.
- [x] Rendimiento: sin impacto esperado — una referencia.

## Notas de implementación
- `Volatile.Write`/`Read` o `Interlocked.Exchange`. El progreso se guarda como `Ratio`, nunca `float` (ADR-0004).
- Quién calcula el estado y construye el resumen es la épica estado-de-la-partida.

## Fuera de alcance
- Máquina de estados y orquestador: épica estado-de-la-partida.

## Archivos
- src/Simulation/Publication/GameStatePublication.cs
- src/Simulation/Publication/GameStateChannel.cs
- src/Simulation/Publication/ISimulationView.cs
- src/Simulation/Publication/PublicationPool.cs
- src/Simulation/Publication/PublisherRegistry.cs
- tests/Simulation.Tests/Publicacion/GameStateChannelTests.cs

## Desviaciones y decisiones
- [PREGUNTA: aplicada la recomendada] No se crea `GameSummaryPublication`: el canal referencia el `GameSummary` de `TheGrass.Simulation.Session` (estado de la partida 001), que ya es inmutable y tiene los mismos datos. Un segundo tipo habría duplicado campos y validaciones.
- [PREGUNTA: aplicada la recomendada] La fase de creación y el error son IDs de texto (`string?`); la historia no fija su tipo.
- [PREGUNTA: aplicada la recomendada] Un estado Terminada sin resumen no se rechaza: CA-PUB006-4 solo pide rechazar el resumen en otro estado. Lo garantiza la máquina de estados.
- El canal se puede inyectar en `PublisherRegistry` (`gameState`), porque su vida es más larga que la de una partida.
- Soak aplazado (no existe SimCli).

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Publicacion/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test TheGrass.sln --filter FullyQualifiedName~GameStateChannelTests` → `Con error: 10, Superado: 0, Total: 10`. Todos con `System.NotImplementedException` (en `PublicationPool.get_GameState` y en el constructor de `GameStatePublication`); en los de validación, «Expected: ArgumentException, Actual: NotImplementedException».
**Verde final** (lo rellena /dev-story): `dotnet build TheGrass.sln` sin warnings; `dotnet format --verify-no-changes` limpio; `dotnet test TheGrass.sln` → Presentation 641/641 y Simulation 5696/5697. El único fallo, `KeyedRandomStatisticsTests.Run_WholeBattery_FitsTheTimeBudget` (presupuesto de tiempo real, ajeno a la historia, con otras sesiones compilando a la vez), pasa aislado (1/1).

## Revisión de código
Fecha: 2026-12-11 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: GameStatePublication, GameStateChannel, ISimulationView, PublicationPool, PublisherRegistry, GameStateChannelTests
Autorrevisión de la misma sesión (sin contexto limpio). Comprobaciones OK (salvo el test de tiempo citado); ADR-0010 D11 COMPLIANT; arquitectura CLEAN; TDD OK.
1. `ISimulationView` solo se obtiene de `PublisherRegistry`: quien monte la creación debe inyectar un único `GameStateChannel` de vida larga. — Consecuencia: si cada partida crea el suyo, la pantalla de creación lee un canal al que nadie publica. — Propuesta: deuda (disparador: estado-de-la-partida 005).

## Dependencias
- Depende de: production/stories/publicacion-a-la-vista/historia-001-contrato-de-publicacion.md; production/stories/estado-de-la-partida/historia-001-maquina-de-estados.md; production/stories/numeros-exactos/historia-001-ratio-exacto.md
- Desbloquea: estado-de-la-partida 003 y 005

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-11 · **Criterios**: 6 de 6 · **Desviaciones**: soak aplazado (no existe SimCli) · **Evidencias**: `GameStateChannelTests`; test `96643ec7` antes que feat `e13b1e58`; al cerrar, build completo sin warnings y `dotnet format --verify-no-changes` limpio; batería no repetida (última pasada tras integrar la ronda 2: 6096 de Simulation y 697 de Presentation en verde)
**Revisión**: autorrevisión de la sesión que implementó (sin contexto limpio), APPROVED WITH SUGGESTIONS · **Captura revisada por**: N/A
**Veredicto**: COMPLETE WITH NOTES · **Deuda**: TD-400

## Decisiones fuera del diseño
- Las de «Desviaciones y decisiones», con su marca `[PREGUNTA: aplicada la recomendada]`: pendientes de que el usuario las confirme; no bloquean.
