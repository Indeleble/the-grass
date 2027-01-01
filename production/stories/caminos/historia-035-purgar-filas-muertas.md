# Historia 035: La red de caminos no acumula filas muertas

> **Épica**: caminos (congelada: solo defectos con test) · **Estado**: Bloqueada (por la 032, que toca el mismo `RoadNetwork.cs` y quita `RemoveSection`) · **Capa**: Funcionalidad · **Tipo**: Lógica · **Estimación**: S
> **Origen**: tanda A11 de `triaje-deuda-y-errores-2026-12-24.md`. **Paga**: TD-465
> **Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobada), estados y edición · **ADR**: ADR-0016 (aprobado); ADR-0001 (aprobado)
> **Cambia la simulación**: sí; el hash y el guardado cambian solo en redes editadas.

## Defecto comprobado en el código
`Roads/RoadNetwork.cs`: los tramos en estado final (`Cancelled`, `Split`, `Dismantled`, `Replaced`; `RoadSectionTransitions.IsFinal`) y los nodos huérfanos (`MoveNodeHandler` añade uno nuevo y deja el viejo) siguen en las tablas, y `WriteState` (`Roads/RoadNetwork.Saving.cs`, hacia la línea 47) los mete en el hash y en el guardado. Lo mismo las filas de camino: `BuildRoadHandler.cs:63` crea una con `AddRoad` por orden, `WriteState` escribe `_roads` (línea 271) y nada la quita.

## Criterios de aceptación
- [ ] CA-H035-1: tras mover un nodo y un paso completo, ni el tramo sustituido ni el nodo viejo están en `WriteState`. Hoy falla.
- [ ] CA-H035-2: lo mismo tras partir, cancelar y desmantelar. Hoy falla.
- [ ] CA-H035-3: justo después del comando, antes del paso, el estado final sigue visible (los tests de comando de hoy siguen en verde; revisar los que corren pasos completos).
- [ ] CA-H035-4: guardar y cargar una red editada da el mismo hash.
- [ ] CA-H035-5: tras desmantelar o cancelar un camino entero y un paso, su `RoadId` no está en `WriteState`; cancelar o desmantelar ese id se rechaza igual que hoy, sin excepción. Hoy falla.
- [ ] CA-H035-6 (de la previa r1007 de herramientas 052a): `RoadNetworkPieces` olvida los nodos y tramos que se purgan: ni las uniones fusionadas (`_fused`) ni lo pendiente de leer (`_editedNodes`, `_editedSections`) los nombran. Leer las piezas después no lanza («There is no RoadNodeId») y da lo mismo que `RoadPlanPieces.OfNetwork` sobre los tramos vivos. Dos casos: con las piezas leídas antes de la purga y con la edición aún sin leer, los dos con un nodo purgado que estaba en una unión compuesta (los demás nodos de esa unión se rehacen). Aserción que falla sin ello: la lectura lanza.

## Diseño
Método de purga en `RoadNetwork` (tramos finales, nodos sin referencias y después caminos sin tramos), llamado desde `Roads/RoadWorkProcess.cs` (montado, cada paso). `DailyRoadsProcess` no está montado: no usarlo.

## Archivos (3)
`Roads/RoadNetwork.cs`, `Roads/RoadWorkProcess.cs`, `Roads/RoadNetworkPieces.cs` (CA-H035-6). `EditRoadHandlers.cs` no hace falta.

## Dependencias
032 integrada.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
