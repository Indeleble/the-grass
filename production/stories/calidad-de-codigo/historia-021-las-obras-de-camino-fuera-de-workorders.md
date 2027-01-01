# Historia 021: Las preguntas sobre obras de camino salen de WorkOrders

> **Épica**: calidad-de-codigo (`production/epics/calidad-de-codigo.md`)
> **Arreglo de**: auditoria-calidad-2027-01-01 (Q-H5)
> **Estado**: Bloqueada (020)
> **Capa**: Funcionalidad
> **Tipo**: Lógica (refactor puro)
> **Estimación**: M
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2027-01-01

## Contexto
**Origen**: `WorkOrders.Roads.cs` (360 líneas) responde a `IWorkOrderSites` (`IsOverlapped`, `IsOfEarlierSegment`, `IsPlannedByRoad`, `GoesWith`) dentro de la clase de las obras.
**Qué hace**: `WorkOrderRoadSites` implementa `IWorkOrderSites` sobre el lector de filas. `WorkOrders` deja de implementarla.
**Especificación**: N/A (sin comportamiento nuevo) · **ADR**: ADR-0006 y ADR-0016 (aprobados) · **Ensamblado**: Simulation · **APIs de Godot**: ninguna

## Criterios de aceptación
- [ ] CA-H021-1: `WorkOrders` no implementa `IWorkOrderSites` y no tiene esos cuatro métodos ni `RoadTie`. Conserva lo que escribe: `JoinNodes` y las huellas.
- [ ] CA-H021-2: la respuesta en vivo y la de la vista previa (`CaptureWorkOrderSites`) siguen siendo la misma: los tests que las comparan pasan sin cambios.
- [ ] CA-H021-3: sin cambio de comportamiento: batería rápida y lentas de `World`, `Roads` y `HydraulicWorks` en verde antes y después, sin tocar aserciones; SimCli día 1 12:00 con el mismo hash que `main`.
- [ ] CA-H021-4: commits solo `refactor(...)`; la entrada de `WorkOrders` en `size-baseline.txt` baja.

## Archivos
Contados sobre el código (2027-01-01), 5 de producción:
- src/Simulation/World/Terraforming/WorkOrderRoadSites.cs (nuevo)
- src/Simulation/World/Terraforming/WorkOrders.Roads.cs
- src/Simulation/World/Terraforming/RoadWorkOrders.cs
- src/Simulation/World/Terraforming/WorkOrderValidation.cs
- src/Simulation/HydraulicWorks/DitchFaceUse.cs

Al empezar se cuentan los sitios que pasan `WorkOrders` como `IWorkOrderSites`. Si salen más de 6, `WorkOrders` ofrece una propiedad con el lector y no se tocan.

## Fuera de alcance
El guardado de las huellas (022).

## Dependencias
Depende de: 020. En serie con herramientas 090 y 083 si cambian `Roads` a la vez.

## Evidencias
**Exigido**: los tests existentes en verde y el hash.
**Fallo inicial**: N/A (refactor puro, sin comportamiento nuevo)
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación. (Refactor: sin test nuevo.)
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Punto del día 1 12:00.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
