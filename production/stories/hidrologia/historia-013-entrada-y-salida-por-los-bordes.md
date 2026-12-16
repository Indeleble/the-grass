# Historia 013: Entrada y salida por los bordes

> **Épica**: hidrologia (`production/epics/hidrologia.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/r70-hidrologia
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-12

## Contexto
**Condición previa: permiso del usuario** (`src/Simulation/Water/`).
**Especificación**: `docs/10-sistemas/agua/hidrologia/especificacion.md` (aprobado), reglas 2 y 13
**Pruebas**: `pruebas.md` (en borrador), CA-16b, CA-16c, CA-02b (superficie)
**Requisitos**: TR-agua-001
**ADR**: ADR-0001 — Método del agua (aprobado), D4
**Resumen del ADR**: balance exacto en enteros; las entradas de cada paso llegan en orden estable.
**Versión del ADR**: 2026-11-29
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: lo que entra y lo que sale se cuenta en enteros.
- Prohibido: que salga agua por una celda que no es de salida.
- Límite: sin impacto esperado.

## Criterios de aceptación
- [x] El volumen de F1 de cada paso se reparte a partes iguales entre las celdas de entrada, con el resto guardado. — `Split_GivesEveryInletTheSameAndKeepsTheRest`, `Restore_ContinuesFromTheRemainder`
- [x] CA-16c: una entrada tapada por un muro o un relleno recibe el mismo volumen, sobre su superficie. — `CoveredInlet_TakesTheSameVolumeOnItsSurface`
- [x] CA-16b: por las celdas de salida el agua sale sin remansarse; la celda de borde de ladera no suelta nada. — `Outlet_LetsTheWaterOutWithoutBackingUp`, `BorderCellThatIsNoOutlet_LetsNothingOut`
- [x] El resumen lleva lo que entró y lo que salió, y el balance cierra exacto. — `EveryStep_BalancesExactlyWhatEnteredAndLeft` (CA-02b, superficie)

## Notas de implementación
- Las celdas de entrada y salida llegan como argumento (las dará el mapa estático de generación).
- La condición de borde de salida se toma del prototipo (gradiente normal); si no la tiene, se consulta.

## Fuera de alcance
- El mapa estático (generación 015).

## Archivos
- src/Simulation/Water/RiverBoundary.cs
- src/Simulation/Water/CpuWaterSolver.cs
- src/Simulation/Water/WaterStepInput.cs
- src/Simulation/Water/WaterSources.cs
- src/Simulation/Water/WaterChunkSummary.cs
- tests/Simulation.Tests/Water/RiverBoundaryTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~RiverBoundaryTests"`, con solo las firmas: `Con error: 12, Superado: 0`. Diez fallan por `System.NotImplementedException` (constructor de `RiverBoundary`); `StepInput_RejectsBadBorderLists` y `Solver_RejectsAnOutletBeyondTheMap`, porque aún no se valida (`Expected: ArgumentException` / `ArgumentOutOfRangeException`).
**Verde final** (lo rellena /dev-story): `dotnet test TheGrass.sln` — Simulation 7463/7463, Presentation 1119/1119; `dotnet build` sin warnings; `dotnet format --verify-no-changes` limpio. Sin `/soak-test` (indicado para la sesión; el agua aún no está en el bucle).

## Decisiones y desviaciones
- [Confirmado por el usuario, 2026-12-12, D30 — condición de salida] Las notas pedían «gradiente normal» del prototipo y que, si no la tenía, se consultara. No la tiene: los spikes del agua usan un sumidero libre (la celda de salida se vacía tras cada subpaso, `IntWater.cs`). Se aplica ese sumidero; cumple la regla 13 y CA-16b.
- Las celdas de salida viajan en `WaterStepInput.Outlets` y el agua del río en `WaterStepInput.RiverInflows`, aparte de los aportes; las da `RiverBoundary`.
- El resto del reparto (menor que el número de entradas, en 0,1 L) es `RiverBoundary.Remainder`, con `Restore`.
- Dependencias 004, 007 y 012 en `Implementada`, no `Hecha`; se sigue.
- Manifiesto actualizado de 2026-12-08b a 2026-12-12b; ninguna regla nueva afecta a esta historia.
- Dos archivos más de los previstos (`WaterSources.cs`, `WaterChunkSummary.cs`); 5 de 6.

## Revisión de código
Fecha: 2026-12-12 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: RiverBoundary.cs, CpuWaterSolver.cs, WaterStepInput.cs, WaterSources.cs, WaterChunkSummary.cs
1. `RiverInflow.Remainder` y `RiverBoundary.Remainder` son estado del agua y aún no los conecta, guarda ni entra en el hash ningún sistema; lo mismo `RiverInflowUnits` y `OutflowUnits` de los resúmenes pendientes — Consecuencia: al cargar, el caudal y el saldo del valle se desviarían y el hash no coincidiría — Propuesta: deuda (disparador: historias 015/016).
2. `Outlets` y `RiverInflows` son opcionales en `WaterStepInput`; quien monte el paso y el asentamiento tiene que ponerlos — Consecuencia: sin salidas, el agua se embalsa en el borde sin ningún error — Propuesta: deuda (disparador: historia 015, que los conecte con un test).

## Dependencias
- Depende de: production/stories/hidrologia/historia-004-gemela-nucleo-de-superficie.md; historia-007-cotas-editadas-y-obstaculos.md; historia-012-caudal-de-entrada-y-pico.md
- Desbloquea: historia 028 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)
