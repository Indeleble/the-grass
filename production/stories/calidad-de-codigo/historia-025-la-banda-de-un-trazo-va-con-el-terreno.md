# Historia 025: La banda de un trazo va con el terreno

> **Épica**: calidad-de-codigo (`production/epics/calidad-de-codigo.md`)
> **Arreglo de**: auditoria-calidad-2027-01-01 (Q-A1: A1e)
> **Estado**: Implementada
> **Capa**: Base
> **Tipo**: Lógica (refactor puro)
> **Estimación**: S
> **Rama**: sesion/r1402-calidad-024de025
> **Versión del manifiesto**: 2027-01-02
> **Última actualización**: 2027-01-02

## Contexto
**Origen**: `StrokeBand.cs` usa `GridShape` y `CellIndex`, del terreno. `SimplePieces.cs`, que es geometría pura, le pide solo el doble del área de un anillo.
**Qué hace**: ese cálculo pasa a `RingArea`, en `Geometry`, y `StrokeBand` pasa a `World/Terrain`.
**Especificación**: N/A (sin comportamiento nuevo) · **ADR**: ADR-0016 D4 y D5 (aprobado) · **Ensamblado**: Simulation · **APIs de Godot**: ninguna

## Criterios de aceptación
- [ ] CA-H025-1: `Geometry` no usa ninguna carpeta de `Simulation` con la que forme círculo (queda `Hashing`, por `StrokeState`). El cruce `Geometry → World.Terrain` se borra de `folder-cycles-baseline.txt`.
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
**Verde final** (commits `abafdba75` y `c724ac118`):

- Antes del cambio: la batería de la 024e (`9435ad51d`).
- Después, sobre `abafdba75`: batería rápida entera `dotnet test TheGrass.sln --filter "Category!=Slow" -m:1`: `Presentation.Tests` 4292 pasan; `Simulation.Tests` 12881 pasan, 1 omitido, 0 fallan. Lentas en Release de `Geometry`, `Roads` y `World`: 320 pasan.
- Sobre `c724ac118` (TD-182): rápidas de `Geometry` y `Architecture`: 1653 pasan.
- Build sin avisos y `dotnet format --verify-no-changes` limpio (sobre `abafdba75`).
- SimCli `--seed 1 --days 1` en Release, 8 hilos, sobre `c724ac118`: día 1 12:00 `535b9d6f9013378b`, el de `main`.
- Líneas base: `folder-cycles-baseline.txt` pierde 16 líneas (las de `… -> Geometry`, más `Roads -> Indexing` y `Roads -> Routing`: ya no cierran ciclo), ninguna nueva; `size-baseline.txt` renombra `StrokeBand` y baja de 329 a 327.
- Además de `using` y nombres: `ArchitectureTests` declara `World.Terrain.StrokeBand` entre lo que `Presentation` puede usar, y el comentario de `SimplePieces.Of` deja de citar `StrokeBand`.
- TD-182 pagada en commit aparte: `StepGeometry` usa `GridResolve.CellSizeMm`.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación. (Refactor: sin test nuevo.)
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Punto del día 1 12:00.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Revisión de código
Autorrevisión de la sesión (2027-01-02) sobre `c724ac118`. No sustituye a la revisión independiente previa a la integración.
- `StrokeBand` se mueve con `git mv`; `DoubleArea` queda solo en `RingArea`; `Geometry` no usa ninguna carpeta con la que forme círculo (queda `Hashing`, por `StrokeState`).
- Veredicto: sin defectos.
