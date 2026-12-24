# Historia 088e: Cancelar el último encargo de terreno, la lógica (que no se quede sin salida)

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`), bloque «Herramienta de terreno (H3)»
> **Estado**: Lista (va tras 088c)
> **Capa**: Presentación
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-24 (partida: el botón y los costes pasan a la 088e2)

## Decisión tomada (usuario, 2026-12-24)
En H3 (modo de validación, sin colonos) **sí se puede cancelar una zanja confirmada**. Se cancela solo el último encargo de la herramienta y solo mientras siga sin terminar, aunque haya empezado; se cancela al pulsar, sin diálogo; lo hecho se queda (no se rellena solo); un encargo terminado no se cancela. Acequias y edificios no cambian, y con obras y colonos no cambia nada. Motivo: una zanja que se mete en el agua se quedaba a medias para siempre y no dejaba volver a excavar en ese sitio.

## Contexto
**Origen**: hallazgo 2 de la previa r684. Una zanja que pisa el cauce es Construible sin nota (CA-71c y CA-77b) y sus cortes bajo agua «no se aplican nunca solos» en H3 (terraformación 018 fuera de H3). El encargo queda abierto y bloquea `overlaps_work_order` en sus celdas. Esta historia es lo mínimo para que el jugador no quede sin salida: **cancelar el último encargo de terreno pedido por la herramienta**, con el comando que ya existe (`CancelWorkOrderCommand`, `terraforming.cancel`, terraformación 015). No avisa de nada antes (no se predice: CA-71c/77b siguen) ni cambia lo que se puede confirmar. El botón en pantalla es la 088e2.
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), reglas 6 y 8 (con la excepción de terreno del cambio admin 2026-12-24); `mundo/terraformacion` (aprobada), regla de cancelación.
**Requisitos**: TR-trazado-010.
**ADR**: ADR-0016 (aprobado), D6 y D9 (comando por el buzón); ADR-0011 (aprobado), `Presentation` sin Godot.
**Ensamblados**: Presentation · **APIs de Godot**: ninguna

### Qué hay hoy (leído en el código, `a39f5a14`)
- El resultado de `terraforming.confirm` es el id del encargo, o del primero del lote (`ConfirmWorkOrderHandler.cs:32-42`), y llega en `TrackedOrder.ResultValue`. `OrderTracker.TakeSettled` entrega cada orden una sola vez por id de herramienta: la de confirmar la recoge `TerrainConfirmation` (`TerrainPlanController.cs:375-397`).
- `PublishedEarthworks.Orders` publica id e `IsUnfinished`, **no** el estado ni el lote.
- Cancelar un miembro de un lote cancela los demás que sigan cancelables, pero el encargo que se nombra tiene que serlo (`CancelWorkOrderHandler.cs:43-55`). Cancelar solo vale sin empezar o empezado.
- `TerrainPlanController.cs` tiene 424 líneas: la lógica nueva va a `TerrainOrderCancel.cs`; en el controlador solo se enlaza.

## Criterios de aceptación
- [ ] `TerrainOrderCancel` recuerda el último encargo confirmado y aceptado: `ResultValue` y el número de partes del comando enviado (`Batch.Length + 1`). Test antes que la implementación (aserción que falla: tras una confirmación aceptada, `CanCancel` sigue en `false`).
- [ ] `CanCancel` es `true` mientras algún encargo de ese lote salga como sin terminar en la publicación más reciente, y `false` si ya no sale ninguno, no hay encargo o ya se pidió cancelar. La publicación no distingue el cierre: en ese paso el dueño rechaza.
- [ ] `Cancel()` envía exactamente un `CancelWorkOrderCommand` por `OrderTracker` con un id de herramienta propio (`terrain_cancel`), nombrando el primer encargo del lote que siga sin terminar, y deja `CanCancel` en `false`; si no se puede cancelar, no envía nada. Caso de lote: con el primer trazo terminado y el segundo sin terminar, se sigue pudiendo cancelar. `[PREGUNTA: aplicada la recomendada: los ids de un lote son consecutivos desde ResultValue (se crean seguidos en ConfirmWorkOrderHandler.Apply); el test de cruce lo comprueba, y si no se cumple la sesión para y lo dice]`
- [ ] Un rechazo del dueño deja en el estado de `TerrainToolFeed` la clave `tools.cancel.rejected` (en `en` y `es`) hasta la siguiente confirmación o el siguiente cambio del plano.
- [ ] `TerrainToolFeed` expone `CanCancel` y `Cancel` con la herramienta abierta (`false` y nada con ella cerrada), y `Frame` devuelve `true` cuando cambia `CanCancel` o el rechazo aunque el plano no cambie.
- [ ] `CancelWorkOrderCommand` y `WorkOrderId` se añaden a la lista de `ArchitectureTests.cs` en el commit del test que los nombra.
- [ ] Cruce (práctica 5; test de caracterización en `Simulation.Tests`, con agua real): una zanja con un corte Bajo agua se cancela, pasan los pasos del cierre y las mismas celdas vuelven a ser construibles (sin `overlaps_work_order`). Incluye el lote de dos trazos con el primero terminado, cancelado por el id del segundo.

## Archivos
Producción: 5 (contados contra `a39f5a14`).
- src/Presentation/Tools/TerrainOrderCancel.cs (nuevo: encargo recordado, `CanCancel`, `Cancel`, rechazo)
- src/Presentation/Tools/TerrainPlanController.cs (lo crea, le pasa la orden aceptada, la publicación y el sondeo; unas pocas líneas)
- src/Presentation/Tools/TerrainToolFeed.cs
- data/locale/en/tools.po
- data/locale/es/tools.po

Tests: `tests/Presentation.Tests/Tools/TerrainOrderCancelTests.cs` (nuevo), `tests/Simulation.Tests/Architecture/ArchitectureTests.cs` y el de cruce en `tests/Simulation.Tests/World/Terraforming/`.

## Fuera de alcance
- El botón del panel y los textos de coste: 088e2.
- La ficha del encargo, la selección con Ctrl+clic, Supr y el diálogo de cancelar de la regla 26 y de CA-27: después de H3.
- Cancelar encargos de otras herramientas (caminos) o cualquier encargo anterior al último.
- Abrir los cortes bajo agua (terraformación 018).

## Deuda
- `comprobar-deuda.ps1`: con estos archivos, ninguna.

## Qué cambia en el hash, la huella y el soak
Nada en la simulación: el comando de cancelar ya existe. Sin soak.

## Dependencias
- Depende de: 088b (controlador), 088c (herramienta en el valle).
- Desbloquea: 088e2. Sin las dos, H3 se puede jugar pero un encargo bajo agua no tiene salida: la épica no cierra H3 sin ellas.
- En serie con: cualquier historia que toque `TerrainPlanController.cs`, `TerrainToolFeed.cs` o `data/locale/*/tools.po`.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A: lo visible va en la 088e2)
- [ ] /revisar-codigo aprobado.
