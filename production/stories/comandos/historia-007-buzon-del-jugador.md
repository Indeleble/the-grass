# Historia 007: Buzón del jugador: sellado por paso, retirada y lotes

> **Épica**: comandos (`production/epics/comandos.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/dev-comandos-007
> **Versión del manifiesto**: 2026-12-08a
> **Última actualización**: 2026-12-08

## Contexto
**Especificación**: `docs/10-sistemas/partida/tiempo/especificacion.md` (estado: aprobado), reglas 8 y 10; `docs/10-sistemas/interfaz/herramientas-de-trazado/extension.md` (estado: aprobado), regla 46
**Pruebas**: `docs/10-sistemas/partida/tiempo/pruebas.md`, CA-15c, CA-15g
**Requisitos**: TR-tiempo-003, TR-trazado-006, TR-trazado-011
**ADR**: ADR-0003 — Comandos (estado: aprobado), D6, D8, D9
**Resumen del ADR**: el buzón es seguro entre hilos; la simulación lo vacía al empezar cada paso y sella lo recibido; `TryWithdraw` quita lo no sellado; un lote no se parte entre pasos.
**Versión del ADR**: 2026-11-30
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: las órdenes entran por el buzón del jugador; un lote no se parte entre pasos; entre hilos solo colas o intercambios seguros.
- Prohibido: deshacer en la simulación; Game o Presentation tocando la cola.
- Límite: sin presupuesto propio.

## Criterios de aceptación
- [x] CA-C007-1 (CA-15c): GIVEN tres órdenes O1, O2, O3 sin sellar WHEN se retira O2 y empieza el paso k + 1 THEN se aplican O1 y O3 en ese orden, selladas con k + 1, y el estado es el de haber dado solo O1 y O3; las secuencias conservan el hueco. — `Withdraw_TheMiddleOfThreeQueuedOrders_…`, `Withdraw_AnOrder_LeavesTheStateOfNeverHavingGivenIt`
  - **SUPERADO en parte (2026-12-08, decisión del usuario; TD-224):** «las secuencias conservan el hueco» ya no vale. La secuencia del jugador se asigna al sellar y una retirada no consume secuencia ni deja hueco (ADR-0003, nota 2026-12-08). El resto del criterio sigue.
- [x] CA-C007-2 (CA-15g): GIVEN una orden dada durante el paso k THEN queda sellada con k + 1 solo cuando ese paso empieza; hasta entonces se cuenta como en cola y se puede retirar; ya sellada, `TryWithdraw` devuelve falso. — `Submit_DuringStepK_…`, `Withdraw_AnOrderAlreadySealedButNotYetApplied_ReturnsFalse`
- [x] CA-C007-3: GIVEN un lote de N órdenes entregado mientras otro hilo vacía el buzón THEN las N entran en el mismo paso, con secuencias consecutivas y cada una con su resultado. — `Deliver_ABatch_…`, `Deliver_WhileAnotherThreadDrainsTheInbox_NeverSplitsABatchBetweenSteps`
- [x] CA-C007-4 (tipo de valor): `TryWithdraw(default)` y la segunda retirada del mismo tique devuelven falso sin excepción; añadir a un lote ya entregado → `InvalidOperationException`; un lote vacío no deja nada; una orden con forma inválida lanza `ArgumentException` y, dentro de un lote, el lote no se entrega. (confirmado por el usuario, 2026-12-05) — `Withdraw_TheDefaultTicketOrTheSameOneTwice_…`, `Batch_AlreadyDelivered_…`, `Deliver_AnEmptyBatch_…`, `Submit_AnOrderThatCannotBeSent_…`, `Batch_WithAMalformedOrder_IsNeverDelivered`

## Notas de implementación
- La secuencia del jugador se asigna al confirmar (D4). En pausa nada se vacía: nadie llama al corte.
  - **SUPERADA (2026-12-08, decisión del usuario; TD-224):** la secuencia se asigna al sellar, en `ApplyPending`; el tique lleva un número propio del buzón (ADR-0003, nota 2026-12-08). Lo de la pausa sigue.

## Fuera de alcance
- Historia 008: registro. La marca visual de «en cola» es de Presentación; CA-15d es de la historia 014.

## Archivos
- src/Simulation/Commands/PlayerCommandInbox.cs
- src/Simulation/Commands/PlayerCommandBatch.cs
- src/Simulation/Commands/CommandQueue.cs
- tests/Simulation.Tests/Commands/PlayerCommandInboxTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Commands/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Simulation.Tests/Simulation.Tests.csproj --filter "FullyQualifiedName~PlayerCommandInboxTests"` (2026-12-08)
```
Con error! - Con error: 14, Superado: 0, Omitido: 0, Total: 14 - TheGrass.Simulation.Tests.dll (net8.0)
Withdraw_TheMiddleOfThreeQueuedOrders_…: System.NotImplementedException (CommandQueue.get_PlayerInbox)
Deliver_ABatch_GivesConsecutiveSequencesAndOneOutcomeEach: System.NotImplementedException (CommandQueue.get_PlayerInbox)
Batch_WithAMalformedOrder_IsNeverDelivered: System.NotImplementedException (CommandQueue.get_PlayerInbox)
```
**Verde final** (lo rellena /dev-story): `dotnet test TheGrass.sln` — Simulation 3693 de 3693 y Presentation 598 de 598; `dotnet build` sin warnings; `dotnet format --verify-no-changes` sin cambios (2026-12-08).
**El test de concurrencia**: su primera versión (lotes de 32) pasaba también con la entrega rota (un cierre por orden en vez de uno por lote). Se reforzó con lotes de 4.096 después de la implementación; contra esa rotura falló (2 de 50 lotes partidos entre pasos) y con el código bueno pasa.

**Decisiones propias** (2026-12-08, sesión sin usuario; confirmadas después por el usuario):
- Decidido (2026-12-08): el corte lo da `CommandQueue.ApplyPending` al empezar, y el buzón se pide a la cola (`CommandQueue.PlayerInbox`); no hay una llamada de corte aparte que el bucle pueda olvidar.
- Decidido (2026-12-08): en un lote, `Add` no da tique: `Deliver` numera y devuelve los tiques, para que las secuencias sean consecutivas (`PlayerCommandBatch.cs`).
- Decidido (2026-12-08): `IPlayerCommandInbox.QueuedCount` (no está en la interfaz de ADR-0003) es parte de la API y cuenta las órdenes en cola, una por comando (no por plano), también dentro de un lote.
- Decidido (2026-12-08): un lote con una orden que no se puede enviar queda inservible: `Add` y `Deliver` lanzan `InvalidOperationException`, y entregar dos veces también.
- Decidido (2026-12-08): una orden de un lote sin sellar se puede retirar suelta; las demás siguen en cola.
- El jugador es el emisor 0 fijo: nada de lo que guarda el buzón depende del índice de mods (TD-158).

**Desviaciones**:
- /soak-test aplazado: SimCli no existe.
- Versión del manifiesto actualizada de 2026-12-03c a 2026-12-08a; las reglas de comandos de esta capa no cambian.
- Implementada por la propia sesión, sin subagente.
- CA-15c y CA-15g sin el registro de órdenes (historia 008), sin el hash en k + 1.000 y sin la marca visual. CA-23h (c1) va con la historia 008.

## Revisión de código
Fecha: 2026-12-08 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: `PlayerCommandInbox.cs`, `PlayerCommandBatch.cs`, `CommandQueue.cs` y sus tests · Revisada por la misma sesión que la implementó, sin contexto limpio.
1. Retirar una orden deja un hueco en el contador del jugador — Consecuencia: si el hash incluye ese contador, CA-15c no se puede cumplir (quien retiró O2 tiene 3 y quien nunca la dio tiene 2) — Propuesta: deuda (disparador: historia comandos 013, que decide qué entra en el hash).
2. El buzón no deja leer ni restaurar sus órdenes en cola ni su contador — Consecuencia: guardar en pausa perdería las órdenes en cola, y una repetición con `Submit` renumeraría sin los huecos — Propuesta: deuda (disparador: historias comandos 014 y 008).
3. No hay retirada atómica de un lote: se retira tique a tique — Consecuencia: si un paso empieza a mitad de la retirada (pausa pedida pero sin efecto), parte del plano de edificios se aplica y parte no — Propuesta: deuda (disparador: la historia de presentación que retire un plano en cola).
4. `ApplyPending` vacía el buzón siempre, también en las rondas de creación de la partida (ADR-0024) — Consecuencia: una orden dada durante la creación se aplicaría sin que haya empezado ningún paso — Propuesta: deuda (disparador: la historia del orquestador de la creación, estado-de-la-partida 004).
5. `PlayerOrder<TCommand>` repite la idea de `HeldCommand<TCommand>` de `ModCommandScope` (fuera de los reclamos) — Consecuencia: dos sitios que cambiar si cambia cómo se retiene un comando — Propuesta: deuda (disparador: la próxima historia que toque `ModCommandScope`).
6. El test de concurrencia depende de cómo se intercalen los hilos — Consecuencia: un cambio que parta lotes podría pasar alguna vez — Propuesta: descartar.

## Dependencias
- Depende de: production/stories/comandos/historia-003-cola-y-emisores.md
- Desbloquea: historia 008 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Aplazado: no existe SimCli.)
- [x] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A: no cambia lo visible.)
- [x] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-08 (decisión del usuario: «Cerrar, recomendadas») · **Criterios**: 4 de 4 (aplazados: ninguno) · **Evidencias**: `tests/Simulation.Tests/Commands/PlayerCommandInboxTests.cs`; en el cierre, `dotnet build` sin warnings, `dotnet format --verify-no-changes` sin cambios y `dotnet test TheGrass.sln` en tres pasadas (Simulation 3693 y Presentation 598, sin fallos ni omitidos).
**Desviaciones**:
- Soak aplazado: no existe SimCli.
- De proceso: el test de concurrencia (CA-C007-3) se reforzó después de la implementación (commit 0c1bb3f4), porque su primera versión pasaba aunque se rompiera a propósito la entrega del lote; el reforzado falla con esa rotura y pasa con el código bueno.
- CA-23h (c1) va con la historia comandos 008 (TD-181).
**Revisión**: /revisar-codigo APPROVED WITH SUGGESTIONS · **Deuda**: sugerencias 1 a 5 → TD-224 a TD-228; la 6 descartada · **Captura revisada por**: N/A

## Decisiones fuera del diseño
- Las cinco de «Decisiones propias» (`PlayerCommandInbox.cs`, `PlayerCommandBatch.cs`, `CommandQueue.cs`) · se quedan, 2026-12-08
- Pendiente: nota posterior en ADR-0003 con `QueuedCount` y con que el sellado lo hace `ApplyPending` (la escribe la sesión principal). **Hecho** (2026-12-08): ADR-0003, nota 2026-12-08.
