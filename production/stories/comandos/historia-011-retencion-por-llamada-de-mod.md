# Historia 011: Los comandos de una llamada a un mod se retienen hasta que termina bien

> **Épica**: comandos (`production/epics/comandos.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/dev-comandos-011
> **Versión del manifiesto**: 2026-12-07f
> **Última actualización**: 2026-12-08

## Contexto
**Especificación**: `docs/10-sistemas/partida/opciones-y-mods/especificacion.md` (estado: aprobado), regla 21
**Pruebas**: `docs/10-sistemas/partida/tiempo/pruebas.md`, CA-23e (con un mod falso)
**Requisitos**: TR-mods-005 (parte: descartar los pendientes; límites y reintentos, ADR-0021 D8)
**ADR**: ADR-0003 — Comandos (estado: aprobado), D10
**Resumen del ADR**: los comandos de una llamada a un mod se retienen y solo pasan a la cola si la llamada termina bien; si falla o excede su tiempo, se descartan.
**Versión del ADR**: 2026-11-30
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: origen mod, emisor = ID del mod; un mod envía datos, no escribe estado.
- Obligatorio: una llamada que falla (excepción o presupuesto de operaciones, aunque el mod capture la excepción) descarta sus comandos (A-0021 D8).
- Prohibido: depender del orden de carga de los mods; registrar comandos de mods.
- Límite: sin presupuesto propio.

## Criterios de aceptación
- [x] CA-C011-1: GIVEN una llamada falsa que emite dos comandos y termina bien THEN los dos entran en la cola del paso siguiente, con origen mod y su emisor. — `Commit_CallThatEndsWell_AppliesBothCommandsInTheNextStepAsItsMod`, `Emit_WhileTheCallIsOpen_KeepsTheCommandOutOfTheQueue`
- [x] CA-C011-2: GIVEN una llamada que emite y lanza una excepción, o que el llamante marca como excedida, THEN ninguno entra, el estado no cambia y los comandos de otros mods del mismo paso se aplican. — `Dispose_CallThatThrows_…`, `Dispose_CallThatTheCallerDoesNotCommit_…`
- [x] CA-C011-3: GIVEN una llamada descartada THEN no consume secuencia: la siguiente emisión del mod sigue en la cuenta anterior; abrir una llamada con otra abierta del mismo mod → `InvalidOperationException`. (confirmado por el usuario, 2026-12-05: lo descartado no consume secuencia) — `Dispose_DiscardedCall_SpendsNoSequence`, `Open_WithACallAlreadyOpenForTheSameMod_…`
- [x] Determinismo: una excepción determinista de un mod da la misma cola en dos ejecuciones. — `Call_WithADeterministicFailure_…`

## Notas de implementación
- ADR-0021 D8 (aprobado): lo que descarta es una excepción o el presupuesto de operaciones agotado, no el tiempo, y no hay suspensión. El presupuesto es de bucle-y-hash 025 (vertical slice): aquí el llamante solo decide confirmar o descartar.

## Fuera de alcance
- Historia 015: la fachada pública en `ModApi`.

## Archivos
- src/Simulation/Commands/ModCommandScope.cs
- src/Simulation/Commands/CommandSink.cs
- tests/Simulation.Tests/Commands/ModCommandScopeTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Commands/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test TheGrass.sln --filter FullyQualifiedName~ModCommandScopeTests`
```
System.NotImplementedException : The method or operation is not implemented.
   at TheGrass.Simulation.Commands.ModCommandScope.Open(CommandQueue queue, CommandTypeRegistry types, String modId)
Con error! - Con error: 11, Superado: 0, Omitido: 0, Total: 11 - TheGrass.Simulation.Tests.dll
```
**Verde final** (lo rellena /dev-story): `dotnet test TheGrass.sln` — 3.437 (Simulation) y 491 (Presentation), 0 fallos; build sin warnings; `dotnet format --verify-no-changes` sin cambios.

El test `Commit_RefusedByAGameThatLacksAHandler_…` se añadió en la revisión, después del `feat`; se comprobó que falla con el orden contrario en `Commit` (esperaba 3, daba 1).

## Revisión de código
Fecha: 2026-12-08 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: ModCommandScope.cs, CommandSink.cs, ModCommandScopeTests.cs
1. La falta de manejador solo salta en `Commit` y deja enviados los comandos anteriores; `Open` además pide el registro aparte, que podría no ser el de la cola. — Consecuencia: con el juego mal cableado, una llamada entra a medias — Propuesta: deuda (disparador: comandos 004 integrada; la cola ofrece comprobar sin encolar y `Open` deja de pedir el registro)
2. Cada comando retenido es un objeto, y cada llamada crea su lista. — Consecuencia: basura en la fase 4 si los mods emiten mucho; hoy no hay mods — Propuesta: deuda (disparador: anfitrión de mods o bucle-y-hash 025, midiendo)
3. Fuera de una llamada, el sink de un mod encola directo. — Consecuencia: un mod que guarde su sink y emita fuera de la llamada se salta la retención — Propuesta: deuda (disparador: comandos 015)

## Desviaciones
- /soak-test aplazado: no existe SimCli (respuesta dada por el usuario).
- Proceso: el duodécimo test (un envío rechazado no reutiliza secuencias) se añadió en la revisión, después de la implementación; se comprobó que falla si se invierte el orden dentro de `Commit`.
- Suite en rojo al cerrar (2026-12-08, tras traer `main`): 3.446 de 3.447 en Simulation. Falla `StepScratchTests.ResetRentSearchAndRefresh_OnceSized_DoNotAllocate` (TD-189), ajeno a esta historia: también falla sin sus 12 tests y pasa si se ejecuta solo. Decidido (2026-12-08): se cierra la historia y el test se trata aparte. Comprobado por la principal al integrar: en `main`, con la 011 integrada, la suite completa pasa 3 de 3 (3447 tests); el fallo fue del entorno del worktree bajo carga. TD-189 sigue abierta con disparador «si falla en `main`».

## Decisiones propias
- Decidido (2026-12-08): API: `ModCommandScope.Open(queue, types, modId)` + `Commit()`; descartar es `Dispose()` sin `Commit()` (así una excepción dentro de `using` descarta sola).
- Decidido (2026-12-08): Mientras la llamada está abierta, el sink del mod retiene; fuera de una llamada sigue encolando directo, como en la 003. Que un mod no pueda emitir fuera de una llamada queda para el anfitrión y la 015.
- Decidido (2026-12-08): No se toca `CommandQueue.cs` (reclamado por la 004). Consecuencia: la forma se comprueba al emitir (por eso `Open` recibe el registro), pero la falta de manejador solo salta en `Commit`, y puede dejar la llamada a medias. Solo ocurre con el juego mal cableado.
- `Commit` en una llamada ya terminada → `InvalidOperationException`; `Dispose` repetido o tardío no hace nada.

## Dependencias
- Depende de: production/stories/comandos/historia-003-cola-y-emisores.md
- Desbloquea: historia 015 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación. (en `main`, tras integrar: 3447 de 3447 en 3 pasadas; el fallo de TD-189 fue del worktree bajo carga)
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (aplazado: no existe SimCli)
- [x] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A: no cambia nada visible)
- [x] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-08 · **Criterios**: 4 de 4 · **Desviaciones**: soak aplazado, un test añadido tras la implementación y un test ajeno en rojo (ver «Desviaciones») · **Evidencias**: `ModCommandScopeTests` (12 tests, en verde); build sin warnings y `dotnet format --verify-no-changes` sin cambios; 491 tests de Presentation en verde
**Revisión**: /revisar-codigo APPROVED WITH SUGGESTIONS (deuda TD-186 a TD-188) · **Captura revisada por**: N/A

## Decisiones fuera del diseño
- API `ModCommandScope.Open(queue, types, modId)` y `Commit()`; descartar es salir del `using` sin `Commit()` (`ModCommandScope.cs`) · se queda, 2026-12-08
- Fuera de una llamada, el sink del mod encola directo (`CommandSink.cs`) · se queda, 2026-12-08
- No se tocó `CommandQueue.cs`, reclamado entonces por la 004 · se queda, 2026-12-08
