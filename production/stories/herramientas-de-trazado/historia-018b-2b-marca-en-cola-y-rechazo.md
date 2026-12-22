# Historia 018b-2b: Marca «en cola» y motivo del rechazo

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Borrador (espera a la 018b-2a)
> **Capa**: Presentación
> **Tipo**: UI
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-22

## Contexto
Partición de la 018b-2 (r613). `PlanConfirmation.Send` vacía el plano y guarda los trazos en una lista privada: no queda nada que marcar.

## Criterios de aceptación
- [ ] CA-H018b-2 (marca): tras confirmar, el plano se ve «en cola» (`tools.status.queued`) hasta que llega su resultado.
- [ ] CA-H018b-3: si la orden se rechaza o se retira, el plano vuelve con su motivo (`tools.rejected.<código>`, en `en` y `es`).
- [ ] CA-H018b-6: captura revisada por el usuario (trazado, confirmado, en cola en pausa, aplicado al reanudar).

## Archivos
5-6: `PlanConfirmation.cs`, `RoadToolNode.cs`, `PlanDrawing.cs`, `ToolPanel.cs`, `tools.po` (en, es). Recontar; si pasan de 5, partir.

## Dependencias
- Depende de: 018b-2a.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde.
- [ ] Si cambia lo visible: captura y revisión por el usuario.
