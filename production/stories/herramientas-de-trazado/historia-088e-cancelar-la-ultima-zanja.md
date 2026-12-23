# Historia 088e: Cancelar la última zanja pedida (que el encargo no se quede sin salida)

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`), bloque «Herramienta de terreno (H3)»
> **Estado**: Lista (tras 088c)
> **Capa**: Presentación
> **Tipo**: Lógica (la captura del botón va con la de H3 de la 088c)
> **Estimación**: S
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-23 (r683, a raíz del hallazgo H2 de la previa r684)

## Contexto
**Origen**: hallazgo 2 de la previa r684. Una zanja que pisa el cauce es Construible sin nota (CA-71c y CA-77b) y sus cortes bajo agua «no se aplican nunca solos» en H3 (terraformación 018 fuera de H3). El encargo queda abierto, bloquea `overlaps_work_order` en sus celdas y ninguna ficha de H3 lo cancela (088b y 088c sacan de su alcance la ficha del encargo y el Ctrl+clic, regla 26). Esta historia es lo mínimo para que el jugador no quede sin salida: **cancelar el último encargo de terreno pedido por la herramienta**, con el comando que ya existe (`CancelWorkOrderCommand`, `terraforming.cancel`, terraformación 015). No avisa de nada antes (no se predice: CA-71c/77b siguen) ni cambia lo que se puede confirmar.
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), regla 26 (la ficha del encargo, su cancelación) y la tabla de teclas «Cancelar encargo o camino seleccionado»; `mundo/terraformacion` (aprobada), regla de cancelación. `[PREGUNTA: aplicada la recomendada: sin ficha del encargo en H3, un botón «Cancelar la zanja» en el panel de terreno, activo mientras el último encargo de la herramienta siga abierto; la selección y Supr de la regla 26 llegan con la ficha del encargo, después de H3]`
**Pruebas**: ninguna propia de la especificación (CA-27 de `camara-y-controles` es la selección, que queda fuera); los criterios de abajo.
**Requisitos**: TR-trazado-010.
**ADR**: ADR-0016 (aprobado), D6 y D9 (comando por el buzón); ADR-0011 (aprobado), `Presentation` sin Godot.
**Ensamblado**: Presentation (y un cambio de entrada en Game) · **APIs de Godot**: las del botón de `TerrainToolNode`

## Criterios de aceptación
- [ ] `TerrainOrderCancel` (nuevo) sabe cuál es el último encargo de terreno confirmado por la herramienta: tras `OrderTracker` con `terrain` resuelto como aceptado, recuerda su `WorkOrderId`. `[PREGUNTA: aplicada la recomendada: el id sale del resultado del comando o, si el resultado no lo lleva, de la lista de encargos abiertos del lector de terraformación (el más reciente que la herramienta envió); la sesión lo mira en el código y lo dice en la ficha]`. Test antes que la implementación (aserción que falla: tras una confirmación aceptada, `CanCancel` sigue en `false`).
- [ ] `CanCancel` es `true` mientras el encargo siga abierto en la publicación más reciente (pendiente, en curso o en cierre) y `false` si ya se terminó, se canceló o no hay ninguno; no hay plano ni trazo propio que lo impida.
- [ ] `Cancel()` envía exactamente un `CancelWorkOrderCommand(order)` por `OrderTracker` con la herramienta `terrain`, y deja `CanCancel` en `false` hasta que llegue otro encargo; si no se puede cancelar, no envía nada. Un rechazo del dueño (encargo ya cerrado) se muestra con el estado del panel de siempre y no deja el botón activo.
- [ ] Cruce (práctica 5): con una zanja confirmada que pisa el cauce y sus cortes bajo agua sin aplicar (`FakeTerraformingReader` de la 086, encargo con tramos «Bajo agua»), cancelar envía el comando y, tras la cancelación, `overlaps_work_order` desaparece de las celdas de ese encargo para el plano siguiente (test con el evaluador de la 087 y un lector que refleje el cierre).
- [ ] Cableado (captura, con la de H3 de la 088c): el panel de terreno muestra «Cancelar la zanja» activo o gris según `CanCancel`; al pulsarlo con el encargo abierto, el encargo se cancela y se puede trazar de nuevo sobre esas celdas. Sin casillas ni rejilla (D37).
- [ ] Texto del botón y de su aviso de confirmación en `en` y `es` (`data/locale/*/tools.po`).

## Archivos
Producción: 4 (≤ 5).
- src/Presentation/Tools/TerrainOrderCancel.cs (nuevo)
- src/Game/Tools/TerrainToolNode.cs (el botón y su estado; creado por la 088c)
- data/locale/en/tools.po
- data/locale/es/tools.po
Tests: `tests/Presentation.Tests/Tools/TerrainOrderCancelTests.cs` (nuevo). Si el lector de terraformación de la 086 no da los encargos abiertos con su id (ver la `[PREGUNTA]` del primer criterio), añadirlo es el quinto archivo (`src/Simulation/World/Terraforming/` o el puerto de la 086): se para y se consulta si hacen falta más.

## Fuera de alcance
- La ficha del encargo, la selección con Ctrl+clic, Supr y el diálogo de cancelar de la regla 26 y de CA-27: después de H3.
- Cancelar encargos de otras herramientas (caminos) o cualquier encargo antiguo: solo el último de la herramienta de terreno.
- Abrir los cortes bajo agua (terraformación 018): si se decide hacer, esta historia sigue valiendo para cancelar.

## Deuda
- `comprobar-deuda.ps1`: la sesión lo pasa con los archivos finales (`TerrainToolNode.cs` nace en la 088c); ninguna EXACTA conocida.

## Qué cambia en el hash, la huella y el soak
Nada en la simulación: el comando de cancelar ya existe. Sin soak.

## Dependencias
- Depende de: 088c (`TerrainToolNode`, `OrderTracker` con `terrain`), 086 (`FakeTerraformingReader`).
- Desbloquea: nada; sin ella, H3 se puede jugar pero un encargo bajo agua no tiene salida: la épica no cierra H3 sin ella.
- En serie con: cualquier historia que toque `TerrainToolNode.cs` y `data/locale/*/tools.po`.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (el botón, con la captura de H3 de la 088c)
- [ ] /revisar-codigo aprobado.
