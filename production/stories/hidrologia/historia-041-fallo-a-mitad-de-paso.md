# Historia 041: Un fallo a mitad de paso no deja el solver a medias

> **Épica**: hidrologia (`production/epics/hidrologia.md`)
> **Estado**: Lista
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: historia/hidrologia-041-fallo-a-mitad-de-paso
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-12

## Contexto
**Especificación**: `docs/10-sistemas/agua/hidrologia/especificacion.md` (aprobado), regla 17 y «Pendiente de arquitectura» (robustez del solver; sin CA propio en `pruebas.md`)
**Pruebas**: revisión adversaria del núcleo (`production/informes/revisiones/codigo-agua-adversaria-2026-12-12.md`, H3 y sonda P15)
**Requisitos**: TR-agua-007, TR-agua-008
**ADR**: ADR-0001 (aprobado), D13; ADR-0020 (aprobado), D7
**Resumen del ADR**: las fuentes se aplican antes del primer subpaso; el estado solo se exporta entre pasos.
**Versión del ADR**: 2026-11-29 (con sus notas)
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Comprobado en el código (2026-12-12)**: `Advance` llama a `WaterSources.Apply` en el subpaso 0, que resta las extracciones de `_current` y después suma con `checked`; si la suma desborda, `_pendingSubsteps` queda sin descontar, así que otro `Advance` resta otra vez, y `ExportState` y `BeginStep` lanzan para siempre.

## Criterios de aceptación
- [ ] CA-HID041-1: una entrada cuyo destino desbordaría (agua de la celda más traslados y aportes, sumados en `long`) se rechaza en `BeginStep` sin tocar el estado; el solver admite después otro paso.
- [ ] CA-HID041-2: si `Advance` lanza por cualquier causa (en el test, un `IPartitionRunner` que lanza en el subpaso 0 con extracciones), el solver queda inválido: `Advance`, `BeginStep` y `ExportState` lanzan `InvalidOperationException` sin volver a aplicar las fuentes.
- [ ] CA-HID041-3: `Load` de un estado válido lo recupera, y los pasos siguientes son iguales bit a bit a los de un solver nuevo.

## Notas de implementación
- `[PREGUNTA: aplicada la recomendada: la comprobación de CA-1 es conservadora (no descuenta lo que la misma celda entrega en ese paso); solo afecta a láminas de unos 53 km]`
- Documentar en `IWaterSolver` que un fallo de `Advance` invalida el solver hasta `Load`.

## Fuera de alcance
- Qué hace la simulación ante el fallo (recargar, avisar) y el fallo de un despacho de GPU (029b).

## Archivos
- src/Simulation/Water/CpuWaterSolver.cs
- src/Simulation/Water/WaterSources.cs
- src/Simulation/Water/IWaterSolver.cs
- tests/Simulation.Tests/Water/SolverFailureTests.cs (nuevo)

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: 006.
- Conflictos: `CpuWaterSolver.cs` con 032 y 040; no a la vez (007 ya está implementada).
- Desbloquea: Ninguna.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Sin línea base hasta montaje 017: anotar como desviación.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.
