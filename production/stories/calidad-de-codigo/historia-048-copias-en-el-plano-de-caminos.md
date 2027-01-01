# Historia 048: Quitar las copias del plano de caminos

> **Épica**: calidad-de-codigo (`production/epics/calidad-de-codigo.md`)
> **Arreglo de**: auditoria-calidad-2027-01-01 (Q-H4 y Q-H6)
> **Estado**: Bloqueada (090 de herramientas)
> **Capa**: Núcleo
> **Tipo**: Lógica (refactor)
> **Estimación**: M
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2027-01-01

## Contexto
**Origen**: la 090 de herramientas ya parte `RoadPlanEvaluator.cs` y `RoadPlanJunctions.cs`, pero solo mueve. Quedan copias: `ExistingStop` dos veces (`RoadPlanJunctions.cs:468` y `:613`), `NotBuildable` (`:726`) igual que el de `ClassedReason` (`RoadPlanEvaluator.cs:148`), y `PositionOf` en el evaluador (`:431`), en las uniones (`:280`) y en la topología (`RoadPlanTopology.cs:276`).
**Qué hace**: una sola versión de cada una, y los cortes de curva fuera de `PlanJunctionSet`.
**Especificación**: N/A (sin comportamiento nuevo) · **ADR**: ADR-0016 (aprobado) · **Ensamblado**: Simulation · **APIs de Godot**: ninguna

## Criterios de aceptación
- [ ] CA-H048-1: `ExistingStop`, `NotBuildable` y `PositionOf` están escritas una vez cada una.
- [ ] CA-H048-2: los cortes de curva (`CurveCut` y quien los calcula) están en su propia clase y `PlanJunctionSet` baja de 300 líneas, o la ficha dice por qué no.
- [ ] CA-H048-3: sin cambio de comportamiento: batería rápida y lentas de `Roads` en verde antes y después, sin tocar aserciones; SimCli día 1 12:00 con el mismo hash que `main`.
- [ ] CA-H048-4: commits solo `refactor(...)`, uno por copia.

## Archivos
Contados sobre el código (2027-01-01) con los nombres que deja la 090, 5 de producción (`src/Simulation/Roads/`):
- PlanJunctionSet.cs
- PlanCurveCuts.cs (nuevo)
- RoadPlanJunctions.cs
- RoadPlanEvaluator.cs
- RoadPlanTopology.cs

Se vuelven a contar cuando la 090 esté integrada.

## Fuera de alcance
Lo que ya hace la 090 (mover cada clase a su archivo).

## Dependencias
Depende de: herramientas 090 (sus cifras son del 2026-12-23: hoy son 513 y 744 líneas). En serie con herramientas 083 y caminos 042d.

## Evidencias
**Exigido**: los tests existentes en verde y el hash.
**Fallo inicial**: N/A (refactor puro, sin comportamiento nuevo)
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación. (Refactor: sin test nuevo.)
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Punto del día 1 12:00.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
