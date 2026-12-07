# Historia 002: `CommandKey`: el orden total de aplicación

> **Épica**: comandos (`production/epics/comandos.md`)
> **Estado**: Hecha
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
- [x] CA-C002-1: GIVEN claves que difieren en un solo campo WHEN se comparan THEN manda, en este orden, paso, etapa (`Terrain` antes), instante, origen (jugador, sistema, mod), emisor y secuencia; barajar la lista y ordenarla da siempre la misma secuencia (CA-15e).
- [x] CA-C002-2: GIVEN los ID de emisor «a», «Z» y «b» en cualquier orden de alta THEN los índices siguen la comparación ordinal («Z», «a», «b»); GIVEN un mod más THEN las claves de los sistemas no cambian; GIVEN un ID repetido THEN `InvalidOperationException`.
- [x] CA-C002-3 (tipo de valor): `default(CommandKey)` es paso 0, `Terrain`, instante 0, jugador, emisor 0, secuencia 0; la clave no valida rangos (lo hace la emisión) ni lanza excepciones; un emisor con ID `""` → `ArgumentException`. (confirmado por el usuario, 2026-12-05: la clave no valida y el default es la primera clave posible)
- [x] Determinismo: el orden no depende de la cultura, de hilos ni del orden de carga.

Cobertura: CA-C002-1, `CommandKeyTests.CompareTo_*` y `Sort_ShuffledKeys_AlwaysGivesTheSameSequence`; CA-C002-2, `EmitterTableTests.Indices_*` y `Create_Repeated*`; CA-C002-3, `CommandKeyTests.Default_IsTheFirstKeyPossible`, `CompareTo_ValuesOutOfAnyRange_*` y `EmitterTableTests.Create_Empty*`; determinismo, `Sort_UnderAnyCulture_*`, `Indices_UnderAnyCulture_*` e `Indices_AnyRegistrationOrder_*` (hilos: la clave es un valor y la tabla es inmutable, sin test propio).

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
**Verde final** (lo rellena /dev-story): `dotnet test TheGrass.sln` — Simulation 3217 de 3217 y Presentation 491 de 491; `dotnet build` sin warnings; `dotnet format --verify-no-changes` sin cambios.

**Decisiones propias** (2026-12-07, sesión sin usuario):
- Decidido (2026-12-07): `EmitterTable` se construye de una vez con las dos listas de ID, inmutable, con `OfSystem` y `OfMod`; no hay alta y cierre.
- Decidido (2026-12-07): un mismo ID puede ser de un sistema y de un mod (dos espacios, notas de implementación); repetido dentro de uno es `InvalidOperationException`.
- Decidido (2026-12-07): preguntar por un ID que no está en la tabla es `KeyNotFoundException`, como en `CommandTypeRegistry`.
- Decidido (2026-12-07): solo se rechaza el ID nulo o vacío; la forma del ID la valida quien lo declara.
- Decidido (2026-12-07): `CommandKey` define `<`, `<=`, `>` y `>=` porque el analizador CA1036 lo exige.

**Desviaciones**:
- /soak-test aplazado: SimCli no existe (decisión del usuario, 2026-12-04).
- Versión del manifiesto actualizada de 2026-12-03c a 2026-12-07f; las reglas de la clave no cambian.
- Implementada por la propia sesión, sin subagente.

## Revisión de código
Fecha: 2026-12-07 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: `CommandKey.cs`, `EmitterTable.cs` y sus tests
1. El índice de un mod cambia al añadir o quitar otro mod que vaya antes en orden ordinal (D4), pero ADR-0003 («Determinismo y mods») dice que las claves de los demás emisores no cambian — Consecuencia: si el guardado escribe el índice y se carga con otros mods, un comando pendiente o un contador de secuencia puede pasar a otro mod — Propuesta: deuda (disparador: historias comandos 013 y 014: guardar el ID de texto del emisor, no el índice) y nota admin en el ADR.
2. CA-15e queda cubierto solo en el orden de la clave; la aplicación real con distinto orden de llegada y el hash en k + 1.000 no se pueden probar sin cola — Consecuencia: el criterio de `pruebas.md` puede darse por cubierto sin estarlo — Propuesta: deuda (disparador: historia comandos 003 o la que monte el bucle con comandos).
3. `CommandKeyTests.cs`, `CompareTo_ValuesOutOfAnyRange_OrdersThemWithoutThrowing`: una línea pasa de 120 caracteres — Consecuencia: ninguna — Propuesta: descartar.

## Dependencias
- Depende de: production/stories/comandos/historia-001-tipos-de-comando-y-forma.md
- Desbloquea: historia 003 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (aplazado: no existe SimCli)
- [x] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A: no cambia nada visible)
- [x] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-07 · **Criterios**: 4 de 4 (CA-15e solo en el orden de la clave, TD-159) · **Desviaciones**: /soak-test aplazado porque no existe SimCli (decisión del usuario) · **Evidencias**: `CommandKeyTests` y `EmitterTableTests`; Simulation 3217 de 3217 y Presentation 491 de 491
**Revisión**: /revisar-codigo APPROVED WITH SUGGESTIONS (1 → TD-158, 2 → TD-159, 3 descartada) · **Captura revisada por**: N/A

## Decisiones fuera del diseño
- `EmitterTable` inmutable, construida de una vez, con `OfSystem` y `OfMod` (`EmitterTable.cs`) · se queda, 2026-12-07
- Un mismo ID puede ser de un sistema y de un mod; repetido dentro de un grupo, `InvalidOperationException` (`EmitterTable.cs`) · se queda, 2026-12-07
- Pedir un ID que no está lanza `KeyNotFoundException` (`EmitterTable.cs`) · se queda, 2026-12-07
- Solo se rechaza un ID nulo o vacío (`EmitterTable.cs`) · se queda, 2026-12-07
- `CommandKey` define `<`, `<=`, `>` y `>=` por CA1036 (`CommandKey.cs`) · se queda, 2026-12-07
