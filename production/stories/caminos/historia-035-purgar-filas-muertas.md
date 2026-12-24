# Historia 035: La red de caminos no acumula filas muertas

> **Épica**: caminos (congelada: solo defectos con test) · **Estado**: Bloqueada (por la 032, que toca el mismo `RoadNetwork.cs` y quita `RemoveSection`) · **Capa**: Funcionalidad · **Tipo**: Lógica · **Estimación**: S
> **Origen**: tanda A11 de `triaje-deuda-y-errores-2026-12-24.md`. **Paga**: TD-465
> **Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobada), estados y edición · **ADR**: ADR-0016 (aprobado); ADR-0001 (aprobado)
> **Cambia la simulación**: sí; el hash y el guardado cambian solo en redes editadas.

## Defecto comprobado en el código
`Roads/RoadNetwork.cs`: los tramos en estado final (`Cancelled`, `Split`, `Dismantled`, `Replaced`; `RoadSectionTransitions.IsFinal`) y los nodos huérfanos (`MoveNodeHandler` añade uno nuevo y deja el viejo) siguen en las tablas, y `WriteState` (hacia la línea 270) los mete en el hash y en el guardado.

## Criterios de aceptación
- [ ] CA-H035-1: tras mover un nodo y un paso completo, ni el tramo sustituido ni el nodo viejo están en `WriteState`. Hoy falla.
- [ ] CA-H035-2: lo mismo tras partir, cancelar y desmantelar. Hoy falla.
- [ ] CA-H035-3: justo después del comando, antes del paso, el estado final sigue visible (los tests de comando de hoy siguen en verde; revisar los que corren pasos completos).
- [ ] CA-H035-4: guardar y cargar una red editada da el mismo hash.

## Diseño
Método de purga en `RoadNetwork` (tramos finales, nodos sin referencias), llamado desde `Roads/RoadWorkProcess.cs` (montado, cada paso). `DailyRoadsProcess` no está montado: no usarlo.

## Archivos (2)
`Roads/RoadNetwork.cs`, `Roads/RoadWorkProcess.cs`. `EditRoadHandlers.cs` no hace falta.

## Dependencias
032 integrada.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
