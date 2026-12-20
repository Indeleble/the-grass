# Historia 013: La ocupación que no se deriva entra en el hash y en el guardado

> **Épica**: rejilla-del-terreno (`production/epics/rejilla-del-terreno.md`)
> **Estado**: Lista
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: S (Opus: toca hash y guardado)
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-20
> **Origen**: hallazgo S1 (serio) de `production/informes/revisiones/retro-nucleo-2026-12-20.md`; cierra TD-390, cuyo disparador se cumplió con terraformación 010a (2026-12-13).

## Contexto
El bit que cierra una celda al paso (`NoWalking`) lo escribe `TerrainGrid.SetNoWalking` (`TerrainGrid.cs:171-183`) desde los montones de tierra (`Stockpiles.OccupancyOf`, `StockpileCommands.cs:180-183`, `ApplySegmentHandler.cs:143,248`). No entra en `TerrainGridHashing.LiveState` (`:21-29`) ni en `TerrainGridSaving` (`:37-55`; `RebuildDerived` `:58-66` solo rehace el bit de acequia), y `StockpilesSaving.RebuildDerived` (`:36-38`) está vacío. Tras guardar y cargar, las celdas de un montón lleno quedan abiertas y `RouteGrid.cs:291` y `StepPassability.cs:111` dejan pasar por ellas. El hash no cambia, así que ni el soak ni «carga y compara» lo ven.

## Criterios de aceptación
- [ ] CA-H013-1: dado un montón con tierra que cierra las celdas C, guardar y cargar deja `Occupancy(C)` con `NoWalking` (test que falla hoy por aserción: la celda queda abierta).
- [ ] CA-H013-2: el hash del estado cambia cuando cambia el bit `NoWalking` de una celda (quitar el bit da otro hash) y es el mismo antes y después de guardar y cargar.
- [ ] CA-H013-3: los bits derivados (acequia) siguen sin guardarse ni entrar en el hash por duplicado: el guardado no cambia de formato para quien solo tiene ocupación derivada; si el formato cambia, sube la versión del trozo y un guardado anterior carga sin ese bit (compatibilidad probada con un guardado del formato anterior).
- [ ] CA-H013-4: la decisión de dónde vive el bit (guardar los bits de ocupación no derivados en la rejilla, o que el dueño de los montones los rehaga en `RebuildDerived`) queda escrita en la ficha; si afecta a un ADR aprobado, se para y se consulta. `[PREGUNTA: aplicada la recomendada: guardar y hashear en la rejilla los bits no derivados, que es lo que anota TD-390]`
- [ ] CA-H013-5: el hash de la partida de SimCli del día 1 se mide antes y después y se anota (puede cambiar solo si algún montón lleno existe en esos días); si cambia, la principal renueva la línea base.

## Archivos
Producción: 3-4 (`src/Simulation/World/Terrain/TerrainGridHashing.cs`, `TerrainGridSaving.cs`, `TerrainGrid.cs` si hace falta exponer la lectura, y la versión del trozo si cambia el formato). Recontar contra `main`; si salen más de 5, partir.

## Dependencias
Ninguna. Cierra TD-390.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (la principal mide el hash del día 1)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
