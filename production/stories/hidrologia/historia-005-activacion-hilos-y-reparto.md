# Historia 005: Activación, hilos y reparto del paso

> **Épica**: hidrologia (`production/epics/hidrologia.md`)
> **Estado**: En curso
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/r31-hidrologia
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-11

## Contexto
**Condición previa: permiso del usuario** (`src/Simulation/Water/`).
**Especificación**: `docs/10-sistemas/agua/hidrologia/especificacion.md` (aprobado), regla 17
**Pruebas**: `docs/20-arquitectura/agua-nucleo.md` §11 (filas Hilos, Reparto y Activación); ADR-0001, criterios de validación. (CA-22a, el hash de un año en dos procesos, es de la historia 015.)
**Requisitos**: TR-agua-004, TR-agua-007, TR-agua-013
**ADR**: ADR-0001 — Método del agua (aprobado), D6, D10
**Resumen del ADR**: listas de trozos activos de capacidad fija; el reparto en fotogramas no cambia el resultado.
**Versión del ADR**: 2026-11-29
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: mismo hash con cualquier número de hilos.
- Prohibido: que el reparto cambie la secuencia de núcleos.
- Límite: coste proporcional a los trozos activos.

## Criterios de aceptación
- [ ] Un trozo se activa si él o uno de sus vecinos (3 × 3) tiene agua o entradas, cada `activation_period_substeps` subpasos empezando en el 0; con activación y con todo activo, el mismo estado.
- [ ] Mismo estado con 1 y con 16 hilos.
- [ ] `Advance(N)` y N veces `Advance(1)`, y cualquier troceado, dan el mismo estado; `Advance` devuelve los subpasos que faltan.
- [ ] Llamar a `BeginStep` con el paso anterior sin terminar lanza `InvalidOperationException`.

## Notas de implementación
- Si la activación dispersa no garantiza el mismo resultado que todo activo, se para y se consulta (`agua-nucleo.md` §11, a contrastar).
- Hilos con `IPartitionRunner` (ADR-0002); sumas en orden estable.

## Fuera de alcance
- El presupuesto por fotograma (lo decide el anfitrión, `src/Game`).

## Archivos
- src/Simulation/Water/CpuWaterSolver.cs
- src/Simulation/Water/ActiveChunks.cs
- tests/Simulation.Tests/Water/CpuWaterSolverDeterminismTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test TheGrass.sln --filter CpuWaterSolverDeterminismTests`, con el constructor y el parámetro solo como firmas (2026-12-12): `Con error: 11, Superado: 5, Total: 16`.
- `DryMap_ComputesNoChunk`: `Assert.NotEmpty() Failure: Collection was empty`.
- `WetChunk_…`, `SparseActivation_…`, `LoadAfterAWetRun_…`: `Sequence contains no elements` (el solver no usa el repartidor: no calcula por trozos).
- `OneAndSixteenThreads_…`: `Assert.True() Failure` (ninguna sección repartida); `ActiveChunks_…` y `ActivationPeriodLongerThanAChunk_IsRejected` también fallan.
- Pasan ya los 4 casos de `AnyCutOfAStep_…` y `BeginStep_BeforeThePreviousOneEnds_Throws`: esos dos criterios los cumple el código de la historia 004.
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/hidrologia/historia-004-gemela-nucleo-de-superficie.md
- Desbloquea: historias 008 y 029 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
