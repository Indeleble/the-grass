# Historia 162: El rótulo de una marca no queda bajo el panel (terreno)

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
- [ ] Con la herramienta de terreno, el rótulo de una marca que cae sobre el panel lateral de la herramienta se aparta y se lee entero, también al mover la cámara. La barra inferior de herramientas no entra. Test antes (la colocación, en `Presentation`).
- [ ] Captura en el juego revisada por el usuario.

## Archivos
Contados sobre el código (2027-01-01), 5 de producción:
- `src/Presentation/Tools/CursorTextPlacement.cs`: cuánto apartarse.
- `src/Game/Tools/PlanLabels.cs`: aparta cada `Label3D`.
- `src/Game/Tools/PlanDrawing.cs`: recibe el rectángulo tapado en `PlanDrawingSetup` (opcional) y coloca los rótulos en su `_Process`, que ya corre en cada fotograma.
- `src/Game/Tools/ToolPanel.cs`: da el rectángulo de su nodo `Panel`; el control entero ocupa la ventana.
- `src/Game/Tools/TerrainToolNode.cs`: lo pasa; su `TerrainToolSetup` ya lleva el panel.

Caminos y acequias van en la 162-2 (3 archivos más; 8 en total). `TrenchOverlay` solo dibuja el fantasma, sin rótulos: no se toca. `MagnetMarker.AnnouncementOnScreen` ya calcula el rectángulo en pantalla de un `Label3D` de tamaño fijo.

## Dependencias
- 161.

## Evidencias
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
