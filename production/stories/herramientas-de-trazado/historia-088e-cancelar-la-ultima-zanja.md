# Historia 088e: Cancelar el último encargo de terreno (que no se quede sin salida) y costes legibles

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`), bloque «Herramienta de terreno (H3)»
> **Estado**: Lista (va tras 088c)
> **Capa**: Presentación
> **Tipo**: Lógica (la captura del botón va con la de H3 de la 088c)
> **Estimación**: S
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-24 (decisión del usuario: se puede cancelar en H3; especificación cambiada)

## Decisión tomada (usuario, 2026-12-24)
En H3 (modo de validación, sin colonos) **sí se puede cancelar una zanja confirmada**. Se cancela solo el último encargo de la herramienta y solo mientras siga sin terminar, aunque haya empezado; se cancela al pulsar, sin diálogo; lo hecho se queda (no se rellena solo); un encargo terminado no se cancela. Acequias y edificios no cambian, y con obras y colonos no cambia nada. Motivo: una zanja que se mete en el agua se quedaba a medias para siempre y no dejaba volver a excavar en ese sitio.

## Contexto
**Origen**: hallazgo 2 de la previa r684. Una zanja que pisa el cauce es Construible sin nota (CA-71c y CA-77b) y sus cortes bajo agua «no se aplican nunca solos» en H3 (terraformación 018 fuera de H3). El encargo queda abierto, bloquea `overlaps_work_order` en sus celdas y ninguna ficha de H3 lo cancela (088b y 088c sacan de su alcance la ficha del encargo y el Ctrl+clic, regla 26). Esta historia es lo mínimo para que el jugador no quede sin salida: **cancelar el último encargo de terreno pedido por la herramienta**, con el comando que ya existe (`CancelWorkOrderCommand`, `terraforming.cancel`, terraformación 015). No avisa de nada antes (no se predice: CA-71c/77b siguen) ni cambia lo que se puede confirmar.
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), reglas 6 y 8 (cancelar lo confirmado y modo de validación, con la excepción de terreno del cambio admin 2026-12-24; ver «Decisión tomada»), regla 5 (resumen de costes), regla 26 (la ficha del encargo, su cancelación) y la tabla de teclas «Cancelar encargo o camino seleccionado»; `mundo/terraformacion` (aprobada), regla de cancelación. `[PREGUNTA: aplicada la recomendada: el control es un botón «Cancelar el último encargo» en el panel de terreno; la selección y Supr de la regla 26 llegan con la ficha del encargo, después de H3]`
**Pruebas**: ninguna propia de la especificación (CA-27 de `camara-y-controles` es la selección, que queda fuera); los criterios de abajo.
**Requisitos**: TR-trazado-010.
**ADR**: ADR-0016 (aprobado), D6 y D9 (comando por el buzón); ADR-0011 (aprobado), `Presentation` sin Godot.
**Ensamblados**: Presentation, Game · **APIs de Godot**: el botón del panel (`ToolPanel`)

### Qué hay hoy (leído en el código, `052469a5`)
- El resultado de `terraforming.confirm` es el id del encargo (o del primero del lote; `ConfirmWorkOrderHandler.cs:19-32`) y llega en `TrackedOrder.ResultValue` (`OrderTracker.cs:59`). `OrderTracker.TakeSettled` entrega cada orden una sola vez: quien la recoge es el controlador (088b).
- `PublishedEarthworks.Orders` publica id e `IsUnfinished`, **no** el estado; un encargo de terreno terminado o cancelado deja de publicarse (`WorkOrders.Roads.cs:202`).
- Cancelar solo vale sin empezar o empezado; en cierre se rechaza (`CancelWorkOrderHandler.cs:62-64`). El cierre no se atasca bajo el agua: el talud mojado se abandona (`UnderwaterProcess.cs:68-83`).
- El panel pinta los costes que no son de caminos con su id interno (`ToolPanel.cs:75-79`, `:326-331`).

## Criterios de aceptación
- [ ] El controlador de terreno recuerda el `WorkOrderId` del último encargo confirmado y aceptado (`ResultValue`). Test antes que la implementación (aserción que falla: tras una confirmación aceptada, `CanCancel` sigue en `false`).
- [ ] `CanCancel` es `true` mientras ese id salga como sin terminar en la publicación más reciente, y `false` si ya no sale, no hay ninguno o ya se pidió cancelar. La publicación no distingue el cierre: en ese paso el dueño rechaza y se dice en el panel.
- [ ] `Cancel()` envía exactamente un `CancelWorkOrderCommand(order)` por `OrderTracker` con un id de herramienta propio (`terrain_cancel`) y deja `CanCancel` en `false`; si no se puede cancelar, no envía nada. Un rechazo del dueño muestra su texto en el estado del panel. `CancelWorkOrderCommand` y `WorkOrderId` se añaden a la lista de `ArchitectureTests.cs` en el commit del test que los nombra.
- [ ] Cruce (práctica 5; test de caracterización en `Simulation.Tests`, con agua real): una zanja con un corte Bajo agua se cancela, pasan los pasos del cierre y las mismas celdas vuelven a ser construibles (sin `overlaps_work_order`).
- [ ] Cableado (captura, con la de H3 de la 088c): el panel de terreno muestra «Cancelar el último encargo», activo o gris (con su motivo) según `CanCancel`, y se actualiza cuando el encargo termina aunque el plano no cambie; al pulsarlo se puede trazar de nuevo sobre esas celdas. Sin casillas ni rejilla (D37). Sin diálogo de confirmación: se cancela al pulsar (decidido). `[PREGUNTA: aplicada la recomendada: el nombre no dice «zanja» porque valdrá también para rellenos y muros]`
- [ ] Costes legibles (captura): el resumen de terreno dice el trabajo en horas, la tierra excavada **por sustrato** (una línea por cada `terraforming_cut:<sustrato>`, con el nombre del sustrato; regla 5), la tierra necesaria para rellenar (`terraforming_fill`, de la 089a, total) y la piedra producida, en m³ y sin ids internos. Un sustrato sin texto (de un mod) sale con su id. `[PREGUNTA: aplicada la recomendada: los textos de coste entran aquí porque toca el mismo panel y los mismos idiomas]`
- [ ] Textos del botón, de su motivo, del rechazo, de los costes y de los nombres de los sustratos de tierra (`gravel`, `sand`, `silt`, `clay`) en `en` y `es` (`data/locale/*/tools.po`).

## Archivos
Producción: 6 (recontado el 2026-12-24 contra `61e283c5`; `TerrainToolSession.cs` no llegó a existir).
- src/Presentation/Tools/TerrainPlanController.cs (id, `CanCancel`, `Cancel`). Tiene ya 423 líneas con `TerrainConfirmation`: la lógica nueva no debería engordarlo (ver el aviso de abajo)
- src/Presentation/Tools/TerrainToolFeed.cs (expone `CanCancel` y `Cancel` con la herramienta abierta, avisa del cambio aunque el plano no cambie y da el texto del rechazo)
- src/Game/Tools/TerrainToolNode.cs (une el evento del botón con `Cancel` y pasa `CanCancel` al panel)
- src/Game/Tools/ToolPanel.cs (el botón, creado en código como los de subherramienta, y los textos de coste)
- data/locale/en/tools.po
- data/locale/es/tools.po
Tests: `tests/Presentation.Tests/Tools/TerrainOrderCancelTests.cs` (nuevo) y el de cruce en `tests/Simulation.Tests/World/Terraforming/`.

**Aviso de tamaño** `[PREGUNTA: aplicada la recomendada: se deja entera, con el alcance sin cambiar]`: 6 archivos superan los 5 de la práctica de épica 1 (no los 6 de `CLAUDE.md`), y sacar la lógica a `TerrainOrderCancel.cs` serían 7. Si la principal prefiere partirla antes de repartirla: (a) lógica, `TerrainPlanController.cs`, `TerrainOrderCancel.cs` y `TerrainToolFeed.cs` con sus tests; (b) panel y costes, `TerrainToolNode.cs`, `ToolPanel.cs` y los dos `tools.po`.

## Fuera de alcance
- La ficha del encargo, la selección con Ctrl+clic, Supr y el diálogo de cancelar de la regla 26 y de CA-27: después de H3.
- Cancelar encargos de otras herramientas (caminos) o cualquier encargo antiguo: solo el último de la herramienta de terreno.
- Abrir los cortes bajo agua (terraformación 018): si se decide hacer, esta historia sigue valiendo para cancelar.

## Deuda
- `comprobar-deuda.ps1`: con estos archivos, ninguna EXACTA; CARPETA TD-519 en `src/Game/Tools/` (no se cumple aquí).

## Qué cambia en el hash, la huella y el soak
Nada en la simulación: el comando de cancelar ya existe. Sin soak.

## Dependencias
- Depende de: 088b (controlador), 088c (herramienta en el valle).
- Desbloquea: nada; sin ella, H3 se puede jugar pero un encargo bajo agua no tiene salida: la épica no cierra H3 sin ella.
- En serie con: cualquier historia que toque `TerrainPlanController.cs`, `TerrainToolFeed.cs`, `TerrainToolNode.cs`, `ToolPanel.cs` o `data/locale/*/tools.po`.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (el botón, con la captura de H3 de la 088c)
- [ ] /revisar-codigo aprobado.
