# Historia 161: Se apunta al muro donde se ve, y el rótulo no queda tapado

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Arreglo de**: prueba en el juego de 157-2 y caminos 042c (2027-01-01)
> **Estado**: En curso
> **Capa**: Presentación
> **Tipo**: UI
> **Estimación**: M
> **Rama**: sesion/r1331-muro-rotulo
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2027-01-01

## Contexto
Borrar apuntando al centro de un muro dice «Aquí no hay nada que borrar»; solo lo marca en su borde inferior (`production/informes/evidencias/herramientas-de-trazado-157-2/`). El rótulo de un motivo queda cortado por el panel (`evidencias/caminos-042c/`). Con la orden de demoler en pausa, no se puede volver a marcar ese muro y no se dice nada.

## Criterios de aceptación
- [ ] Apuntar a cualquier parte visible del muro lo marca para borrar, con la cámara inclinada. Test antes.
- [ ] El rótulo junto al cursor no queda debajo del panel. Test antes.
- [ ] Apuntar a un muro con la demolición ya en cola dice que está en cola, en los dos idiomas. Test antes.
- [ ] Captura en el juego revisada por el usuario.

## Archivos
Por contar al investigar (≤ 5 de producción; si pasa, partir).

## Dependencias
- Ninguna.

## Evidencias
**Fallo inicial**: `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~RoadEditWall" -m:1` → 5 fallan, 13 pasan.
- `Delete_OnTheFaceOfAWall_MarksIt` (66,8 y 68,42), `…WithNoGroundBehind_MarksIt`, `Delete_OnAWallThatHidesARoad_MarksTheWall`: `Assert.Equal() Failure: Collections differ — Expected: [WallId { Value = 5 }] Actual: []`.
- `Delete_OnAWallAlreadyInTheQueue_SaysItIsQueued`: `Expected: "tools.mark.queued" Actual: "tools.edit.nothing_there"`.

**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
