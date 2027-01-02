# Historia 025: La banda de un trazo va con el terreno

> **Épica**: calidad-de-codigo (`production/epics/calidad-de-codigo.md`)
> **Arreglo de**: auditoria-calidad-2027-01-01 (Q-A1: A1e)
> **Estado**: Bloqueada (024a y 024e)
> **Capa**: Base
> **Tipo**: Lógica (refactor puro)
> **Estimación**: S
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2027-01-01

## Contexto
**Origen**: `StrokeBand.cs` usa `GridShape` y `CellIndex`, del terreno. `SimplePieces.cs`, que es geometría pura, le pide solo el doble del área de un anillo.
**Qué hace**: ese cálculo pasa a `RingArea`, en `Geometry`, y `StrokeBand` pasa a `World/Terrain`.
**Especificación**: N/A (sin comportamiento nuevo) · **ADR**: ADR-0016 D4 y D5 (aprobado) · **Ensamblado**: Simulation · **APIs de Godot**: ninguna

## Criterios de aceptación
- [ ] CA-H025-1: `Geometry` no usa ninguna otra carpeta de `Simulation`. El cruce `Geometry → World.Terrain` se borra de `folder-cycles-baseline.txt`.
- [ ] CA-H025-2: `DoubleArea` está escrito una sola vez, en `RingArea`.
- [ ] CA-H025-3: sin cambio de comportamiento: batería rápida y lentas de `Geometry`, `Roads` y `World` en verde antes y después, sin tocar aserciones (solo `using` y el nombre de `RingArea`); SimCli día 1 12:00 con el mismo hash que `main`.
- [ ] CA-H025-4: commits solo `refactor(...)`, con `git mv`.

## Archivos
Contados sobre el código (2027-01-01), 3 de producción (`src/Simulation/`):
- Geometry/RingArea.cs (nuevo)
- Geometry/SimplePieces.cs
- World/Terrain/StrokeBand.cs (viene de `Geometry/`)

Los demás usuarios (`RoadPlanSurface`, `RoadSurfaceCells`, `TerraformingPlanEvaluator` y cinco de Presentation) ya tienen el `using` de `World.Terrain`.

## Fuera de alcance
Partir `StrokeBand`.

## Dependencias
Depende de: 024a y 024e (las partes de la 024).

## Evidencias
**Exigido**: los tests existentes en verde, el hash y la línea base más corta.
**Fallo inicial**: N/A (refactor puro, sin comportamiento nuevo)
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación. (Refactor: sin test nuevo.)
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Punto del día 1 12:00.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
