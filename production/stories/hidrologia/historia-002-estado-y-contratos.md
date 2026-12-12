# Historia 002: Estado del agua y contratos

> **Épica**: hidrologia (`production/epics/hidrologia.md`)
> **Estado**: En curso
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/r5-hidrologia
> **Versión del manifiesto**: 2026-12-08b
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
- [ ] `WaterState` guarda por celda el agua en unidades enteras de 0,1 L y, por cara este y sur, el caudal como `float32` de almacén; una partida nueva es todo 0 y con agua negativa lanza `ArgumentOutOfRangeException`.
- [ ] `IWaterSolver` expone `Load`, `BeginStep`, `Advance`, `TryTakeSummary`, `WaitSummary`, `RequestSheet`, `TryTakeSheet` y `ExportState`, como en ADR-0001.
- [ ] `WaterStepInput` solo acepta cada lista en su orden canónico (agua-nucleo §2); desordenada, `ArgumentException`.
- [ ] `WaterChunkSummary` lleva por trozo `maxDepth` (0,1 mm), volumen (`long`), celdas mojadas y la cota máxima de la superficie (0,1 mm); nada en `float`.
- [ ] Determinismo y rendimiento: sin impacto esperado — son tipos.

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
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/rejilla-del-terreno/historia-001-forma-e-indices.md; production/stories/rejilla-del-terreno/historia-003-capas-densas-y-lectura.md
- Desbloquea: historias 003 a 010 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
