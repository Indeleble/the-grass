# Historia 008: Registro de órdenes y repetición

> **Épica**: comandos (`production/epics/comandos.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/cadena-comandos
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-08

## Contexto
**Especificación**: `docs/10-sistemas/partida/tiempo/especificacion.md` (estado: aprobado), reglas 8 y 10
**Pruebas**: `docs/10-sistemas/partida/tiempo/pruebas.md`, CA-15, CA-15b, CA-15f (a1, a2, c, e)
**Requisitos**: TR-tiempo-003
**ADR**: ADR-0003 — Comandos (estado: aprobado), D5, D8, D11
**Resumen del ADR**: solo las órdenes del jugador entran en el registro, al aplicarse, con paso, secuencia, comando y resultado; en una repetición el buzón lo alimenta el registro, orden por orden, en su paso.
**Versión del ADR**: 2026-11-30, con las notas posteriores hasta 2026-12-08
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: solo se registran las órdenes del jugador, con su resultado.
- Prohibido: registrar comandos de sistemas o mods.
- Límite: sin presupuesto propio.

## Criterios de aceptación
- [x] CA-C008-1 (CA-15b): GIVEN órdenes del jugador y comandos de un sistema y un mod falsos WHEN se aplican THEN el registro contiene solo las órdenes, con su paso, secuencia y resultado. — `Apply_OrdersAndCommandsOfASystemAndAMod_…`, `Apply_ASystemCommandThatAppliesAndOneThatIsRejected_LogsNeither`
- [x] CA-C008-2 (CA-15f a1, a2, e): GIVEN O1 que un dueño falso hace fallar y O2 que depende de O1 THEN las dos se rechazan sin cambiar el estado y quedan registradas como rechazadas, en ese orden; GIVEN O1 retirada antes THEN no está en el registro y solo está O2. — `Apply_AnOrderThatDependsOnAFailedOne_…`, `Apply_WithTheFirstOrderWithdrawn_…`
- [x] CA-C008-3 (CA-15, CA-15f c): GIVEN un registro WHEN se repite desde el mismo estado inicial THEN cada orden se aplica en su paso, con el mismo resultado, y el estado final de los dobles es idéntico. — `Replay_FromTheSameInitialState_…`
- [x] Tipo de valor: un registro cuyo paso retrocede o cuya secuencia no crece se rechaza al cargar para repetir (`InvalidOperationException`); un registro vacío es válido. (confirmado por el usuario, 2026-12-05) — `Replay_ALogWhoseStepGoesBackOrSequenceDoesNotGrow_IsRefused`, `Replay_AnEmptyLog_GivesNoOrder`

## Notas de implementación
- La comparación con el hash real del estado (paso k + 1.000) se hace en bucle-y-hash (historia 022); aquí, igualdad del estado de los dobles.
- El recorte del registro en partidas largas es de ADR-0012; no se recorta aquí.

## Fuera de alcance
- Historia 013: serializar el registro.

## Archivos
- src/Simulation/Commands/OrderLog.cs
- src/Simulation/Commands/OrderLogReplay.cs
- src/Simulation/Commands/CommandQueue.cs
- tests/Simulation.Tests/Commands/OrderLogTests.cs

`PlayerCommandInbox.cs` no se toca: la repetición usa `Submit`, y sin huecos en la secuencia (ADR-0003, nota 2026-12-08) no hace falta nada más.

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Commands/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test TheGrass.sln --filter "FullyQualifiedName~OrderLogTests"` → `Con error: 12, Superado: 0, Total: 12`, todos por `System.NotImplementedException` de las firmas vacías (p. ej. `Apply_OrdersAndCommandsOfASystemAndAMod_…`, `Replay_FromTheSameInitialState_…`, `Replay_ALogWhoseStepGoesBackOrSequenceDoesNotGrow_IsRefused`, que esperaba `InvalidOperationException`).
**Verde final** (lo rellena /dev-story): `dotnet test TheGrass.sln` → Simulation 3898 y Presentation 598 pasan, 0 fallan; build sin warnings; `dotnet format --verify-no-changes` sin cambios.

## Desviaciones y decisiones
- Soak aplazado: no existe SimCli (decisión del usuario).
- CA-23h: (c1) cubierta (el registro no contiene comandos de sistema, aplicados ni rechazados). (d) solo con el estado de los dobles: el hash del estado es de bucle-y-hash 022. (c2) sigue sin historia dueña: necesita la épica de avisos (TD-181).
- TD-158: el registro no guarda emisor (el jugador es único) ni tique; guarda `CommandKey.Sequence`.
- Orden descartada con su viaje: queda registrada como rechazada (`RejectionReasons.TripDiscarded`). Hoy ninguna orden del jugador lleva instante.
- Decidido (2026-12-08): el registro se ordena por (paso, secuencia), es decir, como se dieron las órdenes, y no como se aplicaron. Solo difieren si en un paso hay órdenes de etapas (o instantes) distintas. Así la repetición devuelve las mismas secuencias y se cumple «la secuencia crece».
- Decidido (2026-12-08): `OrderLogReplay.FeedStep` lanza `InvalidOperationException` si quedó sin entregar una orden de un paso anterior (se saltó un paso que tenía órdenes).
- El registro no guarda el ID de texto del tipo de comando: la 013 lo saca de `CommandTypeRegistry` por el tipo.

## Dependencias
- Depende de: production/stories/comandos/historia-004-resultados-y-rechazos.md; production/stories/comandos/historia-007-buzon-del-jugador.md
- Desbloquea: historia 013 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (aplazado: no existe SimCli)
- [x] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A: no cambia lo visible)
- [x] /revisar-codigo aprobado.

