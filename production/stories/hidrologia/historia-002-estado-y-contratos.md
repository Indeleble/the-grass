# Historia 002: Estado del agua y contratos

> **Épica**: hidrologia (`production/epics/hidrologia.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/r5-hidrologia
> **Versión del manifiesto**: 2026-12-12b (implementada con 2026-12-08b)
> **Última actualización**: 2026-12-12

## Contexto
**Condición previa: permiso del usuario** para crear `src/Simulation/Water/` y `tests/Simulation.Tests/Water/`.
**Especificación**: `docs/10-sistemas/agua/hidrologia/especificacion.md` (aprobado), reglas 1, 6 y 17
**Pruebas**: `pruebas.md` (en borrador); sin casos propios: es el contrato que usan CA-01 a CA-22
**Requisitos**: TR-agua-001, TR-agua-003, TR-agua-007
**ADR**: ADR-0001 — Método del agua (aprobado), D4, D13 e «Interfaces»
**Resumen del ADR**: `Simulation` define el estado, `IWaterSolver` y la entrada de cada paso; el agua es un entero de 0,1 L.
**Versión del ADR**: 2026-11-29 (con sus notas)
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: contratos en `Simulation`; entradas en orden estable.
- Prohibido: Godot; `float` salvo el caudal guardado (lista nominal del test de arquitectura).
- Límite: lámina de 4 km como dos `int` por celda (agua-nucleo §2).

## Criterios de aceptación
- [x] `WaterState` guarda por celda el agua en unidades enteras de 0,1 L y, por cara este y sur, el caudal como `float32` de almacén; una partida nueva es todo 0 y con agua negativa lanza `ArgumentOutOfRangeException`. — `NewState_HasNoWaterAndNoFlow`, `Water_IsKeptPerCellInWholeUnits`, `NegativeWater_IsRejected`, `Flow_IsStoredWithSinglePrecisionPerEastAndSouthFace`
- [x] `IWaterSolver` expone `Load`, `BeginStep`, `Advance`, `TryTakeSummary`, `WaitSummary`, `RequestSheet`, `TryTakeSheet` y `ExportState`, como en ADR-0001. — `Solver_ExposesTheContractOfTheWaterAdr`
- [x] `WaterStepInput` solo acepta cada lista en su orden canónico (agua-nucleo §2); desordenada, `ArgumentException`. — `*_AreRejected`, `StepInput_KeepsEveryListGivenInCanonicalOrder`
- [x] `WaterChunkSummary` lleva por trozo `maxDepth` (0,1 mm), volumen (`long`), celdas mojadas y la cota máxima de la superficie (0,1 mm); nada en `float`. — `ChunkSummary_CarriesDepthVolumeWetCellsAndSurfacePerChunk`, `ProductionAssembly_HasNoForbiddenUse`
- [x] Determinismo y rendimiento: sin impacto esperado — son tipos.

## Notas de implementación
- La exención de `float` se amplía con los tipos nuevos que guardan caudal: ADR-0004 la limita a esos tipos; la lista del test de arquitectura es parte de esta historia.
- `SoilStepInput` y los canales no entran aquí.

## Fuera de alcance
- Historia 003: subpasos. Historia 004: el cálculo.

## Archivos
- src/Simulation/Water/WaterState.cs
- src/Simulation/Water/IWaterSolver.cs
- src/Simulation/Water/WaterStepInput.cs
- src/Simulation/Water/WaterChunkSummary.cs
- tests/Simulation.Tests/Water/WaterContractsTests.cs
- tests/Simulation.Tests/Architecture/ForbiddenApiScanner.cs
- tests/Simulation.Tests/Architecture/ForbiddenNumericApiTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test TheGrass.sln --filter "FullyQualifiedName~WaterContractsTests|FullyQualifiedName~ProductionExemptionList"`
```
System.NotImplementedException : The method or operation is not implemented.  (WaterState, WaterChunkSummary)
Assert.Equal() Failure: Collections differ  (métodos de IWaterSolver; lista de exenciones de float)
Assert.Throws() Failure: No exception was thrown  (listas fuera de orden en WaterStepInput)
```
**Verde final** (lo rellena /dev-story): `dotnet build` sin warnings · `dotnet format --verify-no-changes` OK · `dotnet test TheGrass.sln`: 7658 de 7661 pasan, 1 omitido; los 2 fallos eran presupuestos de tiempo (`ExamplePattern_ValidatesInUnder50MicrosecondsOnAverage`, `Run_WholeBattery_FitsTheTimeBudget`) con la máquina cargada, y repetidos solos pasan.

**Desviaciones**: sin /soak-test (no hay línea base; solo tipos). Las dependencias de rejilla-del-terreno están `Hecha`.

**Decisiones propias**: las listas de `WaterStepInput` son estrictamente crecientes (una clave repetida también se rechaza); `WaterState` guarda la lámina en `int` y no admite NaN, infinito ni valores fuera de `float32` en el caudal; `WaterChunkSummary` es el resumen de un paso y contiene un `ChunkWater` por trozo; la cota máxima solo significa algo con celdas mojadas; el parámetro `step` de `IWaterSolver` se llama `worldStep` (CA1716).

## Dependencias
- Depende de: production/stories/rejilla-del-terreno/historia-001-forma-e-indices.md; production/stories/rejilla-del-terreno/historia-003-capas-densas-y-lectura.md
- Desbloquea: historias 003 a 010 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Revisión de código
Fecha: 2026-12-12 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: `src/Simulation/Water/` (4)
1. Las entradas de `WaterStepInput` no rechazan unidades negativas — Consecuencia: un depósito negativo podría dejar una celda bajo 0 — Propuesta: deuda (disparador: historia 006, que aplica las listas).

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)
