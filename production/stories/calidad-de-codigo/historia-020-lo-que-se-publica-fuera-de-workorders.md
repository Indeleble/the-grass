# Historia 020: Lo que se publica de las obras sale de WorkOrders

> **Épica**: calidad-de-codigo (`production/epics/calidad-de-codigo.md`)
> **Arreglo de**: auditoria-calidad-2027-01-01 (Q-H5)
> **Estado**: Bloqueada (019)
> **Capa**: Funcionalidad
> **Tipo**: Lógica (refactor puro)
> **Estimación**: M
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2027-01-01

## Contexto
**Origen**: `OrdersToPublish`, `StillPublishes`, `ExcavationsToPublish` y `StillPublishesExcavations` solo leen, pero están repartidos entre `WorkOrders.Roads.cs` y `WorkOrders.Excavations.cs`.
**Qué hace**: `WorkOrderPublication` los reúne sobre el lector de filas de la 019.
**Especificación**: N/A (sin comportamiento nuevo) · **ADR**: ADR-0006 y ADR-0010 (aprobados) · **Ensamblado**: Simulation · **APIs de Godot**: ninguna

## Criterios de aceptación
- [ ] CA-H020-1: los cuatro métodos están en `WorkOrderPublication` y no en `WorkOrders`. `DugRevision` y `_movedCells` se quedan en `WorkOrders`, porque los escriben `TryMove` y la carga.
- [ ] CA-H020-2: un paso sin cambios en las obras publica la misma instancia que el anterior, sin copiar, como hoy.
- [ ] CA-H020-3: sin cambio de comportamiento: batería rápida y lentas de `World` y `Vegetation` en verde antes y después, sin tocar aserciones; SimCli día 1 12:00 con el mismo hash que `main`.
- [ ] CA-H020-4: commits solo `refactor(...)`; la entrada de `WorkOrders` en `size-baseline.txt` baja.

## Archivos
Contados sobre el código (2027-01-01), 5 de producción:
- src/Simulation/World/Terraforming/WorkOrderPublication.cs (nuevo)
- src/Simulation/World/Terraforming/WorkOrders.Excavations.cs
- src/Simulation/World/Terraforming/WorkOrders.Roads.cs
- src/Simulation/World/Terraforming/EarthworksPublisher.cs
- src/Simulation/Vegetation/FreeCells.cs

## Fuera de alcance
Cambiar de carpeta los tipos publicados (034 y 035).

## Dependencias
Depende de: 019.

## Evidencias
**Exigido**: los tests existentes en verde y el hash.
**Fallo inicial**: N/A (refactor puro, sin comportamiento nuevo)
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación. (Refactor: sin test nuevo.)
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Punto del día 1 12:00.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