## Revisión de código
Fecha: 2026-12-08 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: OrderLog.cs, OrderLogReplay.cs, CommandQueue.cs, OrderLogTests.cs (revisión en la misma sesión, sin especialistas)
1. La orden cuyo manejador lanza una excepción no llega al registro, porque se anota después de aplicar — Consecuencia: repetir el registro no reproduce un fallo causado por esa orden — Propuesta: deuda (disparador: repetición en SimCli o el primer informe de bug que la use)
2. La repetición no comprueba que el resultado y la secuencia obtenidos sean los registrados — Consecuencia: una repetición desde otro estado inicial diverge sin avisar — Propuesta: deuda (disparador: bucle-y-hash 022, que compara el hash)
3. Nada impide que la presentación entregue órdenes durante una repetición — Consecuencia: se mezclan con las del registro y desplazan sus secuencias — Propuesta: deuda (disparador: la historia que conecte la repetición al bucle)
4. `LoggedOrder<TCommand>` compara por referencia los `ImmutableArray` del comando — Consecuencia: un registro leído de disco no sería «igual» al original aunque lo sea — Propuesta: deuda (disparador: comandos 013: comparar la ida y vuelta por los bytes del códec)

## Notas de cierre
**Cerrada**: 2026-12-08 · **Criterios**: 4 de 4 · **Desviaciones**: soak aplazado (no existe SimCli); implementada dentro de una cadena, con las historias anteriores sin cerrar en ese momento (aceptada por el usuario); CA-23h (d) solo compara el estado de los dobles (el hash queda para bucle-y-hash 022) y (c2) sigue sin dueña · **Evidencias**: `OrderLogTests` (12 casos); `dotnet build` sin warnings, `dotnet format --verify-no-changes` sin cambios y `dotnet test TheGrass.sln` con 3911 de Simulation y 605 de Presentation en verde
**Revisión**: /revisar-codigo APPROVED WITH SUGGESTIONS (autorrevisión de la misma sesión, sin contexto limpio); sugerencias 1 a 4 anotadas como TD-257 a TD-260 · **Captura revisada por**: N/A

## Decisiones fuera del diseño
- El registro se ordena por (paso, secuencia), como se dieron las órdenes y no como se aplicaron (`OrderLog.Add`) · se queda, 2026-12-08
- La repetición lanza `InvalidOperationException` si se salta un paso que tenía órdenes (`OrderLogReplay.FeedStep`) · se queda, 2026-12-08
