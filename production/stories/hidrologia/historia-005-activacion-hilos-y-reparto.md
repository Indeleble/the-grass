# Historia 005: Activación, hilos y reparto del paso

> **Épica**: hidrologia (`production/epics/hidrologia.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/r31-hidrologia
> **Versión del manifiesto**: 2026-12-12b (implementada con 2026-12-08b)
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
- [x] Un trozo se activa si él o uno de sus vecinos (3 × 3) tiene agua o entradas, cada `activation_period_substeps` subpasos empezando en el 0; con activación y con todo activo, el mismo estado. — `WetChunk_ActivatesItsThreeByThreeNeighbourhood`, `ActiveChunks_AreRefreshedEveryPeriodFromSubstepZero`, `SparseActivation_GivesTheSameStateAsEverythingActive`, `LoadAfterAWetRun_…` (la parte de entradas, en la historia 006)
- [x] Mismo estado con 1 y con 16 hilos. — `OneAndSixteenThreads_GiveTheSameState`
- [x] `Advance(N)` y N veces `Advance(1)`, y cualquier troceado, dan el mismo estado; `Advance` devuelve los subpasos que faltan. — `AnyCutOfAStep_GivesTheSameStateAndCountsDown`
- [x] Llamar a `BeginStep` con el paso anterior sin terminar lanza `InvalidOperationException`. — `BeginStep_BeforeThePreviousOneEnds_Throws`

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
**Verde final** (lo rellena /dev-story): `dotnet test TheGrass.sln` (2026-12-12): Presentation 1.119 pasan; Simulation 6.811 pasan, 1 omitido y 1 falla (`ForbiddenNumericApiTests`: `Span<float>` en `WaterState.ClearCell`), corregido en el commit `fix(hidrologia-005)`; después, `ForbiddenNumericApiTests` y los tests del solver: 168 pasan. La batería entera se repite al cerrar la historia 006. `dotnet build` sin warnings y `dotnet format --verify-no-changes` en verde. Sin soak (no hay línea base).

**Desviaciones y decisiones propias**:
- El solver recibe un `IPartitionRunner` y `WaterSolverParameters` gana `ActivationPeriodSubsteps` (dato `activation_period_substeps`).
- El constructor rechaza un periodo mayor que el lado del trozo: el agua cruza como mucho una cara por subpaso, y con un periodo mayor la activación 3 × 3 no daría el mismo resultado que todo activo.
- Criterio 1, «o entradas»: el solver no admite entradas hasta la historia 006, que las activa.
- El valle de test usa trozos de hasta 16 celdas (antes, de 1 celda): mismo estado y mucho menos coste.
- Tiempos de `FlatSheetStabilityTests` medidos con otras sesiones usando la máquina: toda la batería de agua 12 min, el caso de 128 × 128 7 min 39 s (la historia 031 anotó ~2 min). Sin medida de la línea base en igualdad de carga: no se sabe cuánto es de este cambio.

## Revisión de código
Fecha: 2026-12-12 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: `CpuWaterSolver.cs`, `ActiveChunks.cs`, `WaterState.cs`, `WaterSolverParameters.cs`, tests de agua
1. `float` en `WaterState.ClearCell` (test de arquitectura en rojo) — arreglado en `fix(hidrologia-005)`.
2. `data/water/core/core.schema.json` admite `activation_period_substeps` hasta 64 y el solver rechaza más que el lado del trozo (16) — Consecuencia: un dato o mod con 17–64 pasa la validación y falla al crear el solver — Propuesta: deuda (disparador: antes de que el anfitrión cree el solver desde `data/`); bajar el máximo exige cambiar `WaterCoreDataTests`, fuera de las rutas reclamadas.
3. `CpuWaterSolver` supera las ~300 líneas — Consecuencia: cuesta más mantenerlo al añadir cotas y lluvia — Propuesta: deuda (disparador: historia 007), sacando el resumen por trozo a su clase.

## Dependencias
- Depende de: production/stories/hidrologia/historia-004-gemela-nucleo-de-superficie.md
- Desbloquea: historias 008 y 029 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)
