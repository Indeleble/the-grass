# Historia 007: Buzón del jugador: sellado por paso, retirada y lotes

> **Épica**: comandos (`production/epics/comandos.md`)
> **Estado**: En curso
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
- [ ] CA-C007-1 (CA-15c): GIVEN tres órdenes O1, O2, O3 sin sellar WHEN se retira O2 y empieza el paso k + 1 THEN se aplican O1 y O3 en ese orden, selladas con k + 1, y el estado es el de haber dado solo O1 y O3; las secuencias conservan el hueco.
- [ ] CA-C007-2 (CA-15g): GIVEN una orden dada durante el paso k THEN queda sellada con k + 1 solo cuando ese paso empieza; hasta entonces se cuenta como en cola y se puede retirar; ya sellada, `TryWithdraw` devuelve falso.
- [ ] CA-C007-3: GIVEN un lote de N órdenes entregado mientras otro hilo vacía el buzón THEN las N entran en el mismo paso, con secuencias consecutivas y cada una con su resultado.
- [ ] CA-C007-4 (tipo de valor): `TryWithdraw(default)` y la segunda retirada del mismo tique devuelven falso sin excepción; añadir a un lote ya entregado → `InvalidOperationException`; un lote vacío no deja nada; una orden con forma inválida lanza `ArgumentException` y, dentro de un lote, el lote no se entrega. (confirmado por el usuario, 2026-12-05)

## Notas de implementación
- La secuencia del jugador se asigna al confirmar (D4). En pausa nada se vacía: nadie llama al corte.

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
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/comandos/historia-003-cola-y-emisores.md
- Desbloquea: historia 008 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
