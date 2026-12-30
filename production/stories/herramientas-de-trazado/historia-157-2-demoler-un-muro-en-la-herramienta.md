# Historia 157-2: Demoler un muro desde Editar: tecla, marca visible y confirmación

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`) · **MVP**: sí
> **Estado**: Lista
> **Capa**: Presentación · **Tipo**: Integración · **Estimación**: M
> **Origen**: partición de la historia 157 (2026-12-30); decisión del usuario, 2026-12-28.
> **Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (aprobada); `interfaz/herramientas-de-trazado` (aprobada) · **ADR**: ADR-0016 D2 (aprobado)

## Criterios de aceptación
- [ ] En Editar, Supr con un muro bajo el cursor (y ningún camino seleccionado ni bajo el cursor) lo marca con `WallDemolitionController.Mark`, y el muro marcado se ve distinto. Test antes.
- [ ] Intro y «Confirmar» piden el diálogo y, al aceptarlo, envían la demolición; descartar quita la marca. Test antes.
- [ ] Una orden devuelta dice su motivo (`WallDemolitionController.TextOf`) en inglés y español, y el muro vuelve marcado.
- [ ] La malla del muro desaparece y el agua retenida baja (captura y partida).
- [ ] Demoler por trozos, subir, bajar y recortar quedan fuera.

## Archivos
Se cuentan contra el código antes de empezar; si pasan de 5, se parte. Previsibles: `RoadEditInput.cs`, `RoadToolFeed.cs`, `BuiltWallSight.cs`, `BuiltWallsNode.cs`, `ValleyTools.cs`, `ValleyView.cs`, `RoadToolSession.cs`, `ToolPanelDialog.cs` y los textos del diálogo: **pasa de 5**, partir por «tecla y envío» y «marca y diálogo».

## Notas
- El controlador necesita cada publicación (`PublicationApplied`), como `RoadEditController` desde `RoadToolFeed.TryTakeNext`, para tener los muros en pie y el resultado de sus órdenes.
- El radio de selección es el de Editar (`min_selection_radius_px`).
- `[PREGUNTA: aplicada la recomendada]` «El muro entero» es el muro de la simulación (un tramo recto de lo dibujado); un muro dibujado con un quiebro son dos.
- `[PREGUNTA]` La demolición corta el talud del lado alto (regla 9, aprobada), así que solo un muro sin desnivel deja «el terreno como estaba». Se ha dejado como dice la especificación.

## Qué mirar en la captura
Un muro libre construido junto al río: marcado antes de confirmar, desaparecido después, y el agua que retenía bajando.

## Dependencias
Historia 157.

## Definición de hecho (copiada de CLAUDE.md)
- Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
