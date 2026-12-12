# Historia 008: Retardo de lectura y estado exportable

> **Épica**: hidrologia (`production/epics/hidrologia.md`)
> **Estado**: En curso
> **Capa**: Núcleo
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: sesion/r52-hidrologia
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-12

## Contexto
**Condición previa: permiso del usuario** (`src/Simulation/Water/`).
**Especificación**: `docs/10-sistemas/agua/hidrologia/especificacion.md` (aprobado), regla 17
**Pruebas**: `pruebas.md` (en borrador), CA-22d (parte en memoria)
**Requisitos**: TR-agua-007, TR-agua-008
**ADR**: ADR-0001 — Método del agua (aprobado), D5, D13 (guardado)
**Resumen del ADR**: el paso k usa el resumen k − R; si no ha llegado se espera; se guardan los R resúmenes pendientes.
**Versión del ADR**: 2026-11-29 (con sus notas; R = 8)
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: la gemela aplica el mismo retardo R.
- Prohibido: usar un resumen más viejo o más nuevo.
- Límite: sin impacto esperado.

## Criterios de aceptación
- [ ] El paso k pide N con el resumen del paso k − R; los pasos 0 a R − 1 usan el del estado inicial.
- [ ] Un doble de solver que no entrega el resumen a tiempo fuerza `WaitSummary` y no cambia el resultado.
- [ ] Exportar en una frontera de paso (estado más R resúmenes), cargar en un solver nuevo y seguir da el mismo estado que no parar.

## Notas de implementación
- `WaterSimulation` es el dueño del ciclo: planifica, llama a `BeginStep`/`Advance` y publica el resumen k − R.
- Comprobado en el código (2026-12-12): `IWaterSolver` ya tiene `TryTakeSummary` y `WaitSummary`. `CpuWaterSolver.Load` borra sus resúmenes, así que los R pendientes los guarda y los exporta `WaterSimulation`, no el solver.

## Fuera de alcance
- 015: procesos del bucle. 016: formato del guardado.

## Archivos
- src/Simulation/Water/WaterSimulation.cs
- src/Simulation/Water/CpuWaterSolver.cs
- tests/Simulation.Tests/Water/WaterSimulationDelayTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit antes que la implementación; /soak-test si cambia la simulación.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Simulation.Tests --filter FullyQualifiedName~WaterSimulationDelayTests`, con solo las firmas:
```
System.NotImplementedException : The method or operation is not implemented.
  at TheGrass.Simulation.Water.WaterSnapshot.Initial(...)
Con error:    15, Superado:     0, Omitido:     0, Total:    15
```
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/hidrologia/historia-003-planificador-de-subpasos.md; historia-005-activacion-hilos-y-reparto.md
- Desbloquea: historias 015 y 029 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
