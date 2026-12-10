# Historia 002: Conjunto de 8 búferes con fusión e `ISimulationView`

> **Épica**: publicacion-a-la-vista (`production/epics/publicacion-a-la-vista.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: L
> **Rama**: sesion/cadena-publicacion
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-10

## Contexto
**Especificación**: `docs/10-sistemas/partida/tiempo/especificacion.md` (estado: aprobado), «Vista» y caso límite de 50x
**Pruebas**: criterios de ADR-0010 (D2; criterio de validación 7, parte de sucesos)
**Requisitos**: TR-render-002, TR-tiempo-016
**ADR**: ADR-0010 — Publicación de la simulación a la vista (estado: aprobado); ADR-0002 — Bucle, fases, orden y hash (D7, aprobado)
**Resumen del ADR**: conjunto de 8 búferes reutilizables (libre → escribiendo → lista → retenida); si no hay libre, la simulación no espera ni sella y fusiona en su propio búfer.
**Versión del ADR**: 2026-12-01
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: 8 búferes con fusión; estado se sobrescribe, trozos se unen, sucesos se concatenan; entre hilos solo colas o intercambios seguros.
- Prohibido: escribir en una publicación sellada o encolada.
- Límite: la simulación nunca espera al conjunto.

## Criterios de aceptación
- [x] CA-PUB002-1: GIVEN la vista toma y devuelve cada publicación WHEN se publican k pasos THEN las recibe todas, en orden de paso, con `TryTakeNext`. — `A_view_that_returns_each_publication_receives_every_step_in_order`, `Publications_taken_late_come_out_in_step_order`
- [x] CA-PUB002-2: GIVEN la vista no toma nada WHEN se publican 100 pasos THEN la simulación no espera; las 7 primeras quedan en cola y el resto se fusiona en el búfer propio, con `FirstStep` < `Step`. — `Without_a_reader_the_first_steps_queue_up_and_the_rest_merge_in_the_simulation_buffer`
- [x] CA-PUB002-3: GIVEN pasos fusionados con sucesos y estado falsos THEN los sucesos llegan concatenados en orden de paso, sin perder ninguno, y el estado es el del paso más nuevo. — `Merged_steps_concatenate_their_events_and_keep_the_state_of_the_newest`, `A_view_on_another_thread_receives_every_event_once_and_in_order`, `A_reused_buffer_carries_nothing_from_before`
- [x] CA-PUB002-4: GIVEN una publicación devuelta con `Release` WHEN se lee de ella en depuración THEN lanza `InvalidOperationException` (comprobación de `Generation`); devolver dos veces o una no retenida lanza la misma (confirmado por el usuario, 2026-12-05: el tipo). — `Reading_a_released_publication_throws`, `A_released_publication_is_still_unreadable_while_the_simulation_writes_it_again`, `Releasing_twice_throws`, `Releasing_a_publication_the_view_does_not_hold_throws`
- [x] Determinismo: el patrón de toma de la vista no cambia lo que calcula la simulación. — `What_the_view_takes_does_not_change_what_the_simulation_computes`
- [x] Rendimiento: el cerrojo solo cubre mover búferes entre colas; sin asignaciones por paso. — `Taking_and_returning_allocates_nothing_once_the_buffers_have_grown`, `Publishing_allocates_nothing_once_the_buffer_has_grown`; el alcance del cerrojo, por revisión

## Notas de implementación
- El tamaño 8 es una constante técnica con comentario (T = 4 a 50x, dos retenidas y la que se escribe).
- Sellar antes de encolar, dentro del cerrojo. Nunca fusionar sobre una publicación encolada.
- Contratos de ADR-0010: `ISimulationView.TryTakeNext`/`Release` (`GameState` e interés llegan en las historias 004 y 006).

## Fuera de alcance
- Unión de trozos sucios: historia 003. Medición a 50x: historia 010.

## Archivos
- src/Simulation/Publication/PublicationPool.cs
- src/Simulation/Publication/ISimulationView.cs
- src/Simulation/Publication/StepPublication.cs
- src/Simulation/Publication/PublicationWriter.cs
- src/Simulation/Publication/PublisherRegistry.cs
- tests/Simulation.Tests/Publicacion/PublicationPoolTests.cs
- tests/Simulation.Tests/Publicacion/PublicationContractTests.cs
- tests/Simulation.Tests/Publicacion/PublicationFakes.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Publicacion/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test TheGrass.sln --filter FullyQualifiedName~Publicacion`, con solo las firmas: 17 de 21 fallan con `System.NotImplementedException` (en `PublisherRegistry.get_View` o `PublicationWriter.AddEvent`; `Writing_into_a_sealed_publication_throws` espera `InvalidOperationException` y recibe esa). Los 4 que pasan son de la historia 001 y no usan nada nuevo.
```
Con error ...PublicationPoolTests.Releasing_a_publication_the_view_does_not_hold_throws
  System.NotImplementedException : The method or operation is not implemented.
    at ...PublicationWriter.AddEvent[T](T& row)
Con error ...PublicationContractTests.Before_the_first_step_there_is_nothing_to_take
  System.NotImplementedException : The method or operation is not implemented.
    at ...PublisherRegistry.get_View()
Con error! - Con error: 17, Superado: 4, Omitido: 0, Total: 21
```
**Verde final** (lo rellena /dev-story): `dotnet test TheGrass.sln` — Simulation.Tests 4722 de 4722 (las medidas de rendimiento ajenas salen omitidas) y Presentation.Tests 605 de 605. `dotnet build --no-incremental` con 0 avisos; `dotnet format --verify-no-changes` limpio.

## Desviaciones y decisiones propias
- Soak aplazado: no existe SimCli (respuesta del usuario, 2026-12-10).
- Manifiesto: se usa la versión vigente, 2026-12-08b (la historia citaba 2026-12-03c).
- `PublisherRegistry.Latest` (historia 001) desaparece: se lee por `PublisherRegistry.View`. Los tests de la 001 se adaptan; `Before_the_first_step_the_publication_is_empty` pasa a `Before_the_first_step_there_is_nothing_to_take`.
- Estado y sucesos se distinguen al escribir: `Add<T>`/`Rows<T>()` se sustituye al fusionar; `AddEvent<T>`/`Events<T>()` se concatena. Decidido (2026-12-10).
- La lectura tras `Release` se comprueba en todas las compilaciones, con una marca y no con un contador `Generation`: sin un identificador aparte, el contador no detectaría nada más. Una referencia vieja deja de detectarse cuando la vista vuelve a tomar ese búfer. Decidido (2026-12-10).
- La historia se hizo en la rama de la cadena, `sesion/cadena-publicacion`, en lugar de una rama propia.
- La historia 001 estaba `Implementada`, no `Hecha`, al implementar esta: cadena autorizada por el usuario (2026-12-10).
- `ISimulationView` lo implementa `PublicationPool` (interno), no el ejecutor.
- Dos archivos más de los previstos: `PublisherRegistry.cs` y `PublicationFakes.cs` (test).

## Revisión de código
Fecha: 2026-12-10 · Veredicto: APPROVED WITH SUGGESTIONS · Autorrevisión (misma sesión que implementó, sin subagente) · Archivos: `src/Simulation/Publication/`, `tests/Simulation.Tests/Publicacion/`
Corregido durante la revisión: el test con dos hilos podía quedarse colgado si fallaba la publicación.
1. Lo fusionado solo llega a la vista con el paso siguiente que encuentra un búfer libre — Consecuencia: si la vista se retrasa más de 7 pasos y la simulación se detiene, la pantalla se queda en el último paso encolado hasta que se reanuda (con T ≤ 4 de ADR-0002 D8 no debería ocurrir) — Propuesta: deuda (disparador: historia 005, publicar entre pasos).
2. Una referencia guardada tras `Release` no se detecta una vez la vista vuelve a tomar ese búfer — Consecuencia: un uso tras `Release` en `Presentation` podría leer otro paso sin avisar — Propuesta: deuda (disparador: primer consumidor de `ISimulationView` en `Presentation`).

## Dependencias
- Depende de: production/stories/publicacion-a-la-vista/historia-001-contrato-de-publicacion.md
- Desbloquea: historias 003, 009, 010 y 012

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Aplazado: no existe SimCli.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A: no hay nada visible.)
- [ ] /revisar-codigo aprobado. (No se ejecutó: solo hubo autorrevisión.)

