# Historia 162-2: El rótulo de una marca no queda bajo el panel (caminos y acequias)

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
La 162 aparta del panel los rótulos de las marcas del terreno. El defecto visto en el juego es de caminos (`production/informes/evidencias/caminos-042c/DEFECTO-rotulo-tapado-por-el-panel.png`): falta pasar el rectángulo del panel a las otras dos herramientas. Puede ir encadenada tras la 162.

## Criterios de aceptación
- [ ] Con las herramientas de caminos y de acequias, el rótulo de una marca que cae sobre el panel lateral se aparta y se lee entero, también al mover la cámara. La barra inferior de herramientas no entra.
- [ ] Captura en el juego, con cada herramienta, revisada por el usuario.

## Archivos
Contados sobre el código (2027-01-01), 3 de producción:
- `src/Game/Tools/RoadToolNode.cs`: `RoadToolSetup` no lleva el panel; recibe su rectángulo y lo pasa a `PlanDrawingSetup`.
- `src/Game/Valley/ValleyTools.cs`: se lo da a `RoadToolSetup`.
- `src/Game/Tools/DitchToolNode.cs`: lo pasa; su `DitchToolSetup` ya lleva el panel.

## Dependencias
- 162.

## Evidencias
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
