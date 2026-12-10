# Historia 010: Particiones fijas e `IPartitionRunner`

> **Épica**: bucle-y-hash (`production/epics/bucle-y-hash.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/cadena-hash
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-10

## Contexto
**Especificación**: `docs/10-sistemas/partida/tiempo/especificacion.md` (estado: aprobado), regla 10
**Pruebas**: `docs/10-sistemas/partida/tiempo/pruebas.md`, CA-20 (mismo hash)
**Requisitos**: TR-determinismo-005 (particiones)
**ADR**: ADR-0002 — Bucle, fases, orden y hash (estado: aprobado), D6; ADR-0004 D9
**Resumen del ADR**: las particiones las definen los datos, no los hilos; lo que cruza va a un búfer por partición combinado en orden de partición; los conflictos se resuelven por clave.
**Versión del ADR**: ADR-0002 2026-12-01; ADR-0004 2026-11-30
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: todo paralelismo usa `IPartitionRunner`; reducciones de `double` en orden de partición.
- Prohibido: `Parallel.For` con estado por hilo, `AsParallel`, `Task` con continuaciones; emitir desde una partición.
- Límite: cierre del día ≤ 50 ms de simulación.

## Criterios de aceptación
- [x] CA-B010-1: el mismo trabajo con 1, 4 y 24 hilos ejecuta las mismas particiones, cada una una vez, y la suma de `double` y la lista combinada de búferes son idénticas bit a bit. — `Run_AnyThreadCount_*`, `Run_FourThreads_RunsFourPartitionsAtTheSameTime`, `Run_ManySectionsOnOneRunner_RunsEveryPartitionOfEach`
- [x] CA-B010-2: comandos acumulados por partición se numeran tras combinar en orden de partición: misma secuencia con 1 y N hilos. — `Combine_CommandsGatheredPerPartition_AreNumberedInPartitionOrder`
- [x] CA-B010-3: conflicto entre particiones resuelto por la clave menor, no por llegada. — `LowestKeyPerTarget_*`
- [x] Tipo de valor: 0 particiones no ejecuta nada; un número negativo o menos de 1 hilo → `ArgumentOutOfRangeException`; la excepción de una partición se propaga al terminar la sección (la de la partición de menor índice). (confirmado por el usuario, 2026-12-05)

## Notas de implementación
- Grupo de hilos de trabajo propio; el número de hilos es configuración del anfitrión. Reutiliza la suma por particiones de numeros-exactos 010.

## Fuera de alcance
- Bloques de filas de las tablas: épica entidades.

## Archivos
- src/Simulation/Loop/IPartitionRunner.cs
- src/Simulation/Loop/PartitionRunner.cs
- src/Simulation/Loop/PartitionBuffers.cs
- tests/Simulation.Tests/Loop/PartitionRunnerTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Loop/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test TheGrass.sln --filter "FullyQualifiedName~PartitionRunnerTests"` — build sin warnings con esqueletos que solo lanzan `NotImplementedException`; fallan las pruebas nuevas por esa razón:
```
LowestKeyPerTarget_TwoPartitionsClaimOneTarget_TheLowerKeyWins [FAIL]
  System.NotImplementedException : The method or operation is not implemented.  (PartitionBuffers`1..ctor)
Run_AnyThreadCount_RunsEveryPartitionExactlyOnce(threadCount: 1) [FAIL]
  System.NotImplementedException : The method or operation is not implemented.  (PartitionRunner..ctor)
Constructor_FewerThanOneThread_Throws(threadCount: 0) [FAIL]
  Expected: typeof(System.ArgumentOutOfRangeException)  Actual: typeof(System.NotImplementedException)
```
**Verde final** (lo rellena /dev-story): `dotnet test TheGrass.sln` — 4735 pasan en `Simulation.Tests` y 605 en `Presentation.Tests`, 0 fallan · build sin warnings · `dotnet format --verify-no-changes` limpio.

## Desviaciones
- Soak aplazado: no existe SimCli (decisión del usuario). Nada del bucle usa todavía el ejecutor, así que el estado de la partida no cambia.
- La versión del manifiesto pasa de 2026-12-03c a la vigente, 2026-12-08b (decisión del usuario).
- `StepContext` no lleva todavía `IPartitionRunner Partitions` (ADR-0002, Interfaces): ningún proceso lo usa y no está en los archivos de la historia.

## Decisiones propias
- Una excepción no corta la sección: se ejecutan todas las particiones y se lanza la de menor índice, con su tipo original (`PartitionRunner.cs`).
- Con N hilos, el hilo que llama trabaja como uno más; se crean N − 1 (`PartitionRunner.cs`).
- Lanzar una sección desde dentro de otra → `InvalidOperationException` con cualquier número de hilos; tras `Dispose`, `ObjectDisposedException` (`PartitionRunner.cs`).
- Los ganadores de un conflicto salen en orden de clave; a igual clave gana la partición menor (`PartitionBuffers.cs`). Decidido (2026-12-10)
- La clave es un tipo de valor (número o tupla de números), para excluir texto ordenado según el idioma del equipo (`PartitionBuffers.cs`).

## Dependencias
- Depende de: production/stories/numeros-exactos/historia-010-reducciones-en-orden-fijo.md; production/stories/comandos/historia-003-cola-y-emisores.md; production/stories/bucle-y-hash/historia-006-fases-del-paso.md
- Desbloquea: historia 011 de esta épica; épica entidades

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (aplazado, ver Desviaciones)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (no aplica)
- [ ] /revisar-codigo aprobado. (solo autorrevisión, ver Notas de cierre)

## Revisión de código
Fecha: 2026-12-10 · Veredicto: APPROVED WITH SUGGESTIONS · Autorrevisión (la misma sesión que implementó, sin contexto limpio) · Archivos: `IPartitionRunner.cs`, `PartitionRunner.cs`, `PartitionBuffers.cs`, `PartitionRunnerTests.cs`
1. `StepContext` no expone `IPartitionRunner` — Consecuencia: el primer proceso que quiera paralelizar tendrá que añadirlo — Propuesta: deuda (disparador: primera sección en paralelo de un proceso, épica entidades).
2. `PartitionBuffers<T>` no se reutiliza y `Combine` crea una lista en cada llamada — Consecuencia: ninguna mientras no haya usuarios; sin medir — Propuesta: descartar hasta que un perfil lo señale.

## Notas de cierre
**Cerrada**: 2026-12-10 · **Criterios**: 4 de 4 (aplazados: ninguno) · **Desviaciones**: soak aplazado (no existe SimCli, aceptada); sin `/revisar-codigo` independiente (aceptada); rama de la cadena `sesion/cadena-hash`; `StepContext` sin `IPartitionRunner` (TD-329) · **Evidencias**: `PartitionRunnerTests`; build sin warnings, 4838 tests de Simulation y 605 de Presentation en verde y format limpio con `main` traído
**Revisión**: autorrevisión sin contexto limpio, APPROVED WITH SUGGESTIONS · **Captura revisada por**: N/A
## Decisiones fuera del diseño
- A igual clave gana la partición menor y los ganadores salen en orden de clave (`PartitionBuffers.cs`) · se queda, 2026-12-10
- Una excepción no corta la sección y se lanza la de la partición menor (`PartitionRunner.cs`) · se queda (confirmada el 2026-12-05)
- Una sección dentro de otra lanza `InvalidOperationException`; tras `Dispose`, `ObjectDisposedException` (`PartitionRunner.cs`) · se queda, 2026-12-10
- La clave de conflicto es un tipo de valor, nunca texto (`PartitionBuffers.cs`) · se queda, 2026-12-10
