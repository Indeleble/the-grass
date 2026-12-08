# Historia 003: La cola y los emisores: aplicar en la fase 1 del paso siguiente

> **Épica**: comandos (`production/epics/comandos.md`)
> **Estado**: En curso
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
- [ ] CA-C003-1: GIVEN un comando emitido en el paso k, también desde un manejador durante la fase 1 de k, THEN no se aplica en k y se aplica en la fase 1 de k + 1.
- [ ] CA-C003-2: GIVEN dos comandos de sistema C1 (borra el nodo N de un dueño falso) y C2 (une un camino a N) emitidos en ese orden, y las mismas emisiones con los emisores registrados o invocados en otro orden, WHEN se aplican THEN C1 se aplica y C2 se rechaza sin cambiar el estado, igual en todas las ejecuciones (CA-23h a, CA-15e).
- [ ] CA-C003-3: GIVEN un sink de un emisor WHEN emite en varios pasos THEN su secuencia crece de 1 en 1, empieza en 1 y no se reinicia; no puede emitir en nombre de otro; en el desbordamiento de `long` lanza `OverflowException`; `default(CommandTicket)` (secuencia 0) no corresponde a ningún comando. (confirmado por el usuario, 2026-12-05: la secuencia empieza en 1)
- [ ] Rendimiento: 0 asignaciones por comando de tamaño fijo en régimen estable (ADR-0003, «Criterios de validación»); el coste por comando se anota.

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
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/comandos/historia-002-clave-de-orden.md
- Desbloquea: historias 004, 005, 007, 009 y 011 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
