# Historia 132: En Editar, mover un nodo

> **Épica**: edicion-de-caminos (`production/epics/edicion-de-caminos.md`, aplazada) · **Estado**: Aplazada (y bloqueada, ver abajo) · **Capa**: Presentación · **Tipo**: Lógica
> **Origen**: r357 m10 y r417 H4
> **Especificación**: `docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md` (aprobada), reglas 2c, 11 y 15 · **ADR**: ADR-0016 (aprobado); ADR-0003 (aprobado)
> **Manifiesto de control**: 2026-12-12b

## r357 m10: la regla ha cambiado
La decisión del 2026-12-19 («la herramienta reajusta la curva antes de enviar el comando») queda sustituida por la regla 15 (cambio admin del usuario, 2026-12-22): **mover el nodo de una curva no la rehace; si el arco baja del radio mínimo, el movimiento se rechaza**. `MoveNodeCommand` ya lleva solo el nodo, el destino y la huella.

## Criterios de aceptación
- [ ] CA-H132-1: con un nodo seleccionado (131), M y un clic, o arrastrarlo, piden el movimiento a ese punto, con el imán de Trazar.
- [ ] CA-H132-2 (r357 m10): al mover un nodo de un tramo curvo, las flechas de sus arcos no cambian.
- [ ] CA-H132-3 (r357 m10): si con esas flechas un arco baja del radio mínimo de su tipo, la vista previa lo marca no construible con su motivo y no se envía nada.
- [ ] CA-H132-4: lo confirmado es un `MoveNodeCommand` con la huella de la vista previa que vio el jugador; el dueño lo acepta sin `ResultChanged` si nada cambió.
- [ ] CA-H132-5: soltar el nodo enganchado a otro camino lo une a él, y un nodo suelto enganchado a otro suelto los reúne; a uno que no es suelto se rechaza (`destino_no_suelto`) (regla 15).
- [ ] CA-H132-6 (previa r1079): mover el nodo de una pasarela terminada o cortada, o de un tramo que se está sustituyendo o desmantelando, sale no construible con su motivo en la vista previa, y no se envía la orden.

## Qué la bloquea
1. **Las ediciones se acumulan en el plano** (regla 15) y `RoadPlan` solo lleva tramos: la 133 solo resuelve los borrados.
2. **La vista previa del movimiento no se puede calcular fuera del dueño**: `MoveNodeHandler.Preview` pide `RoadNetwork` y `IRoadWorkOrders`, y la vista solo tiene una captura (`IRoadNetworkReader`). Falta una historia de puerto en la simulación.
3. **`MoveNodeHandler` ni une ni corta** (`EditRoadHandlers.cs:50-54`, rechaza por solape): CA-H132-5 pide una historia de simulación que una al mover y que reúna dos nodos sueltos.

Se cuentan los archivos y pasa a `Lista` cuando estén las tres.

## Dependencias
131; las tres de «Qué la bloquea».

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
