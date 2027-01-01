# Historia 162: El rótulo de una marca no queda bajo el panel

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Arreglo de**: 161
> **Estado**: Lista
> **Capa**: Presentación
> **Tipo**: UI
> **Estimación**: S
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2027-01-01

## Contexto
El motivo escrito sobre una marca del plano («No se puede construir…») queda cortado por el panel de la herramienta (`production/informes/evidencias/caminos-042c/DEFECTO-rotulo-tapado-por-el-panel.png`). Sale de la 161, que no lo hizo por el límite de 5 archivos.

No es el texto junto al cursor (`RoadEditNode`, que ya va por encima del panel), sino el `Label3D` de `src/Game/Tools/PlanLabels.cs`, que se dibuja debajo de toda la interfaz.

## Criterios de aceptación
- [ ] El rótulo de una marca que cae sobre el panel se aparta y se lee entero, también al mover la cámara. Test antes (la colocación, en `Presentation`).
- [ ] Captura en el juego revisada por el usuario.

## Archivos
Previstos (5): `src/Presentation/Tools/CursorTextPlacement.cs` (cuánto apartarse), `src/Game/Tools/PlanLabels.cs`, `src/Game/Tools/PlanDrawing.cs`, `src/Game/Tools/ToolPanel.cs` (rectángulo del panel) y `src/Game/Valley/ValleyTools.cs`. Sin verificar: quién llama a `PlanDrawing` en cada fotograma; contarlo antes de empezar. `MagnetMarker.AnnouncementOnScreen` ya calcula el rectángulo en pantalla de un `Label3D` de tamaño fijo.

## Dependencias
- 161.

## Evidencias
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
