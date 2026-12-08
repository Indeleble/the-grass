# Historia 003: La cola y los emisores: aplicar en la fase 1 del paso siguiente

> **Épica**: comandos (`production/epics/comandos.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/dev-comandos-003
> **Versión del manifiesto**: 2026-12-07f
> **Última actualización**: 2026-12-08

## Contexto
**Especificación**: `docs/10-sistemas/partida/tiempo/especificacion.md` (estado: aprobado), reglas 10 y 12
**Pruebas**: `docs/10-sistemas/partida/tiempo/pruebas.md`, CA-15e, CA-23h (a)
**Requisitos**: TR-trazado-006
**ADR**: ADR-0003 — Comandos (estado: aprobado), D2 b, D3, D4, D6, D10
**Resumen del ADR**: cola única por paso; el dueño valida contra el estado sin mutar y aplica entero; cada emisor tiene su `ICommandSink` y un contador `long` de secuencia.
**Versión del ADR**: 2026-11-30
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: validar al aplicar por el dueño; `Validate` no muta, `Apply` no falla; emisión en orden determinista; cada emisor con su sink y su contador guardado.
- Prohibido: aplicar un comando en el paso en que se emite o desde dentro de otro; resolver por orden de llegada.
- Límite: fase 1 dentro del paso normal (p99 ≤ 4 ms en total, ADR-0002 P9).

## Criterios de aceptación
- [x] CA-C003-1: GIVEN un comando emitido en el paso k, también desde un manejador durante la fase 1 de k, THEN no se aplica en k y se aplica en la fase 1 de k + 1.
- [x] CA-C003-2: GIVEN dos comandos de sistema C1 (borra el nodo N de un dueño falso) y C2 (une un camino a N) emitidos en ese orden, y las mismas emisiones con los emisores registrados o invocados en otro orden, WHEN se aplican THEN C1 se aplica y C2 se rechaza sin cambiar el estado, igual en todas las ejecuciones (CA-23h a, CA-15e).
- [x] CA-C003-3: GIVEN un sink de un emisor WHEN emite en varios pasos THEN su secuencia crece de 1 en 1, empieza en 1 y no se reinicia; no puede emitir en nombre de otro; en el desbordamiento de `long` lanza `OverflowException`; `default(CommandTicket)` (secuencia 0) no corresponde a ningún comando. (confirmado por el usuario, 2026-12-05: la secuencia empieza en 1)
- [x] Rendimiento: 0 asignaciones por comando de tamaño fijo en régimen estable (ADR-0003, «Criterios de validación»); el coste por comando se anota.

## Notas de implementación
- `Validate` valida todo sin mutar y solo entonces `Apply`; búferes tipados por tipo de comando, sin boxing, reutilizados entre pasos, con un índice ordenado de claves.
- La emisión en paralelo acumula por partición y vuelca en orden de partición antes de numerar (se prueba al llegar `IPartitionRunner`, épica bucle-y-hash).
- La cola expone «aplicar los pendientes del paso k»; quién la llama es el bucle.
- La cola es estado: su hash y su exportación llegan en las historias 013 y 014, porque el escritor canónico es de bucle-y-hash. (confirmado por el usuario, 2026-12-05: no se adelanta el hash a esta historia, aunque el manifiesto lo pide en la primera historia de cada sistema)

## Fuera de alcance
- Historia 004: resultados. Historia 007: buzón del jugador. Historia 009: instante.

## Archivos
- src/Simulation/Commands/CommandQueue.cs
- src/Simulation/Commands/CommandSink.cs
- src/Simulation/Commands/ICommandHandler.cs
- tests/Simulation.Tests/Commands/CommandQueueTests.cs
- tests/Simulation.Tests/Commands/CommandQueueAllocationTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Commands/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test TheGrass.sln --filter "FullyQualifiedName~Commands.CommandQueue"` con solo las firmas:
```
Con error! - Con error: 22, Superado: 0, Omitido: 0, Total: 22 - TheGrass.Simulation.Tests.dll
CommandQueueAllocationTests.EmitAndApply_InTheSteadyState_AllocatesNothing: System.NotImplementedException (CommandQueue..ctor)
CommandQueueTests.RegisterHandler_Twice_Throws: System.NotImplementedException (CommandQueue..ctor)
CommandQueueTests.Apply_SystemAndModArrivingInEitherOrder_AppliesTheSystemFirst: System.NotImplementedException (CommandQueue..ctor)
```
**Verde final** (lo rellena /dev-story): `dotnet test TheGrass.sln` — Simulation 3368 de 3368 y Presentation 491 de 491; `dotnet build` sin warnings; `dotnet format --verify-no-changes` sin cambios. Sin commit de refactor.
**Coste por comando** (2026-12-08, `-c Release`, 1.000 comandos por paso, dos emisores alternos): 599 ns entre emitir, ordenar y aplicar, con 0 B asignados. Es una sola pasada corta en este equipo, no un banco de pruebas.

**El ID de texto del emisor (TD-158)**: la cola no lo necesita para ordenar ni para aplicar, y no guarda ni escribe nada fuera de la ejecución; el índice del mod solo aparece en `CommandKey` y `CommandTicket`, en memoria. Las historias 013 y 014 **sí** lo necesitarán: los sinks se piden por ID de texto (`SinkForSystem`, `SinkForMod`), pero hoy no se conserva ni `EmitterTable` ofrece la búsqueda inversa (índice → ID). Una de las dos tiene que añadirla.

**Decisiones propias** (2026-12-08, sesión sin usuario; confirmadas por el usuario):
- Decidido (2026-12-08): los manejadores se registran en la cola (`CommandQueue.RegisterHandler`), no en `CommandTypeRegistry`.
- Decidido (2026-12-08): el paso de la clave se pone al aplicar; lo pendiente se aplica en la siguiente llamada a `ApplyPending`, sea cual sea su número (sirve también para las rondas de la creación, ADR-0024).
- Decidido (2026-12-08): un comando que no se puede enviar (forma, origen o sin manejador) lanza, no se encola y no gasta secuencia; sin manejador es `InvalidOperationException`.
- Decidido (2026-12-08): `ApplyPending` desde un manejador lanza `InvalidOperationException`; un manejador que lanza deja la cola inservible.
- Decidido (2026-12-08): pedir dos veces el sink de un emisor devuelve el mismo, con un solo contador.
- Decidido (2026-12-08): no hay sink del jugador; llega con el buzón (historia 007).
- Decidido (2026-12-08): el test del desbordamiento fija el contador por reflexión, hasta que la historia 014 dé una forma de restaurarlo.
- Supresión de CA1711 en `CommandQueue`: el nombre lo fijan la historia y ADR-0003 D3.

**Desviaciones**:
- /soak-test aplazado: SimCli no existe (decisión del usuario, 2026-12-04).
- Versión del manifiesto actualizada de 2026-12-03c a 2026-12-07f; las reglas de comandos de esta capa no cambian. ADR-0003 releído con sus notas hasta el 2026-12-07.
- Implementada por la propia sesión, sin subagente.
- CA-23h solo en (a), como pide la historia, y sin hash: se comprueba el estado del dueño falso. CA-15e sin orden del jugador (historia 007) ni hash en k + 1.000 (TD-159 sigue abierta en esa parte).

## Revisión de código
Fecha: 2026-12-08 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: `CommandQueue.cs`, `CommandSink.cs`, `ICommandHandler.cs` y sus tests · Revisada por la misma sesión que la implementó, sin contexto limpio.
1. Las claves pendientes llevan `Step = 0` hasta que se aplican (`CommandQueue.Enqueue`) — Consecuencia: si el guardado y el hash escriben la clave tal cual, quien los lea creerá que el comando es del paso 0 — Propuesta: deuda (disparador: historia comandos 013).
2. Quien tenga la `CommandQueue`, que es pública, puede pedir el sink de otro emisor o llamar a `ApplyPending` — Consecuencia: «no puede emitir en nombre de otro» solo se cumple si a los sistemas se les inyecta `ICommandSink`, y Game podría tocar la cola — Propuesta: deuda (disparador: historia comandos 006, test de arquitectura).
3. Un tipo registrado sin manejador solo se detecta al emitirlo — Consecuencia: un olvido de montaje salta a mitad de partida y no al arrancar — Propuesta: deuda (disparador: la historia que monte el arranque con la cola).
4. Si un manejador lanza, `_isApplying` queda a verdadero y la llamada siguiente dice que se aplica un comando desde otro (`CommandQueue.ApplyPending`) — Consecuencia: quien depure puede ver un mensaje que tapa el error original — Propuesta: deuda (disparador: la historia del bucle, que decide qué hacer con esa excepción).
5. El coste medido (599 ns por comando) es de una sola pasada corta — Consecuencia: con miles de comandos por paso no se sabe cuánto del presupuesto de la fase 1 gasta la cola — Propuesta: deuda (disparador: historia comandos 009 o el primer /perf-profile del bucle).
6. El test del desbordamiento depende por reflexión del nombre del campo `_lastSequence` — Consecuencia: renombrarlo rompe el test — Propuesta: deuda (disparador: historia comandos 014).

## Dependencias
- Depende de: production/stories/comandos/historia-002-clave-de-orden.md
- Desbloquea: historias 004, 005, 007, 009 y 011 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (aplazado: no existe SimCli)
- [x] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A: no cambia nada visible)
- [x] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-08 · **Criterios**: 4 de 4 (aplazados: ninguno) · **Desviaciones**: /soak-test aplazado porque no existe SimCli; desviación menor: se suprime el aviso CA1711 en `CommandQueue` porque el nombre lo fijan la historia y ADR-0003 · **Evidencias**: `CommandQueueTests` y `CommandQueueAllocationTests`; al cerrar, Simulation 3368 de 3368 y Presentation 491 de 491, build sin warnings y formato sin cambios
**Revisión**: /revisar-codigo APPROVED WITH SUGGESTIONS (las seis pasan a deuda, TD-172 a TD-177) · **Captura revisada por**: N/A

## Decisiones fuera del diseño
- Las siete de «Decisiones propias» (`CommandQueue`, `CommandSink` y sus tests) · se quedan, 2026-12-08