## Notas de cierre
**Cerrada**: 2026-12-10 · **Criterios**: 6 de 6 (aplazados: ninguno; el alcance del cerrojo, por revisión) · **Desviaciones**: soak aplazado porque no existe SimCli (aceptada); sin `/revisar-codigo` independiente ni contexto limpio; manifiesto 2026-12-08b en lugar del citado; rama de la cadena; hecha con la 001 en `Implementada` · **Evidencias**: `PublicationPoolTests`, `PublicationContractTests`; build con 0 avisos, `dotnet format` limpio y `dotnet test TheGrass.sln` con 4876 de Simulation y 627 de Presentation tras fusionar `main`
**Revisión**: APPROVED WITH SUGGESTIONS (autorrevisión) · **Captura revisada por**: N/A
**Deuda**: TD-336 y TD-337 (sugerencias 1 y 2)
## Decisiones fuera del diseño
- `Add` se sustituye al fusionar y `AddEvent` se concatena (`PublicationWriter.cs`, `StepPublication.cs`) · se queda, 2026-12-10
- Leer tras `Release` lanza, comprobado con una marca en vez del contador `Generation` del ADR (`StepPublication.cs`) · se queda, 2026-12-10
- `PublisherRegistry.Latest` pasa a `View` (`PublisherRegistry.cs`) · se queda, 2026-12-10
