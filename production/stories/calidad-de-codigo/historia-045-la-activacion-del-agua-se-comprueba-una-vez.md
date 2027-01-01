# Historia 045: La activación del agua se comprueba en un solo sitio

> **Épica**: calidad-de-codigo (`production/epics/calidad-de-codigo.md`)
> **Arreglo de**: auditoria-calidad-2027-01-01 (Q-H6)
> **Estado**: Bloqueada (041)
> **Capa**: Núcleo
> **Tipo**: Lógica (refactor)
> **Estimación**: S
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2027-01-01

## Contexto
**Origen**: `ThrowIfWaterCouldOutrunTheActiveChunks` está igual en `CpuWaterSolver.cs:414` y `GpuWaterSolver.cs:452`. El segundo comentario pide que sea «la misma comprobación y el mismo error».
**Qué hace**: la comprobación pasa a `WaterSolverParameters`. De paso, `ArcFromTangent` usa el divisor común de la 041.
**Especificación**: N/A (sin comportamiento nuevo) · **ADR**: ADR-0001 y ADR-0004 (aprobados) · **Ensamblado**: Simulation y WaterGpu · **APIs de Godot**: ninguna nueva

## Criterios de aceptación
- [ ] CA-H045-1: tests propios, escritos antes: periodo 0, 1, igual al lado del trozo y uno más; con el mismo texto de error que hoy.
- [ ] CA-H045-2: los dos solucionadores llaman al método común y no tienen copia; `ArcFromTangent`, tampoco.
- [ ] CA-H045-3: sin cambio de comportamiento: batería rápida y lentas de `Water` y `Geometry` en verde antes y después, sin tocar aserciones; SimCli día 1 12:00 con el mismo hash que `main`.

## Archivos
Contados sobre el código (2027-01-01), 4 de producción:
- src/Simulation/Water/WaterSolverParameters.cs
- src/Simulation/Water/CpuWaterSolver.cs
- src/WaterGpu/GpuWaterSolver.cs
- src/Simulation/Geometry/ArcFromTangent.cs

## Fuera de alcance
Partir los solucionadores.

## Dependencias
Depende de: 041. En serie con las que tocan los solucionadores: acequias 010 y 021, obras 033 e hidrología 034c, 035, 039a a 039e y 046b.

## Evidencias
**Exigido**: test de la comprobación, los existentes en verde y el hash.
**Fallo inicial** (lo rellena /dev-story, con aserción):
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Punto del día 1 12:00.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
