# Historia 048: La superficie de un camino espera a que la tierra esté movida

> **Épica**: terraformacion · **Estado**: Lista · **Capa**: Funcionalidad · **Tipo**: Lógica · **Estimación**: S
> **Origen**: tanda A22 de `triaje-deuda-y-errores-2026-12-24.md`. **Paga**: TD-508
> **Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobada), regla 9 · **ADR**: ADR-0016 (aprobado), D8
> **Cambia la simulación**: sí (cuándo se hace la superficie); escenario estrecho, real cuando haya obras.

## Defecto comprobado en el código
`World/Terraforming/WorkOrders.cs:~120-123` crea como `Finished` el encargo sin tramos propios. En un camino, `WorkOrderValidation.OwnCells` (~198-212) quita las celdas que ya planea un encargo anterior del mismo camino, así que el posterior nace terminado y `Roads/RoadWorkProgress.cs:33-42` hace su superficie antes de mover la tierra.

## Criterios de aceptación
- [ ] CA-H048-1: dos encargos de la misma superficie (test por el puerto): mientras el primero no termine, el segundo no hace superficie. Hoy falla: la hace al instante (`RoadWorkProgress.cs:33-42`).
- [ ] CA-H048-2: al terminar el primero, la superficie del segundo se hace.
- [ ] CA-H048-3: un encargo sin tramos y sin otro anterior que cambie sus celdas sigue haciendo la superficie al momento.
- [ ] CA-H048-4: el estado `Finished` no cambia (lo usan `EditRoadHandlers.cs:435` y `CancelRoadHandler.cs:48`).

## Diseño
Un miembro nuevo en `IRoadWorkOrderReader` («suelo listo»): el encargo está terminado y ningún encargo del mismo grupo, de id menor y sin terminar, cambia `TargetLevels` en celdas de su huella. Los dobles de test implementan la interfaz.

## Archivos (2)
`World/Terraforming/RoadWorkOrders.cs` (interfaz, líneas 59-68, e implementación), `Roads/RoadWorkProgress.cs`.

## Dependencias
Ninguna.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
