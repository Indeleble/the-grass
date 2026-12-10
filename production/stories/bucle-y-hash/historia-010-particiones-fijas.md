# Historia 010: Particiones fijas e `IPartitionRunner`

> **Épica**: bucle-y-hash (`production/epics/bucle-y-hash.md`)
> **Estado**: En curso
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
- [ ] CA-B010-1: el mismo trabajo con 1, 4 y 24 hilos ejecuta las mismas particiones, cada una una vez, y la suma de `double` y la lista combinada de búferes son idénticas bit a bit.
- [ ] CA-B010-2: comandos acumulados por partición se numeran tras combinar en orden de partición: misma secuencia con 1 y N hilos.
- [ ] CA-B010-3: conflicto entre particiones resuelto por la clave menor, no por llegada.
- [ ] Tipo de valor: 0 particiones no ejecuta nada; un número negativo o menos de 1 hilo → `ArgumentOutOfRangeException`; la excepción de una partición se propaga al terminar la sección (la de la partición de menor índice). (confirmado por el usuario, 2026-12-05)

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
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/numeros-exactos/historia-010-reducciones-en-orden-fijo.md; production/stories/comandos/historia-003-cola-y-emisores.md; production/stories/bucle-y-hash/historia-006-fases-del-paso.md
- Desbloquea: historia 011 de esta épica; épica entidades

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
