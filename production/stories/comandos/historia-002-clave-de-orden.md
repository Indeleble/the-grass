# Historia 002: `CommandKey`: el orden total de aplicación

> **Épica**: comandos (`production/epics/comandos.md`)
> **Estado**: En curso
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/dev-comandos-002
> **Versión del manifiesto**: 2026-12-07f
> **Última actualización**: 2026-12-07

## Contexto
**Especificación**: `docs/10-sistemas/partida/tiempo/especificacion.md` (estado: aprobado), regla 10 (orden total por origen, no por llegada)
**Pruebas**: `docs/10-sistemas/partida/tiempo/pruebas.md`, CA-15e, CA-23e (f)
**Requisitos**: TR-trazado-006, TR-tiempo-013 (parte: emisores por ID ordinal)
**ADR**: ADR-0003 — Comandos (estado: aprobado), D4
**Resumen del ADR**: clave (paso, etapa, instante, origen, emisor, secuencia); etapas `Terrain` y `General`; origen jugador → sistemas → mods; el emisor es el índice ordinal del ID de texto del sistema o del mod.
**Versión del ADR**: 2026-11-30
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: una sola cola ordenada por (paso, etapa, instante, origen, emisor, secuencia).
- Prohibido: resolver por «el primero que llega» ni por el orden de un contenedor, de registro o de carga.
- Límite: sin presupuesto propio.

## Criterios de aceptación
- [ ] CA-C002-1: GIVEN claves que difieren en un solo campo WHEN se comparan THEN manda, en este orden, paso, etapa (`Terrain` antes), instante, origen (jugador, sistema, mod), emisor y secuencia; barajar la lista y ordenarla da siempre la misma secuencia (CA-15e).
- [ ] CA-C002-2: GIVEN los ID de emisor «a», «Z» y «b» en cualquier orden de alta THEN los índices siguen la comparación ordinal («Z», «a», «b»); GIVEN un mod más THEN las claves de los sistemas no cambian; GIVEN un ID repetido THEN `InvalidOperationException`.
- [ ] CA-C002-3 (tipo de valor): `default(CommandKey)` es paso 0, `Terrain`, instante 0, jugador, emisor 0, secuencia 0; la clave no valida rangos (lo hace la emisión) ni lanza excepciones; un emisor con ID `""` → `ArgumentException`. (confirmado por el usuario, 2026-12-05: la clave no valida y el default es la primera clave posible)
- [ ] Determinismo: el orden no depende de la cultura, de hilos ni del orden de carga.

## Notas de implementación
- `CommandKey` es un `readonly record struct` que implementa `IComparable<CommandKey>`; las firmas son las de «Interfaces» de ADR-0003.
- Los dos espacios de emisores (sistemas y mods) se numeran por separado; el jugador es un único emisor.
- No se añaden más etapas sin sustituir ADR-0003.

## Fuera de alcance
- Historia 003: la cola y la secuencia por emisor. Historia 009: uso del instante.

## Archivos
- src/Simulation/Commands/CommandKey.cs
- src/Simulation/Commands/EmitterTable.cs
- tests/Simulation.Tests/Commands/CommandKeyTests.cs
- tests/Simulation.Tests/Commands/EmitterTableTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Commands/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test TheGrass.sln --filter "FullyQualifiedName~Commands.CommandKeyTests|FullyQualifiedName~Commands.EmitterTableTests"` con solo las firmas:
```
Con error! - Con error: 28, Superado: 0, Omitido: 0, Total: 28 - TheGrass.Simulation.Tests.dll
CommandKeyTests.Default_IsTheFirstKeyPossible: System.NotImplementedException (CommandKey.CompareTo)
EmitterTableTests.Indices_OneModMore_LeaveTheSystemsAsTheyWere: System.NotImplementedException (EmitterTable..ctor)
EmitterTableTests.Create_EmptyModId_Fails: Expected System.ArgumentException, Actual System.NotImplementedException
```
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/comandos/historia-001-tipos-de-comando-y-forma.md
- Desbloquea: historia 003 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
